// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineSameAsFollowTarget : CinemachineComponentBase
    {
        [Tooltip("How much time it takes for the aim to catch up to the target's rotation")]
        [FormerlySerializedAs("m_AngularDamping")]
        public float m_Damping = 0f;

        private Quaternion m_PreviousReferenceOrientation = Quaternion.identity;

        public override bool IsValid => enabled && FollowTarget != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Aim;

        public override float GetMaxDampTime() => m_Damping;

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Quaternion dampedOrientation = FollowTargetRotation;
            if (deltaTime >= 0f && VirtualCamera.PreviousStateIsValid)
            {
                float t = VirtualCamera.DetachedFollowTargetDamp(1f, m_Damping, deltaTime);
                dampedOrientation = Quaternion.Slerp(m_PreviousReferenceOrientation, dampedOrientation, t);
            }
            m_PreviousReferenceOrientation = dampedOrientation;
            curState.RawOrientation = dampedOrientation;
            curState.ReferenceUp = dampedOrientation * Vector3.up;
        }
    }
}
