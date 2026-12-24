using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;

namespace Unity.Netcode
{
    public struct NetworkListEvent<T>
    {
        public enum EventType : byte
        {
            Add = 0,
            Insert = 1,
            Remove = 2,
            RemoveAt = 3,
            Value = 4,
            Clear = 5,
            Full = 6,
        }

        public EventType Type;
        public int Index;
        public T Value;
        public T PreviousValue;
    }

    [Serializable]
    [GenerateSerializationForGenericParameter(0)]
    public class NetworkList<T> : NetworkVariableBase where T : unmanaged, IEquatable<T>
    {
        public delegate void OnListChangedDelegate(NetworkListEvent<T> changeEvent);

        public event OnListChangedDelegate OnListChanged;

        private NativeList<T> m_List;
        private NativeList<NetworkListEvent<T>> m_DirtyEvents;
        private int m_LastModifiedTick;
        private bool m_FullSyncDirty;
        private bool m_Disposed;

        public int Count => m_List.IsCreated ? m_List.Length : 0;
        public int LastModifiedTick => m_LastModifiedTick;

        public NetworkList() : this(null, DefaultReadPerm, DefaultWritePerm)
        {
        }

        public NetworkList(
            IEnumerable<T> values = null,
            NetworkVariableReadPermission readPerm = DefaultReadPerm,
            NetworkVariableWritePermission writePerm = DefaultWritePerm)
            : base(readPerm, writePerm)
        {
            m_List = new NativeList<T>(16, Allocator.Persistent);
            m_DirtyEvents = new NativeList<NetworkListEvent<T>>(16, Allocator.Persistent);
            if (values != null)
            {
                foreach (var v in values)
                {
                    m_List.Add(v);
                }
            }
            SetDirty(false);
        }

        private bool CheckWritePermission()
        {
            if (m_NetworkBehaviour != null && m_NetworkBehaviour.IsSpawned)
            {
                var nm = m_NetworkBehaviour.NetworkManager;
                if (nm != null && !CanClientWrite(nm.LocalClientId))
                {
                    NetworkLog.LogWarning($"Client {nm.LocalClientId} does not have write permission to NetworkList<{typeof(T).Name}>.");
                    return false;
                }
            }
            return true;
        }

        private void RecordEvent(NetworkListEvent<T> ev)
        {
            if (m_NetworkBehaviour != null && m_NetworkBehaviour.NetworkManager != null)
            {
                m_LastModifiedTick = m_NetworkBehaviour.NetworkManager.LocalTime.Tick;
            }
            if (m_DirtyEvents.IsCreated)
            {
                m_DirtyEvents.Add(ev);
            }
            MarkNetworkBehaviourDirty();
            OnListChanged?.Invoke(ev);
        }

        public T this[int index]
        {
            get => m_List[index];
            set => Set(index, value, false);
        }

        public void Set(int index, T value, bool forceUpdate = false)
        {
            if (m_Disposed || !CheckWritePermission()) return;
            T prev = m_List[index];
            if (!forceUpdate && prev.Equals(value)) return;
            m_List[index] = value;
            RecordEvent(new NetworkListEvent<T>
            {
                Type = NetworkListEvent<T>.EventType.Value,
                Index = index,
                Value = value,
                PreviousValue = prev,
            });
        }

        public void Add(T item)
        {
            if (m_Disposed || !CheckWritePermission()) return;
            m_List.Add(item);
            RecordEvent(new NetworkListEvent<T>
            {
                Type = NetworkListEvent<T>.EventType.Add,
                Index = m_List.Length - 1,
                Value = item,
            });
        }

        public void Insert(int index, T item)
        {
            if (m_Disposed || !CheckWritePermission()) return;
            if (index < 0 || index > m_List.Length) throw new ArgumentOutOfRangeException(nameof(index));
            m_List.Add(default);
            for (int i = m_List.Length - 1; i > index; i--)
            {
                m_List[i] = m_List[i - 1];
            }
            m_List[index] = item;
            RecordEvent(new NetworkListEvent<T>
            {
                Type = NetworkListEvent<T>.EventType.Insert,
                Index = index,
                Value = item,
            });
        }

