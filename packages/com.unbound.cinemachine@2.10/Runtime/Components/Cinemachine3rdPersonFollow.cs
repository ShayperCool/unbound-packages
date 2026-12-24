// MIT License - Copyright (c) 2026 Unbound Contributors
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class Cinemachine3rdPersonFollow : CinemachineComponentBase
    {
        [Tooltip("How responsively the camera tracks the target. Each axis (camera-local) can have its own setting. Value is the approximate time it takes the camera to catch up to the target's new position. Smaller values give a more rigid effect, larger values give a squishier one")]
        public Vector3 Damping = new Vector3(0.1f, 0.5f, 0.3f);

        [Header("Rig")]
        [Tooltip("Position of the shoulder pivot relative to the Follow target origin. This offset is in target-local space")]
        public Vector3 ShoulderOffset = new Vector3(0.5f, -0.4f, 0f);

        [Tooltip("Vertical offset of the hand in relation to the shoulder. Arm length will affect the follow target's screen position when the camera rotates vertically")]
        public float VerticalArmLength = 0.4f;

        [Tooltip("Specifies which shoulder (left, right, or in-between) the camera is on")]
        [Range(0f, 1f)]
        public float CameraSide = 1f;

        [Tooltip("Specifies the distance behind the hand that the camera is placed")]
        public float CameraDistance = 2f;

        [Header("Obstacles")]
        [Tooltip("Camera will avoid obstacles on these layers")]
        public LayerMask CameraCollisionFilter;

        [TagField]
        [Tooltip("Obstacles with this tag will be ignored. It is a good idea to set this field to the target's tag")]
        public string IgnoreTag = string.Empty;

        [Tooltip("Specifies how close the camera can get to obstacles")]
        [Range(0.001f, 1f)]
        public float CameraRadius = 0.2f;

        [Range(0f, 10f)]
        [Tooltip("How gradually the camera moves to correct for an occlusion. Higher numbers will move the camera more gradually.")]
        public float DampingIntoCollision = 0f;

        [Range(0f, 10f)]
        [Tooltip("How gradually the camera returns to its normal position after having been corrected by the built-in collision resolution system. Higher numbers will move the camera more gradually back to normal.")]
        public float DampingFromCollision = 2f;

        private Vector3 m_PreviousFollowTargetPosition;
        private Vector3 m_DampingCorrection;
        private float m_CamPosCollisionCorrection;

        private void OnValidate()
        {
            CameraSide = Mathf.Clamp01(CameraSide);
            Damping.x = Mathf.Max(0f, Damping.x);
            Damping.y = Mathf.Max(0f, Damping.y);
            Damping.z = Mathf.Max(0f, Damping.z);
            CameraRadius = Mathf.Max(0.001f, CameraRadius);
            DampingIntoCollision = Mathf.Max(0f, DampingIntoCollision);
            DampingFromCollision = Mathf.Max(0f, DampingFromCollision);
        }

        private void Reset()
        {
            ShoulderOffset = new Vector3(0.5f, -0.4f, 0f);
            VerticalArmLength = 0.4f;
            CameraSide = 1f;
            CameraDistance = 2f;
            Damping = new Vector3(0.1f, 0.5f, 0.3f);
            CameraCollisionFilter = 0;
            CameraRadius = 0.2f;
            DampingIntoCollision = 0f;
            DampingFromCollision = 2f;
        }

        internal override void OnDestroy()
        {
#if CINEMACHINE_PHYSICS
            RuntimeUtility.DestroyScratchCollider();
#endif
            base.OnDestroy();
        }

        public override bool IsValid => enabled && FollowTarget != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        public override float GetMaxDampTime()
        {
            return Mathf.Max(DampingIntoCollision, Mathf.Max(DampingFromCollision, Mathf.Max(Damping.x, Mathf.Max(Damping.y, Damping.z))));
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (IsValid)
            {
                if (!VirtualCamera.PreviousStateIsValid)
                    deltaTime = -1f;
                PositionCamera(ref curState, deltaTime);
            }
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == FollowTarget)
                m_PreviousFollowTargetPosition += positionDelta;
        }

        private void PositionCamera(ref CameraState curState, float deltaTime)
        {
            Vector3 up = curState.ReferenceUp;
            Vector3 targetPos = FollowTargetPosition;
            Quaternion targetRot = FollowTargetRotation;
            Vector3 targetForward = targetRot * Vector3.forward;
            Quaternion heading = GetHeading(targetRot, up);

            if (deltaTime < 0f)
            {
                m_DampingCorrection = Vector3.zero;
                m_CamPosCollisionCorrection = 0f;
            }
            else
            {
                m_DampingCorrection += Quaternion.Inverse(heading) * (m_PreviousFollowTargetPosition - targetPos);
                m_DampingCorrection -= VirtualCamera.DetachedFollowTargetDamp(m_DampingCorrection, Damping, deltaTime);
            }

            m_PreviousFollowTargetPosition = targetPos;
            Vector3 root = targetPos;
            GetRawRigPositions(root, targetRot, heading, out Vector3 shoulder, out Vector3 hand);

            Vector3 camPos = hand - (targetForward * (CameraDistance - m_DampingCorrection.z));
            float dummy = 0f;
            Vector3 collisionRoot = ResolveCollisions(root, hand, -1f, CameraRadius * 1.05f, ref dummy);
            camPos = ResolveCollisions(collisionRoot, camPos, deltaTime, CameraRadius, ref m_CamPosCollisionCorrection);

            curState.RawPosition = camPos;
            curState.RawOrientation = targetRot;
        }

        public void GetRigPositions(out Vector3 root, out Vector3 shoulder, out Vector3 hand)
        {
            Vector3 up = VirtualCamera.State.ReferenceUp;
            Quaternion targetRot = FollowTargetRotation;
            Quaternion heading = GetHeading(targetRot, up);
            root = m_PreviousFollowTargetPosition;
            GetRawRigPositions(root, targetRot, heading, out shoulder, out hand);
        }

        internal static Quaternion GetHeading(Quaternion targetRot, Vector3 up)
        {
            Vector3 targetForward = targetRot * Vector3.forward;
            Vector3 planeForward = Vector3.Cross(up, Vector3.Cross(targetForward.normalized, up));
            if (planeForward.AlmostZero())
                planeForward = Vector3.Cross(targetRot * Vector3.right, up);
            return Quaternion.LookRotation(planeForward, up);
        }

        private void GetRawRigPositions(Vector3 root, Quaternion targetRot, Quaternion heading, out Vector3 shoulder, out Vector3 hand)
        {
            Vector3 shoulderOffset = ShoulderOffset;
            shoulderOffset.x = Mathf.Lerp(-shoulderOffset.x, shoulderOffset.x, CameraSide);
            shoulderOffset.x += m_DampingCorrection.x;
            shoulderOffset.y += m_DampingCorrection.y;
            shoulder = root + heading * shoulderOffset;
            hand = shoulder + targetRot * new Vector3(0f, VerticalArmLength, 0f);
        }

        private Vector3 ResolveCollisions(Vector3 root, Vector3 tip, float deltaTime, float cameraRadius, ref float collisionCorrection)
        {
#if CINEMACHINE_PHYSICS
            if (CameraCollisionFilter.value == 0)
                return tip;

            Vector3 dir = tip - root;
            float len = dir.magnitude;
            if (len < Epsilon)
                return tip;
            dir /= len;

            Vector3 result = tip;
            float desiredCorrection = 0f;
            if (RuntimeUtility.SphereCastIgnoreTag(root, cameraRadius, dir, out RaycastHit hitInfo, len, CameraCollisionFilter, IgnoreTag))
            {
                Vector3 hitPoint = root + dir * hitInfo.distance;
                desiredCorrection = (tip - hitPoint).magnitude;
            }

            collisionCorrection += deltaTime < 0f
                ? desiredCorrection - collisionCorrection
                : Damper.Damp(desiredCorrection - collisionCorrection,
                    desiredCorrection > collisionCorrection ? DampingIntoCollision : DampingFromCollision,
                    deltaTime);

            if (collisionCorrection > Epsilon)
                result -= dir * collisionCorrection;
            return result;
#else
            return tip;
#endif
        }
    }
}
