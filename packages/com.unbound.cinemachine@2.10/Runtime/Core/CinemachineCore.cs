// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cinemachine
{
    public sealed class CinemachineCore
    {
        public enum Stage
        {
            Body = 0,
            Aim = 1,
            Noise = 2,
            Finalize = 3
        }

        public delegate float AxisInputDelegate(string axisName);
        public delegate CinemachineBlendDefinition GetBlendOverrideDelegate(
            ICinemachineCamera fromVcam, ICinemachineCamera toVcam,
            CinemachineBlendDefinition defaultBlend, MonoBehaviour owner);

        public static readonly int kStreamingVersion = 20170927;
        public static bool sShowHiddenObjects = false;
        public static AxisInputDelegate GetInputAxis = DefaultGetInputAxis;
        public static float UniformDeltaTimeOverride = -1f;
        public static float CurrentTimeOverride = -1f;
        public static GetBlendOverrideDelegate GetBlendOverride;
        public static CinemachineBrain.BrainEvent CameraUpdatedEvent = new CinemachineBrain.BrainEvent();
        public static CinemachineBrain.BrainEvent CameraCutEvent = new CinemachineBrain.BrainEvent();

        internal enum UpdateFilter
        {
            Fixed = 0,
            Late = 1,
            Smart = 8,
            SmartFixed = Smart | Fixed,
            SmartLate = Smart | Late
        }

        private class UpdateStatus
        {
            public int lastUpdateFrame;
            public int lastUpdateFixedFrame;
            public UpdateTracker.UpdateClock lastUpdateMode;
            public float lastUpdateDeltaTime;
        }

        private static CinemachineCore sInstance;

        public static CinemachineCore Instance
        {
            get
            {
                if (sInstance == null)
                    sInstance = new CinemachineCore();
                return sInstance;
            }
        }

        public static float DeltaTime => UniformDeltaTimeOverride >= 0f ? UniformDeltaTimeOverride : Time.deltaTime;
        public static float CurrentTime => CurrentTimeOverride >= 0f ? CurrentTimeOverride : Time.time;

        private readonly List<CinemachineBrain> mActiveBrains = new List<CinemachineBrain>(4);
        private readonly List<CinemachineVirtualCameraBase> mActiveCameras = new List<CinemachineVirtualCameraBase>(16);
        private readonly List<List<CinemachineVirtualCameraBase>> mAllCameras = new List<List<CinemachineVirtualCameraBase>>(8);
        private readonly Dictionary<CinemachineVirtualCameraBase, UpdateStatus> mUpdateStatus = new Dictionary<CinemachineVirtualCameraBase, UpdateStatus>(16);

        private bool m_ActiveCamerasDirty;
        private CinemachineVirtualCameraBase mRoundRobinVcamLastFrame;
        private int mCurrentUpdateFrame = -1;
        private int mFixedFrameCount;
        internal UpdateFilter CurrentUpdateFilter { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeModule()
        {
            sInstance = null;
            UniformDeltaTimeOverride = -1f;
            CurrentTimeOverride = -1f;
            GetBlendOverride = null;
            GetInputAxis = DefaultGetInputAxis;
            CameraUpdatedEvent = new CinemachineBrain.BrainEvent();
            CameraCutEvent = new CinemachineBrain.BrainEvent();
        }

        private static float DefaultGetInputAxis(string axisName)
        {
            if (string.IsNullOrEmpty(axisName))
                return 0f;
            try
            {
                return Input.GetAxis(axisName);
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        public int BrainCount => mActiveBrains.Count;

        public CinemachineBrain GetActiveBrain(int index)
        {
            return mActiveBrains[index];
        }

        internal void AddActiveBrain(CinemachineBrain brain)
        {
            RemoveActiveBrain(brain);
            mActiveBrains.Insert(0, brain);
        }

        internal void RemoveActiveBrain(CinemachineBrain brain)
        {
            mActiveBrains.Remove(brain);
        }

        public int VirtualCameraCount
        {
            get
            {
                if (m_ActiveCamerasDirty)
                    RebuildActiveCameraList();
                return mActiveCameras.Count;
            }
        }

        public CinemachineVirtualCameraBase GetVirtualCamera(int index)
        {
            if (m_ActiveCamerasDirty)
                RebuildActiveCameraList();
            return mActiveCameras[index];
        }

        internal void AddActiveCamera(CinemachineVirtualCameraBase vcam)
        {
            if (vcam == null)
                return;
            RemoveActiveCamera(vcam);

            int insertLevel;
            for (insertLevel = 0; insertLevel < mAllCameras.Count; ++insertLevel)
            {
                if (vcam.m_Priority >= mAllCameras[insertLevel][0].m_Priority)
                    break;
            }
            if (insertLevel < mAllCameras.Count && mAllCameras[insertLevel][0].m_Priority == vcam.m_Priority)
            {
                // Equal priority: most recently activated / promoted is first (index 0)
                mAllCameras[insertLevel].Insert(0, vcam);
            }
            else
            {
                var list = new List<CinemachineVirtualCameraBase>(4) { vcam };
                mAllCameras.Insert(insertLevel, list);
            }
            m_ActiveCamerasDirty = true;
        }

        internal void RemoveActiveCamera(CinemachineVirtualCameraBase vcam)
        {
            for (int i = 0; i < mAllCameras.Count; ++i)
            {
                var list = mAllCameras[i];
                if (list.Remove(vcam))
                {
                    if (list.Count == 0)
                        mAllCameras.RemoveAt(i);
                    m_ActiveCamerasDirty = true;
                    break;
                }
            }
            if (mRoundRobinVcamLastFrame == vcam)
                mRoundRobinVcamLastFrame = null;
            mUpdateStatus.Remove(vcam);
        }

        internal void CameraDestroyed(CinemachineVirtualCameraBase vcam)
        {
            RemoveActiveCamera(vcam);
            mActiveCameras.Remove(vcam);
        }

        internal void CameraEnabled(CinemachineVirtualCameraBase vcam)
        {
            int parentLevel = 0;
            for (ICinemachineCamera p = vcam.ParentCamera; p != null; p = p.ParentCamera)
                ++parentLevel;
            if (parentLevel == 0)
                AddActiveCamera(vcam);
            else
                RemoveActiveCamera(vcam);
        }

        internal void CameraDisabled(CinemachineVirtualCameraBase vcam)
        {
            RemoveActiveCamera(vcam);
        }

        internal void MoveToTopOfPrioritySubqueue(CinemachineVirtualCameraBase vcam)
        {
            if (vcam == null || !vcam.isActiveAndEnabled || vcam.ParentCamera != null)
                return;
            AddActiveCamera(vcam);
        }

        private void RebuildActiveCameraList()
        {
            mActiveCameras.Clear();
            for (int i = 0; i < mAllCameras.Count; ++i)
            {
                var bucket = mAllCameras[i];
                for (int j = 0; j < bucket.Count; ++j)
                {
                    var vcam = bucket[j];
                    if (vcam != null && vcam.ParentCamera == null)
                        mActiveCameras.Add(vcam);
                }
            }
            m_ActiveCamerasDirty = false;
        }

        internal bool UpdateAllActiveVirtualCameras(int layerMask, Vector3 worldUp, float deltaTime)
        {
            if (m_ActiveCamerasDirty)
                RebuildActiveCameraList();

            int numCameras = mActiveCameras.Count;
            bool isFixed = CurrentUpdateFilter == UpdateFilter.Fixed || CurrentUpdateFilter == UpdateFilter.SmartFixed;
            if (isFixed)
                ++mFixedFrameCount;

            int now = Time.frameCount;
            bool newFrame = now != mCurrentUpdateFrame;
            if (newFrame)
                mCurrentUpdateFrame = now;

            CinemachineVirtualCameraBase roundRobinCandidate = null;
            bool pastLastRoundRobin = (mRoundRobinVcamLastFrame == null);

            bool checkMask = layerMask != -1;
            for (int i = 0; i < numCameras; ++i)
            {
                var vcam = mActiveCameras[i];
                if (ReferenceEquals(vcam, null))
                    continue;
                if (checkMask && ((1 << vcam.gameObject.layer) & layerMask) == 0)
                    continue;

                bool isLive = IsLive(vcam);
                if (isLive)
                {
                    UpdateVirtualCamera(vcam, worldUp, deltaTime);
                }
                else
                {
                    switch (vcam.m_StandbyUpdate)
                    {
                        case CinemachineVirtualCameraBase.StandbyUpdateMode.Always:
                            UpdateVirtualCamera(vcam, worldUp, deltaTime);
                            break;
                        case CinemachineVirtualCameraBase.StandbyUpdateMode.RoundRobin:
                            if (roundRobinCandidate == null && pastLastRoundRobin)
                                roundRobinCandidate = vcam;
                            if (ReferenceEquals(vcam, mRoundRobinVcamLastFrame))
                                pastLastRoundRobin = true;
                            break;
                        case CinemachineVirtualCameraBase.StandbyUpdateMode.Never:
                        default:
                            break;
                    }
                }
            }

            if (roundRobinCandidate == null && mRoundRobinVcamLastFrame != null)
            {
                for (int i = 0; i < numCameras; ++i)
                {
                    var vcam = mActiveCameras[i];
                    if (vcam != null && vcam.isActiveAndEnabled
                        && ((1 << vcam.gameObject.layer) & layerMask) != 0
                        && vcam.m_StandbyUpdate == CinemachineVirtualCameraBase.StandbyUpdateMode.RoundRobin
                        && !IsLive(vcam))
                    {
                        roundRobinCandidate = vcam;
                        break;
                    }
                }
            }

            if (roundRobinCandidate != null)
            {
                mRoundRobinVcamLastFrame = roundRobinCandidate;
                UpdateVirtualCamera(roundRobinCandidate, worldUp, deltaTime);
            }

            return true;
        }

        internal bool UpdateVirtualCamera(CinemachineVirtualCameraBase vcam, Vector3 worldUp, float deltaTime)
        {
            if (vcam == null)
                return false;

            bool isSmart = (CurrentUpdateFilter & UpdateFilter.Smart) != 0;
            UpdateTracker.UpdateClock updateClock = (UpdateTracker.UpdateClock)(CurrentUpdateFilter & ~UpdateFilter.Smart);
            if (isSmart)
            {
                Transform updateTarget = GetUpdateTarget(vcam);
                if (updateTarget != null && UpdateTracker.GetPreferredUpdate(updateTarget) != updateClock)
                    return false;
            }

            if (!mUpdateStatus.TryGetValue(vcam, out UpdateStatus status))
            {
                status = new UpdateStatus
                {
                    lastUpdateDeltaTime = -2f,
                    lastUpdateMode = UpdateTracker.UpdateClock.Late,
                    lastUpdateFrame = Time.frameCount - 2,
                    lastUpdateFixedFrame = mFixedFrameCount - 2
                };
                mUpdateStatus[vcam] = status;
            }

            int frameDelta = (updateClock == UpdateTracker.UpdateClock.Late)
                ? Time.frameCount - status.lastUpdateFrame
                : mFixedFrameCount - status.lastUpdateFixedFrame;

            if (deltaTime >= 0f && frameDelta == 0 && status.lastUpdateMode == updateClock && status.lastUpdateDeltaTime == deltaTime && vcam.PreviousStateIsValid)
                return false;

            status.lastUpdateMode = updateClock;
            status.lastUpdateFrame = Time.frameCount;
            status.lastUpdateFixedFrame = mFixedFrameCount;
            status.lastUpdateDeltaTime = deltaTime;

            vcam.InternalUpdateCameraState(worldUp, deltaTime);
            return true;
        }

        private static Transform GetUpdateTarget(CinemachineVirtualCameraBase vcam)
        {
            if (vcam == null || vcam.gameObject == null)
                return null;
            Transform target = vcam.LookAt;
            if (target != null)
                return target;
            target = vcam.Follow;
            if (target != null)
                return target;
            return vcam.transform;
        }

        internal UpdateTracker.UpdateClock GetVcamUpdateStatus(CinemachineVirtualCameraBase vcam)
        {
            if (vcam != null && mUpdateStatus.TryGetValue(vcam, out UpdateStatus status))
                return status.lastUpdateMode;
            return UpdateTracker.UpdateClock.Late;
        }

        public bool IsLive(ICinemachineCamera vcam)
        {
            if (vcam != null)
            {
                int count = mActiveBrains.Count;
                if (count == 1)
                {
                    CinemachineBrain b = mActiveBrains[0];
                    return !ReferenceEquals(b, null) && b.IsLive(vcam);
                }
                for (int i = 0; i < count; ++i)
                {
                    CinemachineBrain b = mActiveBrains[i];
                    if (!ReferenceEquals(b, null) && b.IsLive(vcam))
                        return true;
                }
            }
            return false;
        }

        public bool IsLiveInBlend(ICinemachineCamera vcam)
        {
            if (vcam != null)
            {
                for (int i = 0; i < BrainCount; ++i)
                {
                    CinemachineBrain b = GetActiveBrain(i);
                    if (b != null && b.IsLiveInBlend(vcam))
                        return true;
                }
            }
            return false;
        }

        public void GenerateCameraActivationEvent(ICinemachineCamera vcam, ICinemachineCamera vcamFrom)
        {
            if (vcam != null)
            {
                for (int i = 0; i < BrainCount; ++i)
                {
                    CinemachineBrain b = GetActiveBrain(i);
                    if (b != null && b.IsLive(vcam))
                        b.m_CameraActivatedEvent.Invoke(vcam, vcamFrom);
                }
            }
        }

        public void GenerateCameraCutEvent(ICinemachineCamera vcam)
        {
            if (vcam != null)
            {
                for (int i = 0; i < BrainCount; ++i)
                {
                    CinemachineBrain b = GetActiveBrain(i);
                    if (b != null && b.IsLive(vcam))
                    {
                        b.m_CameraCutEvent.Invoke(b);
                        CameraCutEvent.Invoke(b);
                    }
                }
            }
        }

        public CinemachineBrain FindPotentialTargetBrain(CinemachineVirtualCameraBase vcam)
        {
            int numBrains = BrainCount;
            if (vcam != null && numBrains > 1)
            {
                int layer = 1 << vcam.gameObject.layer;
                for (int i = 0; i < numBrains; ++i)
                {
                    CinemachineBrain b = GetActiveBrain(i);
                    if (b != null && b.OutputCamera != null && (b.OutputCamera.cullingMask & layer) != 0)
                        return b;
                }
            }
            for (int i = 0; i < numBrains; ++i)
            {
                CinemachineBrain b = GetActiveBrain(i);
                if (b != null)
                    return b;
            }
            return null;
        }

        public void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            if (m_ActiveCamerasDirty)
                RebuildActiveCameraList();
            for (int i = 0; i < mActiveCameras.Count; ++i)
            {
                var vcam = mActiveCameras[i];
                if (vcam != null)
                    vcam.OnTargetObjectWarped(target, positionDelta);
            }
        }
    }
}
