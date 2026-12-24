// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System.Collections.Generic;
using UnityEngine.Experimental.XR.Interaction;
using UnityEngine.SpatialTracking;

namespace UnityEngine.XR.LegacyInputHelpers
{
    /// <summary>
    /// Kinematic 3DOF controller arm model that estimates 6DOF controller position and orientation
    /// from controller orientation and head pose.
    /// </summary>
    public class ArmModel : BasePoseProvider
    {
        protected static readonly Vector3 DEFAULT_ELBOW_REST_POSITION = new Vector3(0.195f, -0.5f, 0.005f);
        protected static readonly Vector3 DEFAULT_WRIST_REST_POSITION = new Vector3(0.0f, 0.0f, 0.25f);
        protected static readonly Vector3 DEFAULT_CONTROLLER_REST_POSITION = new Vector3(0.0f, 0.0f, 0.05f);
        protected static readonly Vector3 DEFAULT_ARM_EXTENSION_OFFSET = new Vector3(-0.13f, 0.14f, 0.08f);
        protected const float DEFAULT_ELBOW_BEND_RATIO = 0.6f;

        protected const float EXTENSION_WEIGHT = 0.4f;
        protected static readonly Vector3 SHOULDER_POSITION = new Vector3(0.17f, -0.2f, -0.03f);
        protected static readonly Vector3 NECK_OFFSET = new Vector3(0.0f, 0.075f, 0.08f);
        protected const float MIN_EXTENSION_ANGLE = 7.0f;
        protected const float MAX_EXTENSION_ANGLE = 60.0f;

        private const float MIN_ANGULAR_ACCEL = 0.2f;
        private const float ANGULAR_ACCEL_DIVISOR = 45.0f;
        private const float MAX_TORSO_LERP = 0.1f;
        private const float SUPPRESSION_EXPONENT = 6.0f;

        private static readonly List<XRNodeState> s_NodeStates = new List<XRNodeState>();

        [SerializeField]
        private XRNode m_PoseSource = XRNode.LeftHand;

        [SerializeField]
        private XRNode m_HeadPoseSource = XRNode.CenterEye;

        [SerializeField]
        private Vector3 m_ElbowRestPosition = DEFAULT_ELBOW_REST_POSITION;

        [SerializeField]
        private Vector3 m_WristRestPosition = DEFAULT_WRIST_REST_POSITION;

        [SerializeField]
        private Vector3 m_ControllerRestPosition = DEFAULT_CONTROLLER_REST_POSITION;

        [SerializeField]
        private Vector3 m_ArmExtensionOffset = DEFAULT_ARM_EXTENSION_OFFSET;

        [SerializeField]
        [Range(0.0f, 1.0f)]
        private float m_ElbowBendRatio = DEFAULT_ELBOW_BEND_RATIO;

        [SerializeField]
        private bool m_IsLockedToNeck = true;

        protected Vector3 m_NeckPosition;
        protected Vector3 m_ElbowPosition;
        protected Quaternion m_ElbowRotation = Quaternion.identity;
        protected Vector3 m_WristPosition;
        protected Quaternion m_WristRotation = Quaternion.identity;
        protected Vector3 m_ControllerPosition;
        protected Quaternion m_ControllerRotation = Quaternion.identity;
        protected Vector3 m_HandedMultiplier = Vector3.one;
        protected Vector3 m_TorsoDirection = Vector3.forward;
        protected Quaternion m_TorsoRotation = Quaternion.identity;

        public XRNode poseSource
        {
            get => m_PoseSource;
            set => m_PoseSource = value;
        }

        public XRNode headGameObject
        {
            get => m_HeadPoseSource;
            set => m_HeadPoseSource = value;
        }

        public Vector3 elbowRestPosition
        {
            get => m_ElbowRestPosition;
            set => m_ElbowRestPosition = value;
        }

        public Vector3 wristRestPosition
        {
            get => m_WristRestPosition;
            set => m_WristRestPosition = value;
        }

