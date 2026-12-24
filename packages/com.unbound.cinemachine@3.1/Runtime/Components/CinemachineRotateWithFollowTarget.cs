using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineRotateWithFollowTarget : CinemachineComponentBase
    {
        public float Damping = 0f;

        private Quaternion m_PreviousRotation = Quaternion.identity;
        private bool m_Initialized;

        public CinemachineRotateWithFollowTarget() { }

        public override bool IsValid => enabled && FollowTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Aim;

        public override float GetMaxDampTime() => Damping;

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Quaternion targetRot = FollowTargetRotation;
            if (!m_Initialized || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid)
            {
                m_PreviousRotation = targetRot;
                m_Initialized = true;
            }
            else
            {
                float t = Damper.Damp(1f, Damping, deltaTime);
                m_PreviousRotation = Quaternion.Slerp(m_PreviousRotation, targetRot, t);
            }
            curState.RawOrientation = m_PreviousRotation;
        }
    }
}
