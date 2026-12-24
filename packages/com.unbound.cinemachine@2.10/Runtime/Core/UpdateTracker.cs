// MIT License - Copyright (c) 2026 Unbound Contributors
using System.Collections.Generic;
using UnityEngine;

namespace Cinemachine
{
    internal class UpdateTracker
    {
        public enum UpdateClock
        {
            Fixed = 0,
            Late = 1
        }

        private class UpdateStatus
        {
            private const int kWindowSize = 30;
            private int windowStart;
            private int numWindowLateUpdateMoves;
            private int numWindowFixedUpdateMoves;
            private int numWindows;
            private int lastFrameUpdated;
            private Matrix4x4 lastPos;

            public UpdateClock PreferredUpdate { get; private set; }

            public UpdateStatus(int currentFrame, Matrix4x4 pos)
            {
                windowStart = currentFrame;
                lastFrameUpdated = Time.frameCount;
                lastPos = pos;
                PreferredUpdate = UpdateClock.Late;
            }

            public void OnUpdate(int currentFrame, UpdateClock currentClock, Matrix4x4 pos)
            {
                if (lastPos == pos)
                    return;

                if (currentClock == UpdateClock.Late)
                    ++numWindowLateUpdateMoves;
                else if (lastFrameUpdated != currentFrame)
                    ++numWindowFixedUpdateMoves;

                lastPos = pos;

                UpdateClock choice = UpdateClock.Late;
                if (numWindowFixedUpdateMoves > 3 && numWindowLateUpdateMoves < numWindowFixedUpdateMoves / 3)
                    choice = UpdateClock.Fixed;
                if (numWindows == 0)
                    PreferredUpdate = choice;

                if (windowStart + kWindowSize <= currentFrame)
                {
                    PreferredUpdate = choice;
                    ++numWindows;
                    windowStart = currentFrame;
                    numWindowLateUpdateMoves = numWindowFixedUpdateMoves = 0;
                }
            }
        }

        private static readonly Dictionary<Transform, UpdateStatus> mUpdateStatus = new Dictionary<Transform, UpdateStatus>(32);
        private static readonly List<Transform> sToDelete = new List<Transform>(8);
        private static float mLastUpdateTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeModule()
        {
            mUpdateStatus.Clear();
            sToDelete.Clear();
            mLastUpdateTime = 0f;
        }

        private static void UpdateTargets(UpdateClock currentClock)
        {
            int currentFrame = Time.frameCount;
            sToDelete.Clear();
            foreach (var kv in mUpdateStatus)
            {
                if (kv.Key == null)
                    sToDelete.Add(kv.Key);
                else
                    kv.Value.OnUpdate(currentFrame, currentClock, kv.Key.localToWorldMatrix);
            }
            for (int i = 0; i < sToDelete.Count; ++i)
                mUpdateStatus.Remove(sToDelete[i]);
            sToDelete.Clear();
        }

        public static UpdateClock GetPreferredUpdate(Transform target)
        {
            if (Application.isPlaying && target != null)
            {
                if (mUpdateStatus.TryGetValue(target, out UpdateStatus status))
                    return status.PreferredUpdate;

                status = new UpdateStatus(Time.frameCount, target.localToWorldMatrix);
                mUpdateStatus[target] = status;
            }
            return UpdateClock.Late;
        }

        public static void OnUpdate(UpdateClock currentClock)
        {
            float currentTime = CinemachineCore.CurrentTime;
            if (currentTime != mLastUpdateTime)
            {
                mLastUpdateTime = currentTime;
                UpdateTargets(currentClock);
            }
        }
    }
}