        public Vector3 controllerRestPosition
        {
            get => m_ControllerRestPosition;
            set => m_ControllerRestPosition = value;
        }

        public Vector3 armExtensionOffset
        {
            get => m_ArmExtensionOffset;
            set => m_ArmExtensionOffset = value;
        }

        public float elbowBendRatio
        {
            get => m_ElbowBendRatio;
            set => m_ElbowBendRatio = value;
        }

        public bool isLockedToNeck
        {
            get => m_IsLockedToNeck;
            set => m_IsLockedToNeck = value;
        }

        public Pose finalPose { get; set; }

        public Vector3 neckPosition => m_NeckPosition;

        public Vector3 shoulderPosition => m_NeckPosition + m_TorsoRotation * Vector3.Scale(SHOULDER_POSITION, m_HandedMultiplier);

        public Quaternion shoulderRotation => m_TorsoRotation;

        public Vector3 elbowPosition => m_ElbowPosition;

        public Quaternion elbowRotation => m_ElbowRotation;

        public Vector3 wristPosition => m_WristPosition;

        public Quaternion wristRotation => m_WristRotation;

        public Vector3 controllerPosition => m_ControllerPosition;

        public Quaternion controllerRotation => m_ControllerRotation;

#if UNITY_EDITOR
        public Vector3 torsoDirection => m_TorsoDirection;

        public Quaternion torsoRotation => m_TorsoRotation;
#endif

        protected virtual void OnEnable()
        {
            UpdateTorsoDirection(true);
            OnControllerInputUpdated();
        }

        protected virtual void OnDisable()
        {
        }

        public override PoseDataFlags GetPoseFromProvider(out Pose output)
        {
            if (OnControllerInputUpdated())
            {
                output = finalPose;
                return PoseDataFlags.Position | PoseDataFlags.Rotation;
            }

            output = Pose.identity;
            return PoseDataFlags.NoData;
        }

        public virtual bool OnControllerInputUpdated()
        {
            UpdateHandedness();
            if (!UpdateTorsoDirection(false))
            {
                return false;
            }
            if (!UpdateNeckPosition())
            {
                return false;
            }
            return ApplyArmModel();
        }

        protected virtual void UpdateHandedness()
        {
            switch (m_PoseSource)
            {
                case XRNode.RightHand:
                case XRNode.TrackingReference:
                    m_HandedMultiplier.Set(1.0f, 1.0f, 1.0f);
                    break;
                case XRNode.LeftHand:
                    m_HandedMultiplier.Set(-1.0f, 1.0f, 1.0f);
                    break;
                default:
                    m_HandedMultiplier.Set(0.0f, 1.0f, 1.0f);
                    break;
            }
        }

        protected virtual bool UpdateTorsoDirection(bool forceImmediate)
        {
            if (!TryGetForwardVector(m_HeadPoseSource, out Vector3 gazeDirection))
            {
                return false;
            }

            gazeDirection.y = 0.0f;
            if (gazeDirection.sqrMagnitude > 1e-8f)
            {
                gazeDirection.Normalize();
            }
            else
            {
                gazeDirection = Vector3.forward;
            }

            if (forceImmediate)
            {
                m_TorsoDirection = gazeDirection;
            }
            else
            {
                float angularAccel = 0.0f;
                if (TryGetAngularAcceleration(m_PoseSource, out Vector3 angAccelVec))
                {
                    angularAccel = angAccelVec.magnitude;
                }
                float t = Mathf.Clamp((angularAccel - MIN_ANGULAR_ACCEL) / ANGULAR_ACCEL_DIVISOR, 0.0f, MAX_TORSO_LERP);
                m_TorsoDirection = Vector3.Slerp(m_TorsoDirection, gazeDirection, t);
            }

            m_TorsoRotation = Quaternion.FromToRotation(Vector3.forward, m_TorsoDirection);
            return true;
        }

        protected virtual bool UpdateNeckPosition()
        {
            if (m_IsLockedToNeck && TryGetPosition(m_HeadPoseSource, out Vector3 headPosition))
            {
                return ApplyInverseNeckModel(headPosition, out m_NeckPosition);
            }

            m_NeckPosition = Vector3.zero;
            return true;
        }

