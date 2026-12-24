#if CINEMACHINE_PHYSICS
using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineConfiner3D : CinemachineExtension
    {
        public Collider BoundingVolume;
        public float SlowingDistance = 0f;

        private class VcamExtraState : VcamExtraStateBase
        {
            public Vector3 PreviousDisplacement;
        }

        public CinemachineConfiner3D() { }

        public bool IsValid => BoundingVolume != null && BoundingVolume.enabled && BoundingVolume.gameObject.activeInHierarchy;

        public override float GetMaxDampTime() => 0f;

        public bool CameraWasDisplaced(CinemachineVirtualCameraBase vcam)
        {
            return GetCameraDisplacementDistance(vcam) > 0f;
        }

        public float GetCameraDisplacementDistance(CinemachineVirtualCameraBase vcam)
        {
            return GetExtraState<VcamExtraState>(vcam).PreviousDisplacement.magnitude;
        }

        public override void OnTargetObjectWarped(CinemachineVirtualCameraBase vcam, Transform target, Vector3 positionDelta)
        {
            GetExtraState<VcamExtraState>(vcam).PreviousDisplacement = Vector3.zero;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body || !IsValid)
                return;

            var extra = GetExtraState<VcamExtraState>(vcam);
            Vector3 pos = state.GetCorrectedPosition();
            Vector3 confined = BoundingVolume.ClosestPoint(pos);
            Vector3 disp = confined - pos;
            extra.PreviousDisplacement = disp;
            state.PositionCorrection += disp;
        }
    }
}
#endif
