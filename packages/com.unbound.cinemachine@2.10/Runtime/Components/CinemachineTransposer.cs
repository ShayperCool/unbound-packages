// MIT License - Copyright (c) 2026 Unbound Contributors
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineTransposer : CinemachineComponentBase
    {
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public enum BindingMode
        {
            LockToTargetOnAssign = 0,
            LockToTargetWithWorldUp = 1,
            LockToTargetNoRoll = 2,
            LockToTarget = 3,
            WorldSpace = 4,
            SimpleFollowWithWorldUp = 5
        }

        public enum AngularDampingMode
        {
            Euler = 0,
            Quaternion = 1
        }

        [Tooltip("The coordinate space to use when interpreting the offset from the target. This is also used to set the camera's Up vector, which will be maintained when aiming the camera.")]
        public BindingMode m_BindingMode = BindingMode.LockToTargetWithWorldUp;

        [Tooltip("The distance vector that the transposer will attempt to maintain from the Follow target")]
        public Vector3 m_FollowOffset = Vector3.back * 10f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain the offset in the X-axis. Small numbers are more responsive, rapidly translating the camera to keep the target's x-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_XDamping = 1f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain the offset in the Y-axis. Small numbers are more responsive, rapidly translating the camera to keep the target's y-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_YDamping = 1f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to maintain the offset in the Z-axis. Small numbers are more responsive, rapidly translating the camera to keep the target's z-axis offset. Larger numbers give a more heavy slowly responding camera. Using different settings per axis can yield a wide range of camera behaviors.")]
        public float m_ZDamping = 1f;

        public AngularDampingMode m_AngularDampingMode = AngularDampingMode.Euler;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to track the target rotation's X angle. Small numbers are more responsive. Larger numbers give a more heavy slowly responding camera.")]
        public float m_PitchDamping = 0f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to track the target rotation's Y angle. Small numbers are more responsive. Larger numbers give a more heavy slowly responding camera.")]
        public float m_YawDamping = 0f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to track the target rotation's Z angle. Small numbers are more responsive. Larger numbers give a more heavy slowly responding camera.")]
        public float m_RollDamping = 0f;

        [Range(0f, 20f)]
        [Tooltip("How aggressively the camera tries to track the target's orientation. Small numbers are more responsive. Larger numbers give a more heavy slowly responding camera.")]
        public float m_AngularDamping = 0f;

        private Vector3 m_PreviousTargetPosition = Vector3.zero;
        private Quaternion m_PreviousReferenceOrientation = Quaternion.identity;
        private Quaternion m_targetOrientationOnAssign = Quaternion.identity;
        private Transform m_previousTarget;

        public bool HideOffsetInInspector { get; set; }

        public Vector3 EffectiveOffset
        {
            get
            {
                Vector3 offset = m_FollowOffset;
                if (m_BindingMode == BindingMode.SimpleFollowWithWorldUp)
                {
                    offset.x = 0f;
                    offset.z = -Mathf.Abs(offset.z);
                }
                return offset;
            }
        }

        public override bool IsValid => enabled && FollowTarget != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        protected virtual void OnValidate()
        {
            m_FollowOffset = EffectiveOffset;
        }

        public override float GetMaxDampTime()
        {
            Vector3 d = Damping;
            Vector3 a = AngularDamping;
            float aMax = m_AngularDampingMode == AngularDampingMode.Euler
                ? Mathf.Max(a.x, Mathf.Max(a.y, a.z))
                : m_AngularDamping;
            return Mathf.Max(d.x, Mathf.Max(d.y, Mathf.Max(d.z, aMax)));
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            InitPrevFrameStateInfo(ref curState, deltaTime);
            if (IsValid)
            {
                Vector3 offset = EffectiveOffset;
                TrackTarget(deltaTime, curState.ReferenceUp, offset, out Vector3 pos, out Quaternion orient);
                offset = orient * offset;
                curState.ReferenceUp = orient * Vector3.up;

                Vector3 targetPos = FollowTargetPosition;
                pos += GetOffsetForMinimumTargetDistance(pos, offset, curState.RawOrientation * Vector3.forward, curState.ReferenceUp, targetPos);
                curState.RawPosition = pos + offset;
            }
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == FollowTarget)
                m_PreviousTargetPosition += positionDelta;
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            base.ForceCameraPosition(pos, rot);
            Quaternion refOrient = GetReferenceOrientation(VcamState.ReferenceUp);
            m_PreviousReferenceOrientation = refOrient;
            m_PreviousTargetPosition = pos - refOrient * EffectiveOffset;
        }

        public override bool OnTransitionFromCamera(
            ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime,
            ref CinemachineVirtualCameraBase.TransitionParams transitionParams)
        {
            if (fromCam != null && transitionParams.m_InheritPosition && IsValid)
            {
                Quaternion refOrient = GetReferenceOrientation(worldUp);
                m_PreviousReferenceOrientation = refOrient;
                m_PreviousTargetPosition = fromCam.State.RawPosition - refOrient * EffectiveOffset;
                VirtualCamera.PreviousStateIsValid = true;
                return true;
            }
            return false;
        }

        protected void InitPrevFrameStateInfo(ref CameraState curState, float deltaTime)
        {
            bool prevStateValid = deltaTime >= 0f && VirtualCamera.PreviousStateIsValid;
            if (m_previousTarget != FollowTarget || !prevStateValid)
            {
                m_previousTarget = FollowTarget;
                m_targetOrientationOnAssign = (m_previousTarget == null) ? Quaternion.identity : FollowTargetRotation;
            }
            if (!prevStateValid)
            {
                m_PreviousTargetPosition = FollowTargetPosition;
                m_PreviousReferenceOrientation = GetReferenceOrientation(curState.ReferenceUp);
            }
        }

        protected void TrackTarget(
            float deltaTime, Vector3 up, Vector3 desiredCameraOffset,
            out Vector3 outTargetPosition, out Quaternion outTargetOrient)
        {
            Quaternion targetOrientation = GetReferenceOrientation(up);
            Quaternion dampedOrientation = targetOrientation;
            bool prevStateValid = deltaTime >= 0f && VirtualCamera.PreviousStateIsValid;
            if (prevStateValid)
            {
                if (m_AngularDampingMode == AngularDampingMode.Quaternion && m_BindingMode == BindingMode.LockToTarget)
                {
                    float t = VirtualCamera.DetachedFollowTargetDamp(1f, m_AngularDamping, deltaTime);
                    dampedOrientation = Quaternion.Slerp(m_PreviousReferenceOrientation, targetOrientation, t);
                }
                else
                {
                    Vector3 relative = (Quaternion.Inverse(m_PreviousReferenceOrientation) * targetOrientation).eulerAngles;
                    for (int i = 0; i < 3; ++i)
                        if (relative[i] > 180f)
                            relative[i] -= 360f;
                    relative = VirtualCamera.DetachedFollowTargetDamp(relative, AngularDamping, deltaTime);
                    dampedOrientation = m_PreviousReferenceOrientation * Quaternion.Euler(relative);
                }
            }
            m_PreviousReferenceOrientation = dampedOrientation;

            Vector3 targetPosition = FollowTargetPosition;
            Vector3 currentPosition = m_PreviousTargetPosition;
            Vector3 worldOffset = targetPosition - currentPosition;

            if (prevStateValid)
            {
                Quaternion dampingSpace = desiredCameraOffset.AlmostZero()
                    ? VcamState.RawOrientation
                    : Quaternion.LookRotation(dampedOrientation * desiredCameraOffset, up);
                Vector3 localOffset = Quaternion.Inverse(dampingSpace) * worldOffset;
                localOffset = VirtualCamera.DetachedFollowTargetDamp(localOffset, Damping, deltaTime);
                worldOffset = dampingSpace * localOffset;
            }
            currentPosition += worldOffset;
            m_PreviousTargetPosition = currentPosition;

            outTargetPosition = currentPosition;
            outTargetOrient = dampedOrientation;
        }

        protected Vector3 GetOffsetForMinimumTargetDistance(
            Vector3 dampedTargetPos, Vector3 cameraOffset, Vector3 cameraFwd, Vector3 up, Vector3 actualTargetPos)
        {
            Vector3 posOffset = Vector3.zero;
            if (VirtualCamera.FollowTargetAttachment > 1f - Epsilon)
            {
                cameraOffset = cameraOffset.ProjectOntoPlane(up);
                float minDistance = cameraOffset.magnitude * 0.2f;
                if (minDistance > 0f)
                {
                    Vector3 h = (actualTargetPos - dampedTargetPos).ProjectOntoPlane(up);
                    float dot = Vector3.Dot(h, cameraOffset.normalized);
                    if (dot > cameraOffset.magnitude - minDistance)
                    {
                        float excess = dot - (cameraOffset.magnitude - minDistance);
                        posOffset = cameraOffset.normalized * excess;
                    }
                }
            }
            return posOffset;
        }

        protected Vector3 Damping
        {
            get
            {
                switch (m_BindingMode)
                {
                    case BindingMode.SimpleFollowWithWorldUp:
                        return new Vector3(0f, m_YDamping, m_ZDamping);
                    default:
                        return new Vector3(m_XDamping, m_YDamping, m_ZDamping);
                }
            }
        }

        protected Vector3 AngularDamping
        {
            get
            {
                switch (m_BindingMode)
                {
                    case BindingMode.LockToTargetNoRoll:
                        return new Vector3(m_PitchDamping, m_YawDamping, 0f);
                    case BindingMode.LockToTargetWithWorldUp:
                        return new Vector3(0f, m_YawDamping, 0f);
                    case BindingMode.LockToTargetOnAssign:
                    case BindingMode.WorldSpace:
                    case BindingMode.SimpleFollowWithWorldUp:
                        return Vector3.zero;
                    default:
                        return new Vector3(m_PitchDamping, m_YawDamping, m_RollDamping);
                }
            }
        }

        public virtual Vector3 GetTargetCameraPosition(Vector3 worldUp)
        {
            if (!IsValid)
                return Vector3.zero;
            return FollowTargetPosition + GetReferenceOrientation(worldUp) * EffectiveOffset;
        }

        public Quaternion GetReferenceOrientation(Vector3 worldUp)
        {
            if (m_BindingMode == BindingMode.WorldSpace)
                return Quaternion.identity;

            if (FollowTarget != null)
            {
                Quaternion targetOrientation = FollowTargetRotation;
                switch (m_BindingMode)
                {
                    case BindingMode.LockToTargetOnAssign:
                        return m_targetOrientationOnAssign;
                    case BindingMode.LockToTargetWithWorldUp:
                    {
                        Vector3 fwd = (targetOrientation * Vector3.forward).ProjectOntoPlane(worldUp);
                        if (fwd.AlmostZero())
                            return Quaternion.identity;
                        return Quaternion.LookRotation(fwd, worldUp);
                    }
                    case BindingMode.LockToTargetNoRoll:
                        return Quaternion.LookRotation(targetOrientation * Vector3.forward, worldUp);
                    case BindingMode.LockToTarget:
                        return targetOrientation;
                    case BindingMode.SimpleFollowWithWorldUp:
                    {
                        Vector3 dir = (FollowTargetPosition - VcamState.RawPosition).ProjectOntoPlane(worldUp);
                        if (dir.AlmostZero())
                            return m_PreviousReferenceOrientation;
                        return Quaternion.LookRotation(dir, worldUp);
                    }
                }
            }
            return Quaternion.identity;
        }
    }
}