        protected virtual bool ApplyArmModel()
        {
            SetUntransformedJointPositions();

            if (!GetControllerRotation(out Quaternion controllerOrientation, out Quaternion xyRotation, out float xAngle))
            {
                return false;
            }

            float extensionRatio = CalculateExtensionRatio(xAngle);
            ApplyExtensionOffset(extensionRatio);

            Quaternion lerpRotation = CalculateLerpRotation(xyRotation, extensionRatio);
            CalculateFinalJointRotations(controllerOrientation, xyRotation, lerpRotation);
            ApplyRotationToJoints();

            finalPose = new Pose(m_ControllerPosition, m_ControllerRotation);
            return true;
        }

        protected virtual void SetUntransformedJointPositions()
        {
            m_ElbowPosition = Vector3.Scale(m_ElbowRestPosition, m_HandedMultiplier);
            m_WristPosition = Vector3.Scale(m_WristRestPosition, m_HandedMultiplier);
            m_ControllerPosition = Vector3.Scale(m_ControllerRestPosition, m_HandedMultiplier);
        }

        protected virtual float CalculateExtensionRatio(float xAngle)
        {
            float normalizedAngle = (xAngle - MIN_EXTENSION_ANGLE) / (MAX_EXTENSION_ANGLE - MIN_EXTENSION_ANGLE);
            return Mathf.Clamp(normalizedAngle, 0.0f, 1.0f);
        }

        protected virtual void ApplyExtensionOffset(float extensionRatio)
        {
            Vector3 extensionOffset = Vector3.Scale(m_ArmExtensionOffset, m_HandedMultiplier);
            m_ElbowPosition += extensionOffset * extensionRatio;
        }

        protected virtual Quaternion CalculateLerpRotation(Quaternion xyRotation, float extensionRatio)
        {
            float totalAngle = Quaternion.Angle(xyRotation, Quaternion.identity);
            float suppression = 1.0f - Mathf.Pow(totalAngle / 180.0f, SUPPRESSION_EXPONENT);
            float lerpValue = ((1.0f - m_ElbowBendRatio) + m_ElbowBendRatio * extensionRatio * EXTENSION_WEIGHT) * suppression;
            return Quaternion.Lerp(Quaternion.identity, xyRotation, lerpValue);
        }

        protected virtual void CalculateFinalJointRotations(Quaternion controllerOrientation, Quaternion xyRotation, Quaternion lerpRotation)
        {
            m_ElbowRotation = m_TorsoRotation * Quaternion.Inverse(lerpRotation) * xyRotation;
            m_WristRotation = m_ElbowRotation * lerpRotation;
            m_ControllerRotation = m_TorsoRotation * controllerOrientation;
        }

        protected virtual void ApplyRotationToJoints()
        {
            m_ElbowPosition = m_NeckPosition + m_TorsoRotation * m_ElbowPosition;
            m_WristPosition = m_ElbowPosition + m_ElbowRotation * m_WristPosition;
            m_ControllerPosition = m_WristPosition + m_WristRotation * m_ControllerPosition;
        }

        protected virtual bool ApplyInverseNeckModel(Vector3 headPosition, out Vector3 calculatedPosition)
        {
            if (!TryGetRotation(m_HeadPoseSource, out Quaternion headRotation))
            {
                calculatedPosition = Vector3.zero;
                return false;
            }

            Vector3 rotatedNeckOffset = headRotation * NECK_OFFSET - NECK_OFFSET.y * Vector3.up;
            calculatedPosition = headPosition - rotatedNeckOffset;
            return true;
        }

