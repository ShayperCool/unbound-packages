// Copyright (c) Unbound Contributors. Licensed under the MIT License.

namespace UnityEngine.XR.LegacyInputHelpers
{
    /// <summary>
    /// Arm model variant that distributes controller orientation across shoulder, elbow, and wrist
    /// joints with configurable ratios that shift as the arm swings behind the body.
    /// </summary>
    public class SwingArmModel : ArmModel
    {
        [SerializeField]
        [Range(0.0f, 1.0f)]
        private float m_ShoulderRotationRatio = 0.5f;

        [SerializeField]
        [Range(0.0f, 1.0f)]
        private float m_ElbowRotationRatio = 0.3f;

        [SerializeField]
        [Range(0.0f, 1.0f)]
        private float m_WristRotationRatio = 0.2f;

        [SerializeField]
        private Vector2 m_JointShiftAngle = new Vector2(160.0f, 180.0f);

        [SerializeField]
        [Range(1.0f, 20.0f)]
        private float m_JointShiftExponent = 6.0f;

        [SerializeField]
        [Range(0.0f, 1.0f)]
        private float m_ShiftedShoulderRotationRatio = 0.1f;

        [SerializeField]
        [Range(0.0f, 1.0f)]
        private float m_ShiftedElbowRotationRatio = 0.4f;

        [SerializeField]
        [Range(0.0f, 1.0f)]
        private float m_ShiftedWristRotationRatio = 0.5f;

        public float shoulderRotationRatio
        {
            get => m_ShoulderRotationRatio;
            set => m_ShoulderRotationRatio = value;
        }

        public float elbowRotationRatio
        {
            get => m_ElbowRotationRatio;
            set => m_ElbowRotationRatio = value;
        }

        public float wristRotationRatio
        {
            get => m_WristRotationRatio;
            set => m_WristRotationRatio = value;
        }

        public float minJointShiftAngle
        {
            get => m_JointShiftAngle.x;
            set => m_JointShiftAngle.x = value;
        }

        public float maxJointShiftAngle
        {
            get => m_JointShiftAngle.y;
            set => m_JointShiftAngle.y = value;
        }

        public float jointShiftExponent
        {
            get => m_JointShiftExponent;
            set => m_JointShiftExponent = value;
        }

        public float shiftedShoulderRotationRatio
        {
            get => m_ShiftedShoulderRotationRatio;
            set => m_ShiftedShoulderRotationRatio = value;
        }

        public float shiftedElbowRotationRatio
        {
            get => m_ShiftedElbowRotationRatio;
            set => m_ShiftedElbowRotationRatio = value;
        }

        public float shiftedWristRotationRatio
        {
            get => m_ShiftedWristRotationRatio;
            set => m_ShiftedWristRotationRatio = value;
        }

        protected override void CalculateFinalJointRotations(Quaternion controllerOrientation, Quaternion xyRotation, Quaternion lerpRotation)
        {
            float totalAngle = Quaternion.Angle(xyRotation, Quaternion.identity);
            float angleSpan = maxJointShiftAngle - minJointShiftAngle;
            float angleRatio = angleSpan > 1e-6f
                ? Mathf.Clamp01((totalAngle - minJointShiftAngle) / angleSpan)
                : (totalAngle >= maxJointShiftAngle ? 1.0f : 0.0f);
            float shiftRatio = Mathf.Pow(angleRatio, m_JointShiftExponent);

            float shoulderRatio = Mathf.Lerp(m_ShoulderRotationRatio, m_ShiftedShoulderRotationRatio, shiftRatio);
            float elbowRatio = Mathf.Lerp(m_ElbowRotationRatio, m_ShiftedElbowRotationRatio, shiftRatio);
            float wristRatio = Mathf.Lerp(m_WristRotationRatio, m_ShiftedWristRotationRatio, shiftRatio);

            Quaternion swingShoulderRot = Quaternion.Lerp(Quaternion.identity, xyRotation, shoulderRatio);
            Quaternion swingElbowRot = Quaternion.Lerp(Quaternion.identity, xyRotation, elbowRatio);
            Quaternion swingWristRot = Quaternion.Lerp(Quaternion.identity, xyRotation, wristRatio);

            Quaternion shoulderRot = m_TorsoRotation * swingShoulderRot;
            m_ElbowRotation = shoulderRot * swingElbowRot;
            m_WristRotation = m_ElbowRotation * swingWristRot;
            m_ControllerRotation = m_TorsoRotation * controllerOrientation;
            m_TorsoRotation = shoulderRot;
        }
    }
}
