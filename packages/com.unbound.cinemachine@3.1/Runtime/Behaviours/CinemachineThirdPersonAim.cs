using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public partial class CinemachineThirdPersonAim : CinemachineExtension
    {
        public LayerMask AimCollisionFilter = 1;
        public string IgnoreTag = string.Empty;
        [Delayed]
        public float AimDistance = 200f;
        public bool NoiseCancellation = true;

        private Vector3 m_AimTarget;

        public CinemachineThirdPersonAim() { }

        public Vector3 AimTarget => m_AimTarget;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize)
                return;

            Vector3 camPos = state.GetFinalPosition();
            Vector3 camFwd = state.GetFinalOrientation() * Vector3.forward;
            float dist = Mathf.Max(0.1f, AimDistance);
            m_AimTarget = camPos + camFwd * dist;

#if CINEMACHINE_PHYSICS
            if (AimCollisionFilter != 0)
            {
                Ray ray = new Ray(camPos, camFwd);
                if (RuntimeUtility.RaycastIgnoreTag(ray, out RaycastHit hit, dist, AimCollisionFilter, IgnoreTag))
                    m_AimTarget = hit.point;
            }
#endif
            state.ReferenceLookAt = m_AimTarget;
        }
    }
}
