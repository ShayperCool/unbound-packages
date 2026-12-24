using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineThirdPersonFollow : CinemachineComponentBase,
        CinemachineFreeLookModifier.IModifiableDistance,
        CinemachineFreeLookModifier.IModifiablePositionDamping,
        CinemachineFreeLookModifier.IModifierValueSource
    {
        public Vector3 Damping = new Vector3(0.1f, 0.5f, 0.3f);
        public Vector3 ShoulderOffset = new Vector3(0.5f, -0.4f, 0f);
        public float VerticalArmLength = 0.4f;
        public float CameraSide = 1f;
        public float CameraDistance = 2f;
        public ObstacleSettings AvoidObstacles = new ObstacleSettings
        {
            Enabled = false,
            CollisionFilter = 1,
            IgnoreTag = string.Empty,
            CameraRadius = 0.2f,
            DampingIntoCollision = 0f,
            DampingFromCollision = 0.5f,
        };

        [Serializable]
        public partial struct ObstacleSettings
        {
            public bool Enabled;
            public LayerMask CollisionFilter;
            public string IgnoreTag;
            public float CameraRadius;
            public float DampingIntoCollision;
            public float DampingFromCollision;
        }

        private Vector3 m_PreviousFollowTargetPosition;
        private Vector3 m_DampingCorrection;
        private float m_CamPosCollisionCorrection;
        private Vector3 m_LastRoot;
        private Vector3 m_LastShoulder;
        private Vector3 m_LastHand;
        private bool m_Initialized;

#if CINEMACHINE_PHYSICS
        public Collider CurrentObstacle { get; set; }
#endif

        public CinemachineThirdPersonFollow() { }

        public override bool IsValid => enabled && FollowTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        float CinemachineFreeLookModifier.IModifiableDistance.Distance
        {
            get => CameraDistance;
            set => CameraDistance = value;
        }

        Vector3 CinemachineFreeLookModifier.IModifiablePositionDamping.PositionDamping
        {
            get => Damping;
            set => Damping = value;
        }

        float CinemachineFreeLookModifier.IModifierValueSource.NormalizedModifierValue => 0f;

        public override float GetMaxDampTime()
        {
            return Mathf.Max(Damping.x, Mathf.Max(Damping.y, Damping.z));
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == FollowTarget)
            {
                m_PreviousFollowTargetPosition += positionDelta;
                m_LastRoot += positionDelta;
                m_LastShoulder += positionDelta;
                m_LastHand += positionDelta;
            }
        }

        public void GetRigPositions(out Vector3 root, out Vector3 shoulder, out Vector3 hand)
        {
            root = m_LastRoot;
            shoulder = m_LastShoulder;
            hand = m_LastHand;
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Vector3 targetPos = FollowTargetPosition;
            Quaternion targetRot = FollowTargetRotation;
            Vector3 up = curState.ReferenceUp;

            bool snap = !m_Initialized || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid;
            if (snap)
            {
                m_PreviousFollowTargetPosition = targetPos;
                m_DampingCorrection = Vector3.zero;
                m_CamPosCollisionCorrection = 0f;
                m_Initialized = true;
            }
            else
            {
                Vector3 fwdFlat = (targetRot * Vector3.forward).ProjectOntoPlane(up);
                Quaternion heading = fwdFlat.AlmostZero() ? Quaternion.identity : Quaternion.LookRotation(fwdFlat, up);
                Vector3 localDelta = Quaternion.Inverse(heading) * (targetPos - m_PreviousFollowTargetPosition);
                m_DampingCorrection += localDelta;
                Vector3 damped = VirtualCamera.DetachedFollowTargetDamp(m_DampingCorrection, Damping, deltaTime);
                m_DampingCorrection -= damped;
                m_PreviousFollowTargetPosition = targetPos;
            }

            Vector3 fwd = (targetRot * Vector3.forward).ProjectOntoPlane(up);
            Quaternion yawRot = fwd.AlmostZero() ? Quaternion.identity : Quaternion.LookRotation(fwd, up);
            Vector3 root = targetPos - yawRot * m_DampingCorrection;

            float side = Mathf.Lerp(-1f, 1f, Mathf.Clamp01(CameraSide));
            Vector3 offset = new Vector3(ShoulderOffset.x * side, ShoulderOffset.y, ShoulderOffset.z);
            Vector3 shoulder = root + yawRot * offset;
            Vector3 hand = shoulder + targetRot * new Vector3(0f, VerticalArmLength, 0f);
            Vector3 camDir = -(targetRot * Vector3.forward);
            float effectiveDist = Mathf.Max(0f, CameraDistance);

#if CINEMACHINE_PHYSICS
            CurrentObstacle = null;
            if (AvoidObstacles.Enabled && effectiveDist > 0.001f && AvoidObstacles.CollisionFilter != 0)
            {
                float radius = Mathf.Max(0.01f, AvoidObstacles.CameraRadius);
                Ray ray = new Ray(hand, camDir);
                if (RuntimeUtility.SphereCastIgnoreTag(ray, radius, out RaycastHit hit, effectiveDist, AvoidObstacles.CollisionFilter, AvoidObstacles.IgnoreTag))
                {
                    CurrentObstacle = hit.collider;
                    float targetCorr = Mathf.Max(0f, effectiveDist - hit.distance);
                    if (snap)
                    {
                        m_CamPosCollisionCorrection = targetCorr;
                    }
                    else
                    {
                        float damp = targetCorr > m_CamPosCollisionCorrection ? AvoidObstacles.DampingIntoCollision : AvoidObstacles.DampingFromCollision;
                        m_CamPosCollisionCorrection += Damper.Damp(targetCorr - m_CamPosCollisionCorrection, damp, deltaTime);
                    }
                }
                else
                {
                    if (snap)
                        m_CamPosCollisionCorrection = 0f;
                    else
                        m_CamPosCollisionCorrection += Damper.Damp(-m_CamPosCollisionCorrection, AvoidObstacles.DampingFromCollision, deltaTime);
                }
                effectiveDist = Mathf.Max(0f, effectiveDist - m_CamPosCollisionCorrection);
            }
#endif

            m_LastRoot = root;
            m_LastShoulder = shoulder;
            m_LastHand = hand;

            curState.RawPosition = hand + camDir * effectiveDist;
            curState.RawOrientation = targetRot;
        }
    }
}
