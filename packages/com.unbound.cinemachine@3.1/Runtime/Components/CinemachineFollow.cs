using UnityEngine;
using Unity.Cinemachine.TargetTracking;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineFollow : CinemachineComponentBase
    {
        public TrackerSettings TrackerSettings = TrackerSettings.Default;
        public Vector3 FollowOffset = new Vector3(0f, 0f, -10f);

        private Vector3 m_PreviousTargetPosition;
        private Quaternion m_PreviousTargetOrientation = Quaternion.identity;
        private Quaternion m_AssignedTargetOrientation = Quaternion.identity;
        private Vector3 m_PreviousCameraPosition;
        private bool m_Initialized;
        private bool m_PreserveForcedPose;

        public CinemachineFollow() { }

        public override bool IsValid => m_IsEnabled && FollowTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        public override float GetMaxDampTime() => TrackerSettings.GetMaxDampTime();

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == FollowTarget)
            {
                m_PreviousTargetPosition += positionDelta;
                m_PreviousCameraPosition += positionDelta;
            }
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            base.ForceCameraPosition(pos, rot);
            m_PreviousCameraPosition = pos;
            m_Initialized = true;
            m_PreserveForcedPose = true;
        }

        public override bool OnTransitionFromCamera(ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime)
        {
            bool inherit = (VirtualCamera is CinemachineCamera cmCam)
                ? (cmCam.BlendHint & CinemachineCore.BlendHints.InheritPosition) != 0
                : (VirtualCamera.State.BlendHint & CameraState.BlendHints.InheritPosition) != 0;
            if (fromCam != null && inherit)
            {
                m_PreviousCameraPosition = fromCam.State.RawPosition;
                m_Initialized = true;
                m_PreserveForcedPose = true;
                return true;
            }
            return false;
        }

        private Quaternion GetReferenceOrientation(Vector3 worldUp, bool isInit)
        {
            Quaternion targetRot = FollowTargetRotation;
            switch (TrackerSettings.BindingMode)
            {
                case BindingMode.WorldSpace:
                    return Quaternion.identity;

                case BindingMode.LockToTarget:
                    return targetRot;

                case BindingMode.LockToTargetNoRoll:
                {
                    Vector3 fwd = targetRot * Vector3.forward;
                    if (fwd.AlmostZero()) return Quaternion.identity;
                    return Quaternion.LookRotation(fwd, worldUp);
                }

                case BindingMode.LockToTargetWithWorldUp:
                {
                    Vector3 fwd = (targetRot * Vector3.forward).ProjectOntoPlane(worldUp);
                    if (fwd.AlmostZero()) return Quaternion.identity;
                    return Quaternion.LookRotation(fwd, worldUp);
                }

                case BindingMode.LockToTargetOnAssign:
                    if (isInit || VirtualCamera.FollowTargetChanged)
                        m_AssignedTargetOrientation = targetRot;
                    return m_AssignedTargetOrientation;

                case BindingMode.LazyFollow:
                {
                    Vector3 curOffset = (m_PreviousCameraPosition - m_PreviousTargetPosition).ProjectOntoPlane(worldUp);
                    if (isInit || curOffset.AlmostZero())
                    {
                        Vector3 fwd = (targetRot * Vector3.forward).ProjectOntoPlane(worldUp);
                        return fwd.AlmostZero() ? Quaternion.identity : Quaternion.LookRotation(fwd, worldUp);
                    }
                    return Quaternion.LookRotation(-curOffset.normalized, worldUp);
                }

                default:
                    return Quaternion.identity;
            }
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Vector3 targetPos = FollowTargetPosition;
            if (m_PreserveForcedPose)
            {
                m_PreserveForcedPose = false;
                m_PreviousTargetPosition = targetPos;
                m_PreviousTargetOrientation = GetReferenceOrientation(curState.ReferenceUp, true);
                curState.RawPosition = m_PreviousCameraPosition;
                return;
            }
            bool isInit = !m_Initialized || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid;
            Quaternion desiredOrient = GetReferenceOrientation(curState.ReferenceUp, isInit);

            if (isInit)
            {
                m_PreviousTargetPosition = targetPos;
                m_PreviousTargetOrientation = desiredOrient;
                m_PreviousCameraPosition = targetPos + desiredOrient * FollowOffset;
                m_Initialized = true;
                curState.RawPosition = m_PreviousCameraPosition;
                return;
            }

            // Angular damping on reference orientation
            Quaternion currentOrient = m_PreviousTargetOrientation;
            if (TrackerSettings.BindingMode != BindingMode.WorldSpace && TrackerSettings.BindingMode != BindingMode.LockToTargetOnAssign)
            {
                if (TrackerSettings.AngularDampingMode == AngularDampingMode.Quaternion)
                {
                    float t = Damper.Damp(1f, TrackerSettings.QuaternionDamping, deltaTime);
                    currentOrient = Quaternion.Slerp(currentOrient, desiredOrient, t);
                }
                else
                {
                    Quaternion deltaQ = Quaternion.Inverse(currentOrient) * desiredOrient;
                    Vector3 euler = deltaQ.eulerAngles;
                    euler.x = UnityVectorExtensions.NormalizeAngle(euler.x);
                    euler.y = UnityVectorExtensions.NormalizeAngle(euler.y);
                    euler.z = UnityVectorExtensions.NormalizeAngle(euler.z);
                    Vector3 dampedEuler = VirtualCamera.DetachedFollowTargetDamp(euler, TrackerSettings.RotationDamping, deltaTime);
                    currentOrient = currentOrient * Quaternion.Euler(dampedEuler);
                }
            }
            else
            {
                currentOrient = desiredOrient;
            }

            Vector3 newPos;
            if (TrackerSettings.BindingMode == BindingMode.WorldSpace)
            {
                Vector3 desiredPos = targetPos + FollowOffset;
                Vector3 worldDelta = desiredPos - m_PreviousCameraPosition;
                newPos = m_PreviousCameraPosition + VirtualCamera.DetachedFollowTargetDamp(worldDelta, TrackerSettings.PositionDamping, deltaTime);
            }
            else
            {
                Vector3 desiredPos = targetPos + currentOrient * FollowOffset;
                Vector3 worldDelta = desiredPos - m_PreviousCameraPosition;
                Vector3 localDelta = Quaternion.Inverse(currentOrient) * worldDelta;
                Vector3 dampedLocal = VirtualCamera.DetachedFollowTargetDamp(localDelta, TrackerSettings.PositionDamping, deltaTime);
                newPos = m_PreviousCameraPosition + currentOrient * dampedLocal;
            }

            m_PreviousTargetPosition = targetPos;
            m_PreviousTargetOrientation = currentOrient;
            m_PreviousCameraPosition = newPos;
            curState.RawPosition = newPos;
        }
    }
}
