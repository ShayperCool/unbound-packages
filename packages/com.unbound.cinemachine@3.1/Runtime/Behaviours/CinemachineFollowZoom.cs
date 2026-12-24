using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineFollowZoom : CinemachineExtension
    {
        [FormerlySerializedAs("m_Width")]
        public float Width = 2f;
        [FormerlySerializedAs("m_Damping")]
        public float Damping = 1f;
        public Vector2 FovRange = new Vector2(3f, 60f);

        private class VcamExtraState : VcamExtraStateBase
        {
            public float PreviousFrameZoom;
        }

        public CinemachineFollowZoom() { }

        public override float GetMaxDampTime() => Damping;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || !state.HasLookAt())
                return;

            var extra = GetExtraState<VcamExtraState>(vcam);
            if (!vcam.PreviousStateIsValid || deltaTime < 0f)
                extra.PreviousFrameZoom = state.Lens.FieldOfView;

            float dist = Vector3.Distance(state.GetFinalPosition(), state.ReferenceLookAt);
            if (dist > Epsilon)
            {
                float targetWidth = Mathf.Max(0.01f, Width);
                float targetHeight = targetWidth / Mathf.Max(0.01f, state.Lens.Aspect);
                float fov = 2f * Mathf.Atan(targetHeight / (2f * dist)) * Mathf.Rad2Deg;
                fov = Mathf.Clamp(fov, FovRange.x, FovRange.y);
                if (deltaTime >= 0f && Damping > Epsilon)
                    fov = extra.PreviousFrameZoom + Damper.Damp(fov - extra.PreviousFrameZoom, Damping, deltaTime);
                extra.PreviousFrameZoom = fov;
                state.Lens.FieldOfView = fov;
            }
        }
    }
}
