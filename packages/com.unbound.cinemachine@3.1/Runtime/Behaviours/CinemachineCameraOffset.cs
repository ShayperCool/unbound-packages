using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [ExecuteAlways]
    public partial class CinemachineCameraOffset : CinemachineExtension
    {
        [FormerlySerializedAs("m_Offset")]
        public Vector3 Offset = Vector3.zero;

        [FormerlySerializedAs("m_ApplyAfter")]
        public CinemachineCore.Stage ApplyAfter = CinemachineCore.Stage.Aim;

        [FormerlySerializedAs("m_PreserveComposition")]
        public bool PreserveComposition = false;

        public CinemachineCameraOffset() { }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != ApplyAfter)
                return;

            bool preserve = PreserveComposition && state.HasLookAt() && stage > CinemachineCore.Stage.Body;
            Vector2 screenOffset = Vector2.zero;
            if (preserve)
            {
                screenOffset = state.RawOrientation.GetCameraRotationToTarget(
                    state.ReferenceLookAt - state.GetCorrectedPosition(), state.ReferenceUp);
            }

            Vector3 worldOffset = state.RawOrientation * Offset;
            state.PositionCorrection += worldOffset;

            if (!preserve)
            {
                state.ReferenceLookAt += worldOffset;
            }
            else
            {
                Vector3 dir = state.ReferenceLookAt - state.GetCorrectedPosition();
                if (dir.sqrMagnitude > Epsilon * Epsilon)
                {
                    Quaternion q = Quaternion.LookRotation(dir, state.ReferenceUp);
                    q = q.ApplyCameraRotation(-screenOffset, state.ReferenceUp);
                    state.RawOrientation = q;
                }
            }
        }
    }
}
