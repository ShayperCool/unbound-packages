using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace Unity.Services.Core.Scheduler.Internal
{
    internal sealed class ActionScheduler : IActionScheduler
    {
        private struct Slot
        {
            public Action Callback;
            public int Generation;
            public int NextFree;
            public bool Active;
        }

        private struct HeapEntry
        {
            public long DueTicks;
            public long Sequence;
            public int SlotIndex;
        }

        private readonly object _sync = new object();
        private Slot[] _slots = new Slot[64];
        private int _slotHighWater;
        private int _freeHead = -1;
        private HeapEntry[] _heap = new HeapEntry[64];
        private int _heapCount;
        private int _activeCount;
        private long _nextSequence;
        private readonly List<Action> _dueScratch = new List<Action>(8);
        private bool _joinedLoop;

        public long ScheduleAction(Action action, double delaySeconds = 0)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }
            if (delaySeconds < 0.0 || double.IsNaN(delaySeconds) || double.IsInfinity(delaySeconds))
            {
                throw new ArgumentException("Delay must be a non-negative finite number.", nameof(delaySeconds));
            }

            long nowTicks = DateTime.UtcNow.Ticks;
            long maxOffsetTicks = long.MaxValue - nowTicks;
            double maxDelaySeconds = maxOffsetTicks / (double)TimeSpan.TicksPerSecond;
            long dueTicks = delaySeconds >= maxDelaySeconds
                ? long.MaxValue
                : nowTicks + (long)(delaySeconds * TimeSpan.TicksPerSecond);

            lock (_sync)
            {
                int slotIdx;
                if (_freeHead >= 0)
                {
                    slotIdx = _freeHead;
                    _freeHead = _slots[slotIdx].NextFree;
                }
                else
                {
                    if (_slotHighWater == _slots.Length)
                    {
                        var nextSlots = new Slot[_slots.Length * 2];
                        Array.Copy(_slots, nextSlots, _slots.Length);
                        _slots = nextSlots;
                    }
                    slotIdx = _slotHighWater++;
                }

                int gen = _slots[slotIdx].Generation + 1;
                if (gen <= 0)
                {
                    gen = 1;
                }

                _slots[slotIdx].Callback = action;
                _slots[slotIdx].Generation = gen;
                _slots[slotIdx].NextFree = -1;
                _slots[slotIdx].Active = true;
                _activeCount++;

                if (_heapCount == _heap.Length)
                {
                    if (_activeCount <= (_heapCount >> 1))
                    {
                        CompactHeapLocked();
                    }
                    else
                    {
                        var nextHeap = new HeapEntry[_heap.Length * 2];
                        Array.Copy(_heap, nextHeap, _heap.Length);
                        _heap = nextHeap;
                    }
                }

                var entry = new HeapEntry
                {
                    DueTicks = dueTicks,
                    Sequence = ++_nextSequence,
                    SlotIndex = slotIdx
                };
                SiftUp(_heapCount++, in entry);

                return ((long)gen << 32) | (uint)slotIdx;
            }
        }

        public void CancelAction(long actionId)
        {
            if (actionId <= 0)
            {
                return;
            }

            int slotIdx = (int)(actionId & 0xFFFFFFFFL);
            int gen = (int)((ulong)actionId >> 32);

            lock (_sync)
            {
                if ((uint)slotIdx >= (uint)_slotHighWater)
                {
                    return;
                }

                ref Slot slot = ref _slots[slotIdx];
                if (!slot.Active || slot.Generation != gen)
                {
                    return;
                }

                // Release delegate immediately so no closure is retained after CancelAction.
                slot.Callback = null;
                slot.Active = false;
                int nextGen = slot.Generation + 1;
                slot.Generation = nextGen <= 0 ? 1 : nextGen;
                _activeCount--;

                if (_activeCount == 0)
                {
                    DrainAllHeapSlotsLocked();
                }
            }
        }

        internal void JoinPlayerLoopSystem()
        {
            if (_joinedLoop)
            {
                return;
            }
            _joinedLoop = true;
            ActionSchedulerLoopDriver.Add(this);
        }

        internal void ExitPlayerLoopSystem()
        {
            if (!_joinedLoop)
            {
                return;
            }
            _joinedLoop = false;
            ActionSchedulerLoopDriver.Remove(this);
        }

        internal void ExecuteExpiredActions()
        {
            // Fast O(1) zero-alloc path when idle.
            if (Volatile.Read(ref _activeCount) == 0)
            {
                return;
            }

            long nowTicks = DateTime.UtcNow.Ticks;

            lock (_sync)
            {
                while (_heapCount > 0)
                {
                    int topSlot = _heap[0].SlotIndex;
                    if (!_slots[topSlot].Active)
                    {
                        PopTopLocked();
                        PushFreeLocked(topSlot);
                        continue;
                    }

                    if (_heap[0].DueTicks > nowTicks)
                    {
                        if (_heapCount > 64 && _heapCount >= (_activeCount << 1))
                        {
                            CompactHeapLocked();
                        }
                        break;
                    }

                    PopTopLocked();
                    ref Slot s = ref _slots[topSlot];
                    Action cb = s.Callback;
                    s.Callback = null;
                    s.Active = false;
                    int nextGen = s.Generation + 1;
                    s.Generation = nextGen <= 0 ? 1 : nextGen;
                    _activeCount--;
                    PushFreeLocked(topSlot);

                    if (cb != null)
                    {
                        _dueScratch.Add(cb);
                    }
                }
            }

            int count = _dueScratch.Count;
            if (count == 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                try
                {
                    _dueScratch[i].Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
            _dueScratch.Clear();
        }

        private void PushFreeLocked(int slotIdx)
        {
            _slots[slotIdx].NextFree = _freeHead;
            _freeHead = slotIdx;
        }

        private void DrainAllHeapSlotsLocked()
        {
            var heap = _heap;
            int count = _heapCount;
            for (int i = 0; i < count; i++)
            {
                PushFreeLocked(heap[i].SlotIndex);
            }
            _heapCount = 0;
        }

        private void CompactHeapLocked()
        {
            var heap = _heap;
            var slots = _slots;
            int write = 0;
            int count = _heapCount;
            for (int i = 0; i < count; i++)
            {
                int slotIdx = heap[i].SlotIndex;
                if (slots[slotIdx].Active)
                {
                    heap[write++] = heap[i];
                }
                else
                {
                    PushFreeLocked(slotIdx);
                }
            }
            _heapCount = write;

            // Floyd's O(N) bottom-up heapify.
            for (int i = (write >> 1) - 1; i >= 0; i--)
            {
                HeapEntry e = heap[i];
                SiftDown(i, in e);
            }
        }

        private void PopTopLocked()
        {
            int last = --_heapCount;
            if (last > 0)
            {
                HeapEntry moved = _heap[last];
                SiftDown(0, in moved);
            }
        }

        private static bool IsEarlier(in HeapEntry a, in HeapEntry b)
        {
            return a.DueTicks < b.DueTicks || (a.DueTicks == b.DueTicks && a.Sequence < b.Sequence);
        }

        private void SiftUp(int idx, in HeapEntry entry)
        {
            var heap = _heap;
            while (idx > 0)
            {
                int parent = (idx - 1) >> 1;
                if (!IsEarlier(in entry, in heap[parent]))
                {
                    break;
                }
                heap[idx] = heap[parent];
                idx = parent;
            }
            heap[idx] = entry;
        }

        private void SiftDown(int idx, in HeapEntry entry)
        {
            var heap = _heap;
            int count = _heapCount;
            while (true)
            {
                int left = (idx << 1) + 1;
                if (left >= count)
                {
                    break;
                }
                int right = left + 1;
                int smallest = left;
                if (right < count && IsEarlier(in heap[right], in heap[left]))
                {
                    smallest = right;
                }
                if (!IsEarlier(in heap[smallest], in entry))
                {
                    break;
                }
                heap[idx] = heap[smallest];
                idx = smallest;
            }
            heap[idx] = entry;
        }
    }

    internal static class ActionSchedulerLoopDriver
    {
        private static readonly List<ActionScheduler> s_Schedulers = new List<ActionScheduler>(4);
        private static bool s_Installed;
        private static bool s_QuittingHooked;
#if UNITY_EDITOR
        private static bool s_PlayModeHooked;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            Uninstall();
            s_Schedulers.Clear();
            if (s_QuittingHooked)
            {
                Application.quitting -= OnApplicationQuitting;
                s_QuittingHooked = false;
            }
#if UNITY_EDITOR
            if (s_PlayModeHooked)
            {
                UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                s_PlayModeHooked = false;
            }
#endif
        }

        internal static void Add(ActionScheduler scheduler)
        {
            if (scheduler == null)
            {
                return;
            }

            if (!s_Schedulers.Contains(scheduler))
            {
                s_Schedulers.Add(scheduler);
            }

            if (!s_Installed)
            {
                Install();
            }

            if (!s_QuittingHooked)
            {
                s_QuittingHooked = true;
                Application.quitting += OnApplicationQuitting;
            }
#if UNITY_EDITOR
            if (!s_PlayModeHooked)
            {
                s_PlayModeHooked = true;
                UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            }
#endif
        }

#if UNITY_EDITOR
        private static void OnPlayModeStateChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode)
            {
                Uninstall();
                s_Schedulers.Clear();
            }
        }
