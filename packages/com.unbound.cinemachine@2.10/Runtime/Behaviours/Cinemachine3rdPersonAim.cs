// MIT License - Copyright (c) 2026 Unbound Contributors
#if CINEMACHINE_PHYSICS
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [AddComponentMenu("")]
    [ExecuteAlways]
    [SaveDuringPlay]
    [DisallowMultipleComponent]
    public class Cinemachine3rdPersonAim : CinemachineExtension
    {
        [Header("Aim Target Detection")]
        [Tooltip("Objects on these layers will be detected")]
        public LayerMask AimCollisionFilter;

        [TagField]
        [Tooltip("Objects with this tag will be ignored. It is a good idea to set this field to the target's tag")]
        public string IgnoreTag = string.Empty;

        [Tooltip("How far to project the object detection ray")]
        public float AimDistance;

        [Tooltip("This 2D object will be positioned in the game view over the raycast hit point, if any, or will remain in the center of the screen if no hit point is detected. May be null, in which case no on-screen indicator will appear")]
        public RectTransform AimTargetReticle;

        public Vector3 AimTarget { get; private set; }

        private void OnValidate()
        {
            AimDistance = Mathf.Max(1f, AimDistance);
        }

        private void Reset()
        {
            AimCollisionFilter = 1;
            IgnoreTag = string.Empty;
            AimDistance = 200f;
            AimTargetReticle = null;
        }

        public override bool OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(DrawReticle);
            CinemachineCore.CameraUpdatedEvent.AddListener(DrawReticle);
            return false;
        }

        protected override void OnDestroy()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(DrawReticle);
            base.OnDestroy();
        }

        private void DrawReticle(CinemachineBrain brain)
        {
            if (!CinemachineCore.Instance.IsLive(VirtualCamera) || !VirtualCamera.isActiveAndEnabled)
            {
                CinemachineCore.CameraUpdatedEvent.RemoveListener(DrawReticle);
                return;
            }
            if (AimTargetReticle != null && brain != null && brain.OutputCamera != null)
            {
                AimTargetReticle.position = brain.OutputCamera.WorldToScreenPoint(AimTarget);
            }
        }

        private Vector3 ComputeLookAtPoint(Vector3 camPos, Transform player)
        {
            float aimDistance = AimDistance;
            Quaternion playerRot = player.rotation;
            Vector3 fwd = playerRot * Vector3.forward;
            Vector3 playerPos = Quaternion.Inverse(playerRot) * (player.position - camPos);
            if (playerPos.z > 0f)
            {
                camPos += fwd * playerPos.z;
                aimDistance -= playerPos.z;
            }
            aimDistance = Mathf.Max(1f, aimDistance);
            bool hasHit = RuntimeUtility.RaycastIgnoreTag(
                new Ray(camPos, fwd), out RaycastHit hitInfo, aimDistance, AimCollisionFilter, IgnoreTag);
            return hasHit ? hitInfo.point : camPos + fwd * aimDistance;
        }

        private Vector3 ComputeAimTarget(Vector3 cameraLookAt, Transform player)
        {
            Vector3 playerPos = player.position;
            Vector3 dir = cameraLookAt - playerPos;
            if (RuntimeUtility.RaycastIgnoreTag(
                new Ray(playerPos, dir), out RaycastHit hitInfo, dir.magnitude, AimCollisionFilter, IgnoreTag))
            {
                return hitInfo.point;
            }
            return cameraLookAt;
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage == CinemachineCore.Stage.Body)
            {
                Transform player = vcam.Follow;
                if (player != null)
                {
                    state.ReferenceLookAt = ComputeLookAtPoint(state.CorrectedPosition, player);
                    AimTarget = ComputeAimTarget(state.ReferenceLookAt, player);
                }
            }
            if (stage == CinemachineCore.Stage.Finalize)
            {
                Vector3 dir = state.ReferenceLookAt - state.FinalPosition;
                if (dir.sqrMagnitude > Epsilon)
                {
                    state.RawOrientation = Quaternion.LookRotation(dir, state.ReferenceUp);
                    state.OrientationCorrection = Quaternion.identity;
                }
            }
        }
    }
}
#endif