        public bool Remove(T item)
        {
            if (m_Disposed || !CheckWritePermission()) return false;
            int idx = IndexOf(item);
            if (idx < 0) return false;
            RemoveAtInternal(idx);
            RecordEvent(new NetworkListEvent<T>
            {
                Type = NetworkListEvent<T>.EventType.Remove,
                Index = idx,
                Value = item,
            });
            return true;
        }

        public void RemoveAt(int index)
        {
            if (m_Disposed || !CheckWritePermission()) return;
            if (index < 0 || index >= m_List.Length) throw new ArgumentOutOfRangeException(nameof(index));
            T removed = m_List[index];
            RemoveAtInternal(index);
            RecordEvent(new NetworkListEvent<T>
            {
                Type = NetworkListEvent<T>.EventType.RemoveAt,
                Index = index,
                Value = removed,
            });
        }

        private void RemoveAtInternal(int index)
        {
            int last = m_List.Length - 1;
            for (int i = index; i < last; i++)
            {
                m_List[i] = m_List[i + 1];
            }
            m_List.ResizeUninitialized(last);
        }

        public void Clear()
        {
            if (m_Disposed || !CheckWritePermission()) return;
            m_List.Clear();
            RecordEvent(new NetworkListEvent<T>
            {
                Type = NetworkListEvent<T>.EventType.Clear,
                Index = 0,
            });
        }

        public bool Contains(T item) => IndexOf(item) >= 0;

        public int IndexOf(T item)
        {
            if (!m_List.IsCreated) return -1;
            for (int i = 0; i < m_List.Length; i++)
            {
                if (m_List[i].Equals(item)) return i;
            }
            return -1;
        }

        public NativeArray<T>.ReadOnly AsNativeArray()
        {
            return m_List.AsArray().AsReadOnly();
        }

        public IEnumerator<T> GetEnumerator()
        {
            if (!m_List.IsCreated) yield break;
            for (int i = 0; i < m_List.Length; i++)
            {
                yield return m_List[i];
            }
        }

        public override bool IsDirty()
        {
            return m_FullSyncDirty || (m_DirtyEvents.IsCreated && m_DirtyEvents.Length > 0);
        }

        public override void SetDirty(bool isDirty)
        {
            m_FullSyncDirty = isDirty;
            base.SetDirty(isDirty);
        }

        public override void ResetDirty()
        {
            m_FullSyncDirty = false;
            if (m_DirtyEvents.IsCreated)
            {
                m_DirtyEvents.Clear();
            }
            base.ResetDirty();
        }

        public override void WriteField(FastBufferWriter writer)
        {
            int count = m_List.IsCreated ? m_List.Length : 0;
            writer.WriteUnmanagedSafe(in count);
            for (int i = 0; i < count; i++)
            {
                T item = m_List[i];
                NetworkVariableSerialization<T>.Write(writer, ref item);
            }
        }

        public override void ReadField(FastBufferReader reader)
        {
            reader.ReadUnmanagedSafe(out int count);
            if (!m_List.IsCreated)
            {
                m_List = new NativeList<T>(Math.Max(16, count), Allocator.Persistent);
            }
            m_List.Clear();
            for (int i = 0; i < count; i++)
            {
                T item = default;
                NetworkVariableSerialization<T>.Read(reader, ref item);
                m_List.Add(item);
            }
            m_FullSyncDirty = false;
            if (m_DirtyEvents.IsCreated)
            {
                m_DirtyEvents.Clear();
            }
        }

        internal override void WriteFullDelta(FastBufferWriter writer)
        {
            int one = 1;
            writer.WriteUnmanagedSafe(in one);
            writer.WriteByteSafe((byte)NetworkListEvent<T>.EventType.Full);
            int zeroIdx = 0;
            writer.WriteUnmanagedSafe(in zeroIdx);
            WriteField(writer);
        }

