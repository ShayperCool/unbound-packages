// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEngine;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineHardLockToTarget : CinemachineComponentBase
    {
        [Tooltip("How much time it takes for the position to catch up to the target's position")]
        public float m_Damping = 0f;

        private Vector3 m_PreviousTargetPosition;

        public override bool IsValid => enabled && FollowTarget != null;

        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        public override float GetMaxDampTime() => m_Damping;

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Vector3 dampedPos = FollowTargetPosition;
            if (deltaTime >= 0f && VirtualCamera.PreviousStateIsValid)
                dampedPos = m_PreviousTargetPosition + VirtualCamera.DetachedFollowTargetDamp(dampedPos - m_PreviousTargetPosition, m_Damping, deltaTime);

            m_PreviousTargetPosition = dampedPos;
            curState.RawPosition = dampedPos;
        }
    }
}
