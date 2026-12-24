using System.Collections.Generic;
using UnityEngine;

namespace Unity.Cinemachine
{
    /// <summary>
    /// Tracks target Transform motion across FixedUpdate and LateUpdate clocks so
    /// CinemachineBrain.UpdateMethods.SmartUpdate updates each virtual camera on the
    /// clock that actually drives its target.
    /// </summary>
    internal static class UpdateTracker
    {
        public enum UpdateClock
        {
            Fixed,
            Late,
        }

        private const int kWindowSize = 5;

        private struct UpdateStatus
        {
            public int WindowStart;
            public int NumWindowLateUpdateMoves;
            public int NumWindowFixedUpdateMoves;
            public Matrix4x4 LastPos;
            public UpdateClock PreferredUpdate;

            public UpdateStatus(int currentFrame, Matrix4x4 pos)
            {
                WindowStart = currentFrame;
                NumWindowLateUpdateMoves = 0;
                NumWindowFixedUpdateMoves = 0;
                LastPos = pos;
                PreferredUpdate = UpdateClock.Late;
            }

            public void OnUpdate(int currentFrame, UpdateClock currentClock, Matrix4x4 pos)
            {
                if (LastPos != pos)
                {
                    if (currentClock == UpdateClock.Late)
                        ++NumWindowLateUpdateMoves;
                    else
                        ++NumWindowFixedUpdateMoves;
                    LastPos = pos;
                }

                if (currentFrame - WindowStart >= kWindowSize)
                {
                    if (NumWindowLateUpdateMoves > 0)
                        PreferredUpdate = UpdateClock.Late;
                    else if (NumWindowFixedUpdateMoves > 0)
                        PreferredUpdate = UpdateClock.Fixed;

                    WindowStart = currentFrame;
                    NumWindowLateUpdateMoves = 0;
                    NumWindowFixedUpdateMoves = 0;
                }
            }
        }

        private static readonly Dictionary<Transform, int> s_Index = new Dictionary<Transform, int>(32);
        private static readonly List<Transform> s_Targets = new List<Transform>(32);
        private static readonly List<UpdateStatus> s_Status = new List<UpdateStatus>(32);
        private static int s_LastLateUpdateFrame = -1;
        private static float s_LastFixedUpdateTime = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeModule()
        {
            Clear();
        }

        internal static void Clear()
        {
            s_Index.Clear();
            s_Targets.Clear();
            s_Status.Clear();
            s_LastLateUpdateFrame = -1;
            s_LastFixedUpdateTime = -1f;
        }

        public static UpdateClock GetPreferredUpdate(Transform target)
        {
            if (ReferenceEquals(target, null) || target == null)
                return UpdateClock.Late;

            if (s_Index.TryGetValue(target, out int idx))
                return s_Status[idx].PreferredUpdate;

            int newIdx = s_Targets.Count;
            s_Targets.Add(target);
            s_Status.Add(new UpdateStatus(Time.frameCount, target.localToWorldMatrix));
            s_Index[target] = newIdx;
            return UpdateClock.Late;
        }

        public static void OnUpdate(UpdateClock currentClock)
        {
            int currentFrame = Time.frameCount;
            if (currentClock == UpdateClock.Late)
            {
                if (s_LastLateUpdateFrame == currentFrame)
                    return;
                s_LastLateUpdateFrame = currentFrame;
            }
            else
            {
                float fixedTime = Time.fixedTime;
                if (s_LastFixedUpdateTime == fixedTime)
                    return;
                s_LastFixedUpdateTime = fixedTime;
            }

            for (int i = s_Targets.Count - 1; i >= 0; --i)
            {
                Transform target = s_Targets[i];
                if (target == null)
                {
                    RemoveAtSwapBack(i);
                    continue;
                }

                UpdateStatus status = s_Status[i];
                status.OnUpdate(currentFrame, currentClock, target.localToWorldMatrix);
                s_Status[i] = status;
            }
        }

        private static void RemoveAtSwapBack(int index)
        {
            Transform removed = s_Targets[index];
            int last = s_Targets.Count - 1;
            if (index != last)
            {
                Transform moved = s_Targets[last];
                s_Targets[index] = moved;
                s_Status[index] = s_Status[last];
                if (!ReferenceEquals(moved, null))
                    s_Index[moved] = index;
            }
            s_Targets.RemoveAt(last);
            s_Status.RemoveAt(last);
            if (!ReferenceEquals(removed, null))
                s_Index.Remove(removed);
        }
    }
}
