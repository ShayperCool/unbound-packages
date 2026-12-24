using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [ExecuteAlways]
    public partial class CinemachineRecomposer : CinemachineExtension
    {
        [FormerlySerializedAs("m_ApplyAfter")]
        public CinemachineCore.Stage ApplyAfter = CinemachineCore.Stage.Finalize;
        [FormerlySerializedAs("m_Tilt")]
        public float Tilt = 0f;
        [FormerlySerializedAs("m_Pan")]
        public float Pan = 0f;
        [FormerlySerializedAs("m_Dutch")]
        public float Dutch = 0f;
        [Delayed]
        [FormerlySerializedAs("m_ZoomScale")]
        public float ZoomScale = 1f;
        [FormerlySerializedAs("m_FollowAttachment")]
        public float FollowAttachment = 1f;
        [FormerlySerializedAs("m_LookAtAttachment")]
        public float LookAtAttachment = 1f;

        public CinemachineRecomposer() { }

        public override void PrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState curState, float deltaTime)
        {
            vcam.FollowTargetAttachment = FollowAttachment;
            vcam.LookAtTargetAttachment = LookAtAttachment;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != ApplyAfter)
                return;

            Quaternion q = state.RawOrientation;
            if (Mathf.Abs(Pan) > Epsilon || Mathf.Abs(Tilt) > Epsilon)
                state.OrientationCorrection = state.OrientationCorrection * Quaternion.Euler(Tilt, Pan, 0f);
            state.Lens.Dutch += Dutch;
            if (ZoomScale > 0.001f && !Mathf.Approximately(ZoomScale, 1f))
            {
                if (state.Lens.Orthographic)
                    state.Lens.OrthographicSize *= ZoomScale;
                else
                    state.Lens.FieldOfView = Mathf.Clamp(state.Lens.FieldOfView * ZoomScale, 0.01f, 179f);
            }
        }
    }
}
