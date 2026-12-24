using UnityEngine;

namespace Unity.Cinemachine
{
    [DisallowMultipleComponent]
    public partial class CinemachineHardLookAt : CinemachineComponentBase
    {
        public Vector3 LookAtOffset = Vector3.zero;

        public CinemachineHardLookAt() { }

        public override bool IsValid => m_IsEnabled && LookAtTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Aim;

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            if (!IsValid)
                return;

            Vector3 targetPos = LookAtTargetPosition + LookAtTargetRotation * LookAtOffset;
            curState.ReferenceLookAt = targetPos;
            Vector3 dir = targetPos - curState.RawPosition;
            if (dir.sqrMagnitude > Epsilon * Epsilon)
            {
                Vector3 up = curState.ReferenceUp;
                if (Vector3.Cross(dir.normalized, up).sqrMagnitude < Epsilon * Epsilon)
                    curState.RawOrientation = Quaternion.FromToRotation(Vector3.forward, dir.normalized);
                else
                    curState.RawOrientation = Quaternion.LookRotation(dir, up);
            }
        }
    }
}