        public override void WriteDelta(FastBufferWriter writer)
        {
            if (m_FullSyncDirty)
            {
                WriteFullDelta(writer);
                return;
            }

            int count = m_DirtyEvents.IsCreated ? m_DirtyEvents.Length : 0;
            writer.WriteUnmanagedSafe(in count);
            for (int i = 0; i < count; i++)
            {
                var ev = m_DirtyEvents[i];
                writer.WriteByteSafe((byte)ev.Type);
                writer.WriteUnmanagedSafe(in ev.Index);
                if (ev.Type == NetworkListEvent<T>.EventType.Full)
                {
                    WriteField(writer);
                    continue;
                }
                if (ev.Type == NetworkListEvent<T>.EventType.Add
                    || ev.Type == NetworkListEvent<T>.EventType.Insert
                    || ev.Type == NetworkListEvent<T>.EventType.Remove
                    || ev.Type == NetworkListEvent<T>.EventType.Value)
                {
                    T val = ev.Value;
                    NetworkVariableSerialization<T>.Write(writer, ref val);
                }
                if (ev.Type == NetworkListEvent<T>.EventType.Value)
                {
                    T prev = ev.PreviousValue;
                    NetworkVariableSerialization<T>.Write(writer, ref prev);
                }
            }
        }

        public override void ReadDelta(FastBufferReader reader, bool keepDirtyDelta)
        {
            reader.ReadUnmanagedSafe(out int count);
            for (int i = 0; i < count; i++)
            {
                reader.ReadByteSafe(out byte typeByte);
                var evType = (NetworkListEvent<T>.EventType)typeByte;
                reader.ReadUnmanagedSafe(out int index);
                T val = default;
                T prev = default;

                if (evType == NetworkListEvent<T>.EventType.Add
                    || evType == NetworkListEvent<T>.EventType.Insert
                    || evType == NetworkListEvent<T>.EventType.Remove
                    || evType == NetworkListEvent<T>.EventType.Value)
                {
                    NetworkVariableSerialization<T>.Read(reader, ref val);
                }
                if (evType == NetworkListEvent<T>.EventType.Value)
                {
                    NetworkVariableSerialization<T>.Read(reader, ref prev);
                }

                var ev = new NetworkListEvent<T>
                {
                    Type = evType,
                    Index = index,
                    Value = val,
                    PreviousValue = prev,
                };

                switch (evType)
                {
                    case NetworkListEvent<T>.EventType.Add:
                        m_List.Add(val);
                        ev.Index = m_List.Length - 1;
                        break;
                    case NetworkListEvent<T>.EventType.Insert:
                        if (index >= 0 && index <= m_List.Length)
                        {
                            m_List.Add(default);
                            for (int j = m_List.Length - 1; j > index; j--) m_List[j] = m_List[j - 1];
                            m_List[index] = val;
                        }
                        break;
                    case NetworkListEvent<T>.EventType.Remove:
                    case NetworkListEvent<T>.EventType.RemoveAt:
                        if (index >= 0 && index < m_List.Length)
                        {
                            ev.Value = m_List[index];
                            RemoveAtInternal(index);
                        }
                        break;
                    case NetworkListEvent<T>.EventType.Value:
                        if (index >= 0 && index < m_List.Length)
                        {
                            ev.PreviousValue = m_List[index];
                            m_List[index] = val;
                        }
                        break;
                    case NetworkListEvent<T>.EventType.Clear:
                        m_List.Clear();
                        break;
                    case NetworkListEvent<T>.EventType.Full:
                        ReadField(reader);
                        break;
                }

                if (keepDirtyDelta)
                {
                    if (evType == NetworkListEvent<T>.EventType.Full)
                    {
                        m_FullSyncDirty = true;
                        MarkNetworkBehaviourDirty();
                    }
                    else if (m_DirtyEvents.IsCreated)
                    {
                        m_DirtyEvents.Add(ev);
                        MarkNetworkBehaviourDirty();
                    }
                }

                OnListChanged?.Invoke(ev);
            }
        }

        public override void Dispose()
        {
            if (m_Disposed) return;
            m_Disposed = true;
            if (m_List.IsCreated)
            {
                m_List.Dispose();
            }
            if (m_DirtyEvents.IsCreated)
            {
                m_DirtyEvents.Dispose();
            }
            OnListChanged = null;
            base.Dispose();
        }
    }
}