#endif

        internal static void Remove(ActionScheduler scheduler)
        {
            s_Schedulers.Remove(scheduler);
            if (s_Schedulers.Count == 0 && s_Installed)
            {
                Uninstall();
            }
        }

        private static void OnApplicationQuitting()
        {
            Uninstall();
            s_Schedulers.Clear();
        }

        private static void Tick()
        {
            for (int i = 0; i < s_Schedulers.Count; i++)
            {
                s_Schedulers[i].ExecuteExpiredActions();
            }
        }

        private static void Install()
        {
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            var entry = new PlayerLoopSystem
            {
                type = typeof(ActionScheduler),
                updateDelegate = Tick
            };

            if (loop.subSystemList != null)
            {
                for (int i = 0; i < loop.subSystemList.Length; i++)
                {
                    if (loop.subSystemList[i].type == typeof(Update))
                    {
                        var sub = loop.subSystemList[i].subSystemList;
                        if (ContainsSystem(sub, typeof(ActionScheduler)))
                        {
                            s_Installed = true;
                            return;
                        }

                        int len = sub != null ? sub.Length : 0;
                        var next = new PlayerLoopSystem[len + 1];
                        if (len > 0)
                        {
                            Array.Copy(sub, next, len);
                        }
                        next[len] = entry;
                        loop.subSystemList[i].subSystemList = next;
                        PlayerLoop.SetPlayerLoop(loop);
                        s_Installed = true;
                        return;
                    }
                }
            }

            var rootSub = loop.subSystemList;
            if (!ContainsSystem(rootSub, typeof(ActionScheduler)))
            {
                int len = rootSub != null ? rootSub.Length : 0;
                var next = new PlayerLoopSystem[len + 1];
                if (len > 0)
                {
                    Array.Copy(rootSub, next, len);
                }
                next[len] = entry;
                loop.subSystemList = next;
                PlayerLoop.SetPlayerLoop(loop);
            }
            s_Installed = true;
        }

        private static void Uninstall()
        {
            if (!s_Installed)
            {
                return;
            }
            s_Installed = false;

            var loop = PlayerLoop.GetCurrentPlayerLoop();
            bool modified = false;
            if (loop.subSystemList != null)
            {
                for (int i = 0; i < loop.subSystemList.Length; i++)
                {
                    if (RemoveSystem(ref loop.subSystemList[i].subSystemList, typeof(ActionScheduler)))
                    {
                        modified = true;
                    }
                }
                if (RemoveSystem(ref loop.subSystemList, typeof(ActionScheduler)))
                {
                    modified = true;
                }
            }

            if (modified)
            {
                PlayerLoop.SetPlayerLoop(loop);
            }
        }

        private static bool ContainsSystem(PlayerLoopSystem[] list, Type type)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].type == type) return true;
            }
            return false;
        }

        private static bool RemoveSystem(ref PlayerLoopSystem[] list, Type type)
        {
            if (list == null || list.Length == 0) return false;
            int kept = 0;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].type != type) kept++;
            }
            if (kept == list.Length) return false;

            var next = new PlayerLoopSystem[kept];
            int idx = 0;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i].type != type)
                {
                    next[idx++] = list[i];
                }
            }
            list = next;
            return true;
        }
    }
}
