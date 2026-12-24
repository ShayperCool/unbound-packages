// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    [AddComponentMenu("")]
    [SaveDuringPlay]
    public class CinemachineOrbitalTransposer : CinemachineTransposer
    {
        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct Heading
        {
            [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
            public enum HeadingDefinition
            {
                PositionDelta = 0,
                Velocity = 1,
                TargetForward = 2,
                WorldForward = 3
            }

            [FormerlySerializedAs("m_HeadingDefinition")]
            [Tooltip("How 'forward' is defined. The camera will be placed by default behind the target. PositionDelta will consider 'forward' to be the direction in which the target is moving.")]
            public HeadingDefinition m_Definition;

            [Range(0, 10)]
            [Tooltip("Size of the velocity sampling window for target heading filter. This filters out irregularities in the target's movement. Used only if deriving heading from target's movement (PositionDelta or Velocity)")]
            public int m_VelocityFilterStrength;

            [Range(-180f, 180f)]
            [FormerlySerializedAs("m_HeadingBias")]
            [Tooltip("Where the camera is placed when the X-axis value is zero. This is a rotation in degrees around the Y axis. When this value is 0, the camera will be placed behind the target. Nonzero offsets will rotate the zero position around the target.")]
            public float m_Bias;

            public Heading(HeadingDefinition def, int filterStrength, float bias)
            {
                m_Definition = def;
                m_VelocityFilterStrength = filterStrength;
                m_Bias = bias;
            }
        }

        [Space]
        [OrbitalTransposerHeadingProperty]
        [Tooltip("The definition of Forward. Camera will follow behind.")]
        public Heading m_Heading = new Heading(Heading.HeadingDefinition.TargetForward, 4, 0f);

        [Tooltip("Automatic heading recentering. The settings here defines how the camera will reposition itself in the absence of player input.")]
        public AxisState.Recentering m_RecenterToTargetHeading = new AxisState.Recentering(true, 1f, 2f);

        [Tooltip("Heading Control. The settings here control the behaviour of the camera in response to the user's input.")]
        [AxisStateProperty]
        public AxisState m_XAxis = new AxisState(-180f, 180f, true, false, 300f, 0.1f, 0.1f, "Mouse X", true);

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_Radius")]
        private float m_LegacyRadius = float.MaxValue;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_HeightOffset")]
        private float m_LegacyHeightOffset = float.MaxValue;

        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("m_HeadingBias")]
        private float m_LegacyHeadingBias = float.MaxValue;

        [HideInInspector]
        [NoSaveDuringPlay]
        public bool m_HeadingIsSlave = false;

        internal delegate float UpdateHeadingDelegate(
            CinemachineOrbitalTransposer orbital, float deltaTime, Vector3 up);

        internal UpdateHeadingDelegate HeadingUpdater = (orbital, deltaTime, up) =>
            orbital.UpdateHeading(deltaTime, up, ref orbital.m_XAxis, ref orbital.m_RecenterToTargetHeading, CinemachineCore.Instance.IsLive(orbital.VirtualCamera));

        private float m_LastHeadingAxisInputTime;
        private float m_RecenteringVelocity;
        private Vector3 mLastTargetPosition = Vector3.zero;
        private HeadingTracker mHeadingTracker;
#if CINEMACHINE_PHYSICS
        private Rigidbody mTargetRigidBody;
#endif
        private Transform mPreviousTarget;
        private Vector3 mLastCameraPosition;
        private float mLastHeading;

        public override bool RequiresUserInput => true;

        protected override void OnValidate()
        {
            if (m_LegacyRadius != float.MaxValue && m_LegacyHeightOffset != float.MaxValue && m_LegacyHeadingBias != float.MaxValue)
            {
                m_FollowOffset = new Vector3(0f, m_LegacyHeightOffset, -m_LegacyRadius);
                m_LegacyHeightOffset = m_LegacyRadius = float.MaxValue;
                m_Heading.m_Bias = m_LegacyHeadingBias;
                m_XAxis.m_MaxSpeed /= 10f;
                m_XAxis.m_AccelTime /= 10f;
                m_XAxis.m_DecelTime /= 10f;
                m_LegacyHeadingBias = float.MaxValue;
            }
            m_XAxis.Validate();
            m_RecenterToTargetHeading.Validate();
            base.OnValidate();
        }

        private void OnEnable()
        {
            mPreviousTarget = null;
            mLastTargetPosition = Vector3.zero;
            UpdateInputAxisProvider();
        }

        public void UpdateInputAxisProvider()
        {
            m_XAxis.SetInputAxisProvider(0, null);
            if (!m_HeadingIsSlave && VirtualCamera != null)
            {
                var provider = VirtualCamera.GetInputAxisProvider();
                if (provider != null)
                    m_XAxis.SetInputAxisProvider(0, provider);
            }
        }

        public float UpdateHeading(float deltaTime, Vector3 up, ref AxisState axis)
        {
            return UpdateHeading(deltaTime, up, ref axis, ref m_RecenterToTargetHeading, true);
        }

        public float UpdateHeading(
            float deltaTime, Vector3 up, ref AxisState axis,
            ref AxisState.Recentering recentering, bool isLive)
        {
            if (m_BindingMode == BindingMode.SimpleFollowWithWorldUp)
                axis.m_MinValue = -180f;

            if (deltaTime < 0f || !VirtualCamera.PreviousStateIsValid || !isLive)
            {
                axis.Reset();
                recentering.CancelRecentering();
            }
            else if (axis.Update(deltaTime))
            {
                recentering.CancelRecentering();
            }

            if (m_BindingMode == BindingMode.SimpleFollowWithWorldUp)
            {
                float val = axis.Value;
                axis.Value = 0f;
                return val;
            }

            float targetHeading = GetTargetHeading(axis.Value, GetReferenceOrientation(up));
            if (deltaTime < 0f)
                recentering.CancelRecentering();
            else
                recentering.DoRecentering(ref axis, deltaTime, 0f);

            return targetHeading;
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta)
        {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == FollowTarget)
            {
                mLastTargetPosition += positionDelta;
                mLastCameraPosition += positionDelta;
            }
        }

        public override void ForceCameraPosition(Vector3 pos, Quaternion rot)
        {
            base.ForceCameraPosition(pos, rot);
            mLastCameraPosition = pos;
            m_XAxis.Value = GetAxisClosestValue(pos, VirtualCamera.State.ReferenceUp);
        }

        public override bool OnTransitionFromCamera(
            ICinemachineCamera fromCam, Vector3 worldUp, float deltaTime,
            ref CinemachineVirtualCameraBase.TransitionParams transitionParams)
        {
            m_RecenterToTargetHeading.DoRecentering(ref m_XAxis, -1f, 0f);
            m_RecenterToTargetHeading.CancelRecentering();
            if (fromCam != null && m_BindingMode != BindingMode.SimpleFollowWithWorldUp && transitionParams.m_InheritPosition && !CinemachineCore.Instance.IsLiveInBlend(VirtualCamera))
            {
                m_XAxis.Value = GetAxisClosestValue(fromCam.State.RawPosition, worldUp);
                return true;
            }
            return false;
        }

        public float GetAxisClosestValue(Vector3 cameraPos, Vector3 up)
        {
            Quaternion orient = GetReferenceOrientation(up);
            Vector3 fwd = (orient * Vector3.forward).ProjectOntoPlane(up);
            if (fwd.AlmostZero() || FollowTarget == null)
                return mLastHeading;

            float h = 0f;
            if (m_BindingMode != BindingMode.SimpleFollowWithWorldUp)
                h += m_Heading.m_Bias;
            orient = orient * Quaternion.AngleAxis(h, Vector3.up);
            Vector3 targetToCam = (cameraPos - FollowTargetPosition).ProjectOntoPlane(up);
            Vector3 baseOffset = (orient * EffectiveOffset).ProjectOntoPlane(up);
            if (targetToCam.AlmostZero() || baseOffset.AlmostZero())
                return mLastHeading;
            return UnityVectorExtensions.SignedAngle(baseOffset, targetToCam, up);
        }

        public override void MutateCameraState(ref CameraState curState, float deltaTime)
        {
            InitPrevFrameStateInfo(ref curState, deltaTime);

            if (FollowTarget != mPreviousTarget)
            {
                mPreviousTarget = FollowTarget;
#if CINEMACHINE_PHYSICS
                mTargetRigidBody = mPreviousTarget == null ? null : mPreviousTarget.GetComponent<Rigidbody>();
#endif
                mLastTargetPosition = mPreviousTarget == null ? Vector3.zero : mPreviousTarget.position;
                mHeadingTracker = null;
            }

            mLastHeading = HeadingUpdater(this, deltaTime, curState.ReferenceUp);
            float heading = mLastHeading;

            if (IsValid)
            {
                if (m_BindingMode != BindingMode.SimpleFollowWithWorldUp)
                    heading += m_Heading.m_Bias;

                Quaternion headingRot = Quaternion.AngleAxis(heading, Vector3.up);
                Vector3 offset = EffectiveOffset;
                Vector3 pos;
                Quaternion orient;
                TrackTarget(deltaTime, curState.ReferenceUp, headingRot * offset, out pos, out orient);

                Vector3 worldOffset = (orient * headingRot) * offset;
                curState.ReferenceUp = orient * Vector3.up;

                Vector3 targetPos = FollowTargetPosition;
                pos += GetOffsetForMinimumTargetDistance(pos, worldOffset, curState.RawOrientation * Vector3.forward, curState.ReferenceUp, targetPos);
                curState.RawPosition = pos + worldOffset;

                if (deltaTime >= 0f && VirtualCamera.PreviousStateIsValid)
                {
                    Vector3 lookDir = targetPos - curState.RawPosition;
                    if (!lookDir.AlmostZero() && LookAtTarget == null)
                    {
                        // Preserve raw orientation if no Aim stage
                    }
                }
                mLastCameraPosition = curState.RawPosition;
                mLastTargetPosition = targetPos;
            }
        }

        public override Vector3 GetTargetCameraPosition(Vector3 worldUp)
        {
            if (!IsValid)
                return Vector3.zero;
            float heading = mLastHeading;
            if (m_BindingMode != BindingMode.SimpleFollowWithWorldUp)
                heading += m_Heading.m_Bias;
            Quaternion orient = GetReferenceOrientation(worldUp) * Quaternion.AngleAxis(heading, Vector3.up);
            return FollowTargetPosition + orient * EffectiveOffset;
        }

        private float GetTargetHeading(float currentHeading, Quaternion targetOrientation)
        {
            if (m_BindingMode == BindingMode.SimpleFollowWithWorldUp)
                return 0f;
            if (FollowTarget == null)
                return currentHeading;

            var headingDef = m_Heading.m_Definition;
#if CINEMACHINE_PHYSICS
            if (headingDef == Heading.HeadingDefinition.Velocity && mTargetRigidBody == null)
                headingDef = Heading.HeadingDefinition.PositionDelta;
#else
            if (headingDef == Heading.HeadingDefinition.Velocity)
                headingDef = Heading.HeadingDefinition.PositionDelta;
#endif

            Vector3 velocity = Vector3.zero;
            switch (headingDef)
            {
                case Heading.HeadingDefinition.PositionDelta:
                    velocity = FollowTargetPosition - mLastTargetPosition;
                    break;
                case Heading.HeadingDefinition.Velocity:
#if CINEMACHINE_PHYSICS
                    velocity = mTargetRigidBody != null ? mTargetRigidBody.linearVelocity : Vector3.zero;
#endif
                    break;
                case Heading.HeadingDefinition.TargetForward:
                    return currentHeading;
                case Heading.HeadingDefinition.WorldForward:
                {
                    if (m_BindingMode == BindingMode.WorldSpace)
                        return currentHeading;
                    Vector3 worldUp = targetOrientation * Vector3.up;
                    Vector3 worldFwd = Vector3.forward.ProjectOntoPlane(worldUp);
                    if (!worldFwd.AlmostZero())
                        return UnityVectorExtensions.SignedAngle(targetOrientation * Vector3.forward, worldFwd, worldUp) + currentHeading;
                    return currentHeading;
                }
                default:
                    return currentHeading;
            }

            Vector3 up = targetOrientation * Vector3.up;
            velocity = velocity.ProjectOntoPlane(up);
            int filterSize = Mathf.Max(0, m_Heading.m_VelocityFilterStrength * 5);
            if (mHeadingTracker == null || mHeadingTracker.FilterSize != filterSize)
                mHeadingTracker = new HeadingTracker(filterSize);
            mHeadingTracker.DecayHistory();
            if (!velocity.AlmostZero())
                mHeadingTracker.Add(velocity);
            velocity = mHeadingTracker.GetReliableHeading();
            if (!velocity.AlmostZero())
                return UnityVectorExtensions.SignedAngle(targetOrientation * Vector3.forward, velocity, up) + currentHeading;
            return currentHeading;
        }
    }
}