        protected bool GetControllerRotation(out Quaternion rotation, out Quaternion xyRotation, out float xAngle)
        {
            if (!TryGetRotation(m_PoseSource, out Quaternion rawRotation))
            {
                rotation = Quaternion.identity;
                xyRotation = Quaternion.identity;
                xAngle = 0.0f;
                return false;
            }

            rotation = Quaternion.Inverse(m_TorsoRotation) * rawRotation;
            Vector3 controllerForward = rotation * Vector3.forward;
            xAngle = 90.0f - Vector3.Angle(controllerForward, Vector3.up);
            xyRotation = Quaternion.FromToRotation(Vector3.forward, controllerForward);
            return true;
        }

        protected bool TryGetForwardVector(XRNode node, out Vector3 forward)
        {
            InputTracking.GetNodeStates(s_NodeStates);
            int count = s_NodeStates.Count;
            for (int i = 0; i < count; i++)
            {
                XRNodeState state = s_NodeStates[i];
                if (state.nodeType == node)
                {
                    if (state.TryGetRotation(out Quaternion rotation) && state.TryGetPosition(out _))
                    {
                        forward = rotation * Vector3.forward;
                        return true;
                    }
                    break;
                }
            }

            forward = Vector3.zero;
            return false;
        }

        protected bool TryGetRotation(XRNode node, out Quaternion rotation)
        {
            InputTracking.GetNodeStates(s_NodeStates);
            int count = s_NodeStates.Count;
            for (int i = 0; i < count; i++)
            {
                XRNodeState state = s_NodeStates[i];
                if (state.nodeType == node)
                {
                    return state.TryGetRotation(out rotation);
                }
            }

            rotation = Quaternion.identity;
            return false;
        }

        protected bool TryGetPosition(XRNode node, out Vector3 position)
        {
            InputTracking.GetNodeStates(s_NodeStates);
            int count = s_NodeStates.Count;
            for (int i = 0; i < count; i++)
            {
                XRNodeState state = s_NodeStates[i];
                if (state.nodeType == node)
                {
                    return state.TryGetPosition(out position);
                }
            }

            position = Vector3.zero;
            return false;
        }

        protected bool TryGetAngularVelocity(XRNode node, out Vector3 angVel)
        {
            InputTracking.GetNodeStates(s_NodeStates);
            int count = s_NodeStates.Count;
            for (int i = 0; i < count; i++)
            {
                XRNodeState state = s_NodeStates[i];
                if (state.nodeType == node)
                {
                    return state.TryGetAngularVelocity(out angVel);
                }
            }

            angVel = Vector3.zero;
            return false;
        }

        protected bool TryGetAngularAcceleration(XRNode node, out Vector3 angularAccel)
        {
            InputTracking.GetNodeStates(s_NodeStates);
            int count = s_NodeStates.Count;
            for (int i = 0; i < count; i++)
            {
                XRNodeState state = s_NodeStates[i];
                if (state.nodeType == node)
                {
                    return state.TryGetAngularAcceleration(out angularAccel);
                }
            }

            angularAccel = Vector3.zero;
            return false;
        }

#if UNITY_EDITOR
        public virtual void OnDrawGizmos()
        {
            if (!enabled || transform.parent == null)
            {
                return;
            }

            Transform parent = transform.parent;
            Vector3 worldNeck = parent.TransformPoint(neckPosition);
            Vector3 worldShoulder = parent.TransformPoint(shoulderPosition);
            Vector3 worldElbow = parent.TransformPoint(elbowPosition);
            Vector3 worldWrist = parent.TransformPoint(wristPosition);
            Vector3 worldController = parent.TransformPoint(controllerPosition);

            Gizmos.color = Color.red;
            Gizmos.DrawSphere(worldNeck, 0.02f);
            Gizmos.DrawLine(worldNeck, worldShoulder);

            Gizmos.color = Color.blue;
            Gizmos.DrawSphere(worldShoulder, 0.02f);
            Gizmos.DrawLine(worldShoulder, worldElbow);

            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(worldElbow, 0.02f);
            Gizmos.DrawLine(worldElbow, worldWrist);

            Gizmos.color = Color.green;
            Gizmos.DrawSphere(worldWrist, 0.02f);
            Gizmos.DrawLine(worldWrist, worldController);

            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(worldController, 0.02f);
        }
#endif
    }
}
