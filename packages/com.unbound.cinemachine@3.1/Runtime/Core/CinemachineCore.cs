using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Unity.Cinemachine
{
    public static partial class CinemachineCore
    {
        public const string kPackageRoot = "Packages/com.unity.cinemachine";

        public enum Stage
        {
            Body = 0,
            Aim = 1,
            Noise = 2,
            Finalize = 3,
        }

        [Flags]
        public enum BlendHints
        {
            SphericalPosition = 1,
            CylindricalPosition = 2,
            ScreenSpaceAimWhenTargetsDiffer = 4,
            InheritPosition = 8,
            IgnoreTarget = 16,
            FreezeWhenBlendingOut = 32,
        }

        public delegate float AxisInputDelegate(string axisName);
        public delegate CinemachineBlendDefinition GetBlendOverrideDelegate(
            ICinemachineCamera fromVcam, ICinemachineCamera toVcam,
            CinemachineBlendDefinition defaultBlend, UnityEngine.Object owner);
        public delegate CinemachineBlend.IBlender GetCustomBlenderDelegate(
            ICinemachineCamera fromCam, ICinemachineCamera toCam);

        public partial struct BlendEventParams
        {
            public ICinemachineMixer Origin;
            public CinemachineBlend Blend;
        }

        [Serializable]
        public partial class BrainEvent : UnityEvent<CinemachineBrain>
        {
            public BrainEvent() { }
        }

        [Serializable]
        public partial class CameraEvent : UnityEvent<ICinemachineMixer, ICinemachineCamera>
        {
            public CameraEvent() { }
        }

        [Serializable]
        public partial class BlendEvent : UnityEvent<BlendEventParams>
        {
            public BlendEvent() { }
        }

        public static BrainEvent CameraUpdatedEvent = new BrainEvent();
        public static ICinemachineCamera.ActivationEvent CameraActivatedEvent = new ICinemachineCamera.ActivationEvent();
        public static CameraEvent CameraDeactivatedEvent = new CameraEvent();
        public static BlendEvent BlendCreatedEvent = new BlendEvent();
        public static CameraEvent BlendFinishedEvent = new CameraEvent();

        public static AxisInputDelegate GetInputAxis = GetInputAxisDefault;
        public static GetBlendOverrideDelegate GetBlendOverride;
        public static GetCustomBlenderDelegate GetCustomBlender;

        public static float UniformDeltaTimeOverride = -1f;
        public static float CurrentTimeOverride = -1f;

        private static readonly List<CinemachineVirtualCameraBase> s_ActiveCameras = new List<CinemachineVirtualCameraBase>(32);
        private static ICinemachineCamera s_SoloCamera;
        private static long s_ActivationSequence;
        private static bool s_HasManualUpdateFrame;
        private static int s_ManualUpdateFrame;
        private static float s_ManualDeltaTime = -1f;
        private static bool s_IgnoreTimeScale;
        private static int s_RoundRobinIndex;
        internal static Action s_OnResetCameraState;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeModule()
        {
            ResetCameraState();
        }

        public static void ResetCameraState()
        {
            s_ActiveCameras.Clear();
            CinemachineBrain.ClearActiveBrainsInternal();
            UpdateTracker.Clear();
            s_SoloCamera = null;
            s_CurrentUpdatingBrain = null;
            s_ActivationSequence = 0;
            s_HasManualUpdateFrame = false;
            s_ManualUpdateFrame = 0;
            s_ManualDeltaTime = -1f;
            s_IgnoreTimeScale = false;
            s_RoundRobinIndex = 0;
            UniformDeltaTimeOverride = -1f;
            CurrentTimeOverride = -1f;
            GetBlendOverride = null;
            GetCustomBlender = null;
            GetInputAxis = GetInputAxisDefault;
            CameraUpdatedEvent = new BrainEvent();
            CameraActivatedEvent = new ICinemachineCamera.ActivationEvent();
            CameraDeactivatedEvent = new CameraEvent();
            BlendCreatedEvent = new BlendEvent();
            BlendFinishedEvent = new CameraEvent();
            CinemachineImpulseManager.Instance.Clear();
            RuntimeUtility.DestroyScratchCollider();
            s_OnResetCameraState?.Invoke();
        }

        private static float GetInputAxisDefault(string axisName)
        {
            if (string.IsNullOrEmpty(axisName))
                return 0f;
            try { return Input.GetAxis(axisName); }
            catch { return 0f; }
        }

        public static float DeltaTime
        {
            get
            {
                if (UniformDeltaTimeOverride >= 0f)
                    return UniformDeltaTimeOverride;
                if (s_ManualDeltaTime >= 0f)
                    return s_ManualDeltaTime;
                return s_IgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
            }
        }

        public static float CurrentTime
        {
            get
            {
                if (CurrentTimeOverride >= 0f)
                    return CurrentTimeOverride;
                return s_IgnoreTimeScale ? Time.unscaledTime : Time.time;
            }
        }

        public static int CurrentUpdateFrame => s_HasManualUpdateFrame ? s_ManualUpdateFrame : Time.frameCount;

        public static ICinemachineCamera SoloCamera
        {
            get => s_SoloCamera;
            set => s_SoloCamera = value;
        }

        public static int VirtualCameraCount => s_ActiveCameras.Count;

        public static CinemachineVirtualCameraBase GetVirtualCamera(int index)
        {
            return index >= 0 && index < s_ActiveCameras.Count ? s_ActiveCameras[index] : null;
        }

        internal static long NextActivationSequence() => ++s_ActivationSequence;

        internal static CinemachineBrain s_CurrentUpdatingBrain;

        internal static void BeginManualUpdate(int frame, float deltaTime, bool ignoreTimeScale,
            out bool prevHasFrame, out int prevFrame, out float prevDelta, out bool prevIgnore)
        {
            prevHasFrame = s_HasManualUpdateFrame;
            prevFrame = s_ManualUpdateFrame;
            prevDelta = s_ManualDeltaTime;
            prevIgnore = s_IgnoreTimeScale;
            s_HasManualUpdateFrame = true;
            s_ManualUpdateFrame = frame;
            s_ManualDeltaTime = deltaTime;
            s_IgnoreTimeScale = ignoreTimeScale;
        }

        internal static void EndManualUpdate(bool prevHasFrame, int prevFrame, float prevDelta, bool prevIgnore)
        {
            s_HasManualUpdateFrame = prevHasFrame;
            s_ManualUpdateFrame = prevFrame;
            s_ManualDeltaTime = prevDelta;
            s_IgnoreTimeScale = prevIgnore;
        }

        internal static void AddActiveCamera(CinemachineVirtualCameraBase vcam)
        {
            if (vcam == null)
                return;
            for (int i = 0; i < s_ActiveCameras.Count; i++)
            {
                if (ReferenceEquals(s_ActiveCameras[i], vcam))
                {
                    vcam.m_ActivationSequence = NextActivationSequence();
                    return;
                }
            }
            vcam.m_ActivationSequence = NextActivationSequence();
            s_ActiveCameras.Add(vcam);
        }

        internal static void RemoveActiveCamera(CinemachineVirtualCameraBase vcam)
        {
            if (vcam == null)
                return;
            for (int i = s_ActiveCameras.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(s_ActiveCameras[i], vcam) || s_ActiveCameras[i] == null)
                    s_ActiveCameras.RemoveAt(i);
            }
        }

        internal static void UpdateStandbyCameras(Vector3 worldUp, float deltaTime)
        {
            int count = s_ActiveCameras.Count;
            if (count == 0)
                return;

            int frame = CurrentUpdateFrame;
            bool didRoundRobin = false;
            int start = s_RoundRobinIndex % count;
            for (int offset = 0; offset < count; offset++)
            {
                int idx = (start + offset) % count;
                var vcam = GetVirtualCamera(idx);
                if (vcam == null || !vcam.m_IsActiveAndEnabled)
                    continue;
                var mode = vcam.StandbyUpdate;
                if (mode == CinemachineVirtualCameraBase.StandbyUpdateMode.Never)
                    continue;
                if (mode == CinemachineVirtualCameraBase.StandbyUpdateMode.RoundRobin && didRoundRobin)
                    continue;
                if (vcam.m_HasLastUpdateFrame && vcam.m_LastUpdateFrame == frame)
                    continue;
                if (mode == CinemachineVirtualCameraBase.StandbyUpdateMode.Always)
                {
                    vcam.UpdateCameraState(worldUp, deltaTime);
                }
                else
                {
                    vcam.UpdateCameraState(worldUp, deltaTime);
                    s_RoundRobinIndex = (idx + 1) % count;
                    didRoundRobin = true;
                }
            }
        }

        public static bool IsLive(ICinemachineCamera vcam)
        {
            if (vcam == null)
                return false;
            int count = CinemachineBrain.ActiveBrainCount;
            for (int i = 0; i < count; i++)
            {
                var brain = CinemachineBrain.GetActiveBrain(i);
                if (brain != null && brain.IsLiveChild(vcam))
                    return true;
            }
            return false;
        }

        public static bool IsLiveInBlend(ICinemachineCamera vcam)
        {
            if (vcam == null)
                return false;
            int count = CinemachineBrain.ActiveBrainCount;
            for (int i = 0; i < count; i++)
            {
                var brain = CinemachineBrain.GetActiveBrain(i);
                if (brain != null && brain.IsLiveInBlend(vcam))
                    return true;
            }
            return false;
        }

        public static CinemachineBrain FindPotentialTargetBrain(CinemachineVirtualCameraBase vcam)
        {
            if (vcam == null)
                return null;
            int count = CinemachineBrain.ActiveBrainCount;
            for (int i = 0; i < count; i++)
            {
                var brain = CinemachineBrain.GetActiveBrain(i);
                if (brain != null && brain.OutputCamera != null && brain.IsValidChannel(vcam))
                    return brain;
            }
            for (int i = 0; i < count; i++)
            {
                var brain = CinemachineBrain.GetActiveBrain(i);
                if (brain != null && brain.IsValidChannel(vcam))
                    return brain;
            }
            return null;
        }

        public static void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            if (target == null)
                return;
            for (int i = 0; i < s_ActiveCameras.Count; i++)
            {
                var vcam = s_ActiveCameras[i];
                if (vcam != null)
                    vcam.OnTargetObjectWarped(target, positionDelta);
            }
        }
    }
}
