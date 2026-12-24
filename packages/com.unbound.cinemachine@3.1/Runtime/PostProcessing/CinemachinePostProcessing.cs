#if CINEMACHINE_POST_PROCESSING_V2
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachinePostProcessing : CinemachineExtension
    {
        public static float s_VolumePriority = 1000f;

        public float Weight = 1f;
        [FormerlySerializedAs("m_FocusTracking")]
        public FocusTrackingMode FocusTracking = FocusTrackingMode.None;
        [FormerlySerializedAs("m_FocusTarget")]
        public Transform FocusTarget;
        [FormerlySerializedAs("m_FocusOffset")]
        public float FocusOffset = 0f;
        [FormerlySerializedAs("m_Profile")]
        public PostProcessProfile Profile;

        public enum FocusTrackingMode
        {
            None = 0,
            LookAtTarget = 1,
            FollowTarget = 2,
            CustomTarget = 3,
            Camera = 4,
        }

        private float m_CalculatedFocusDistance;

        public CinemachinePostProcessing() { }

        public bool IsValid => Profile != null;
        public float CalculatedFocusDistance => m_CalculatedFocusDistance;

        public void InvalidateCachedProfile() { }

        protected override void OnEnable() => base.OnEnable();
        protected override void OnDestroy() => base.OnDestroy();

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || !IsValid)
                return;

            state.AddCustomBlendable(new CameraState.CustomBlendableItems.Item
            {
                Custom = Profile,
                Weight = Mathf.Clamp01(Weight),
            });
        }
    }
}
#endif
