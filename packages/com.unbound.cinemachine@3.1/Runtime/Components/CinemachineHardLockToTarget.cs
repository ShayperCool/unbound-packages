using UnityEngine;
using UnityEngine.Serialization;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineHardLockToTarget : CinemachineComponentBase
    {
        [FormerlySerializedAs("m_Damping")]
        public float Damping = 0f;

        private Vector3 m_PreviousTargetPosition;
        private bool m_Initialized;

        public CinemachineHardLockToTarget() { }

        public override bool IsValid => enabled && FollowTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        public override float GetMaxDampTime() => Damping;

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Vector3 targetPos = FollowTargetPosition;
            if (!m_Initialized || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid)
            {
                m_PreviousTargetPosition = targetPos;
                m_Initialized = true;
            }
            else
            {
                m_PreviousTargetPosition += VirtualCamera.DetachedFollowTargetDamp(targetPos - m_PreviousTargetPosition, Damping, deltaTime);
            }
            curState.RawPosition = m_PreviousTargetPosition;
        }
    }
}
