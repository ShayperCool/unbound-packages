// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;
using UnityEngine.Serialization;

namespace Cinemachine
{
    [Serializable]
    [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
    public struct AxisState
    {
        public interface IInputAxisProvider
        {
            float GetAxisValue(int axis);
        }

        public enum SpeedMode
        {
            MaxSpeed = 0,
            InputValueGain = 1
        }

        [Serializable]
        [DocumentationSorting(DocumentationSortingAttribute.Level.UserRef)]
        public struct Recentering
        {
            [Tooltip("If checked, will enable automatic recentering of the axis. If unchecked, recenting is disabled.")]
            public bool m_enabled;

            [Tooltip("If no user input has been detected on the axis, the axis will wait this long in seconds before recentering.")]
            public float m_WaitTime;

            [Tooltip("How long it takes to reach destination once recentering has started.")]
            public float m_RecenteringTime;

            [SerializeField]
            [HideInInspector]
            [FormerlySerializedAs("m_HeadingDefinition")]
            private int m_LegacyHeadingDefinition;

            [SerializeField]
            [HideInInspector]
            [FormerlySerializedAs("m_VelocityFilterStrength")]
            private int m_LegacyVelocityFilterStrength;

            private float mLastAxisInputTime;
            private float mRecenteringVelocity;

            public Recentering(bool enabled, float waitTime, float recenteringTime)
            {
                m_enabled = enabled;
                m_WaitTime = waitTime;
                m_RecenteringTime = recenteringTime;
                m_LegacyHeadingDefinition = -1;
                m_LegacyVelocityFilterStrength = -1;
                mLastAxisInputTime = 0f;
                mRecenteringVelocity = 0f;
            }

            public void Validate()
            {
                m_WaitTime = Mathf.Max(0f, m_WaitTime);
                m_RecenteringTime = Mathf.Max(0f, m_RecenteringTime);
            }

            public void CopyStateFrom(ref Recentering other)
            {
                if (mLastAxisInputTime != other.mLastAxisInputTime)
                    other.mRecenteringVelocity = 0f;
                mLastAxisInputTime = other.mLastAxisInputTime;
            }

            public void CancelRecentering()
            {
                mLastAxisInputTime = CinemachineCore.CurrentTime;
                mRecenteringVelocity = 0f;
            }

            public void RecenterNow()
            {
                mLastAxisInputTime = -1f;
            }

            public void DoRecentering(ref AxisState axis, float deltaTime, float recenterTarget)
            {
                if (!m_enabled && deltaTime >= 0f)
                    return;

                recenterTarget = axis.ClampValue(recenterTarget);
                if (deltaTime < 0f)
                {
                    CancelRecentering();
                    if (m_enabled)
                        axis.Value = recenterTarget;
                    return;
                }

                float v = axis.ClampValue(axis.Value);
                float delta = recenterTarget - v;
                if (delta == 0f)
                    return;

                if (mLastAxisInputTime >= 0f && CinemachineCore.CurrentTime < mLastAxisInputTime + m_WaitTime)
                    return;

                float r = axis.m_MaxValue - axis.m_MinValue;
                if (axis.m_Wrap && Mathf.Abs(delta) > r * 0.5f)
                    v += Mathf.Sign(recenterTarget - v) * r;

                if (m_RecenteringTime < 0.001f)
                    v = recenterTarget;
                else
                    v = Mathf.SmoothDamp(v, recenterTarget, ref mRecenteringVelocity, m_RecenteringTime * 0.5f, 9999f, deltaTime);

                axis.Value = axis.ClampValue(v);
            }

            internal bool LegacyUpgrade(ref int heading, ref int velocityFilter)
            {
                if (m_LegacyHeadingDefinition != -1 && m_LegacyVelocityFilterStrength != -1)
                {
                    heading = m_LegacyHeadingDefinition;
                    velocityFilter = m_LegacyVelocityFilterStrength;
                    m_LegacyHeadingDefinition = m_LegacyVelocityFilterStrength = -1;
                    return true;
                }
                return false;
            }
        }

        [NoSaveDuringPlay]
        [Tooltip("The current value of the axis.")]
        public float Value;

        [Tooltip("How to interpret the Max Speed setting: in units/second, or as a direct input value multiplier")]
        public SpeedMode m_SpeedMode;

        [Tooltip("The maximum speed of this axis in units/second, or the input value multiplier, depending on the Speed Mode")]
        public float m_MaxSpeed;

        [Tooltip("The amount of time in seconds it takes to accelerate to MaxSpeed with the supplied Axis at its maximum value")]
        public float m_AccelTime;

        [Tooltip("The amount of time in seconds it takes to decelerate the axis to zero if the supplied axis is in a neutral position")]
        public float m_DecelTime;

        [FormerlySerializedAs("m_AxisName")]
        [Tooltip("The name of this axis as specified in Unity Input manager. Setting to an empty string will disable the automatic updating of this axis")]
        public string m_InputAxisName;

        [NoSaveDuringPlay]
        [Tooltip("The value of the input axis. A value of 0 means no input. You can drive this directly from a custom input system, or you can set the Axis Name and have the value driven by the internal Input Manager")]
        public float m_InputAxisValue;

        [FormerlySerializedAs("m_InvertAxis")]
        [Tooltip("If checked, then the raw value of the input axis will be inverted before it is used")]
        public bool m_InvertInput;

        [Tooltip("The minimum value for the axis")]
        public float m_MinValue;

        [Tooltip("The maximum value for the axis")]
        public float m_MaxValue;

        [Tooltip("If checked, then the axis will wrap around at the min/max values, forming a loop")]
        public bool m_Wrap;

        [Tooltip("Automatic recentering to at-rest position")]
        public Recentering m_Recentering;

        private float m_CurrentSpeed;
        private IInputAxisProvider m_InputAxisProvider;
        private int m_InputAxisIndex;
        private int m_LastUpdateFrame;
        private float m_LastUpdateTime;

        private const float Epsilon = UnityVectorExtensions.Epsilon;

        public bool ValueRangeLocked { readonly get; set; }
        public bool HasRecentering { readonly get; set; }
        public bool HasInputProvider => m_InputAxisProvider != null;

        public AxisState(
            float minValue, float maxValue, bool wrap, bool rangeLocked,
            float maxSpeed, float accelTime, float decelTime,
            string name, bool invert)
        {
            m_MinValue = minValue;
            m_MaxValue = maxValue;
            m_Wrap = wrap;
            ValueRangeLocked = rangeLocked;
            HasRecentering = false;
            m_Recentering = new Recentering(false, 1f, 2f);
            m_SpeedMode = SpeedMode.MaxSpeed;
            m_MaxSpeed = maxSpeed;
            m_AccelTime = accelTime;
            m_DecelTime = decelTime;
            Value = (minValue + maxValue) * 0.5f;
            m_InputAxisName = name;
            m_InputAxisValue = 0f;
            m_InvertInput = invert;
            m_CurrentSpeed = 0f;
            m_InputAxisProvider = null;
            m_InputAxisIndex = 0;
            m_LastUpdateFrame = -1;
            m_LastUpdateTime = -1f;
        }

        public void Validate()
        {
            if (m_SpeedMode == SpeedMode.MaxSpeed)
                m_MaxSpeed = Mathf.Max(0f, m_MaxSpeed);
            m_AccelTime = Mathf.Max(0f, m_AccelTime);
            m_DecelTime = Mathf.Max(0f, m_DecelTime);
            m_MaxValue = Mathf.Clamp(m_MaxValue, m_MinValue, m_MaxValue);
            m_Recentering.Validate();
        }

        public void Reset()
        {
            m_InputAxisValue = 0f;
            m_CurrentSpeed = 0f;
            m_LastUpdateTime = -1f;
            m_LastUpdateFrame = -1;
        }

        public void SetInputAxisProvider(int axis, IInputAxisProvider provider)
        {
            m_InputAxisIndex = axis;
            m_InputAxisProvider = provider;
        }

        public bool Update(float deltaTime)
        {
            // Deduplicate updates within the same frame
            int frameCount = Time.frameCount;
            if (m_LastUpdateFrame == frameCount && m_LastUpdateTime >= 0f)
                return false;
            m_LastUpdateFrame = frameCount;
            m_LastUpdateTime = CinemachineCore.CurrentTime;

            if (m_InputAxisProvider != null)
            {
                m_InputAxisValue = m_InputAxisProvider.GetAxisValue(m_InputAxisIndex);
            }
            else if (!string.IsNullOrEmpty(m_InputAxisName))
            {
                try
                {
                    m_InputAxisValue = CinemachineCore.GetInputAxis != null
                        ? CinemachineCore.GetInputAxis(m_InputAxisName)
                        : 0f;
                }
                catch (ArgumentException)
                {
                    m_InputAxisValue = 0f;
                }
            }

            float input = m_InputAxisValue;
            if (m_InvertInput)
                input = -input;

            if (m_SpeedMode == SpeedMode.MaxSpeed)
                return MaxSpeedUpdate(input, deltaTime);

            // SpeedMode.InputValueGain: direct per-frame multiplier (damped when accel/decel > 0)
            float desiredSpeed = input * m_MaxSpeed;
            if (Mathf.Abs(desiredSpeed) < Epsilon)
            {
                if (m_DecelTime < Epsilon)
                    m_CurrentSpeed = 0f;
                else
                    m_CurrentSpeed -= Damper.Damp(m_CurrentSpeed, m_DecelTime, deltaTime);
            }
            else
            {
                if (m_AccelTime < Epsilon)
                    m_CurrentSpeed = desiredSpeed;
                else
                    m_CurrentSpeed += Damper.Damp(desiredSpeed - m_CurrentSpeed, m_AccelTime, deltaTime);
            }

            bool moved = Mathf.Abs(m_CurrentSpeed) > Epsilon;
            if (moved)
            {
                Value = ClampValue(Value + m_CurrentSpeed);
                if (HasRecentering)
                    m_Recentering.CancelRecentering();
            }
            return moved;
        }

        private bool MaxSpeedUpdate(float input, float deltaTime)
        {
            if (m_MaxSpeed > Epsilon)
            {
                float targetSpeed = input * m_MaxSpeed;
                if (Mathf.Abs(targetSpeed) < Epsilon || (Mathf.Sign(m_CurrentSpeed) == Mathf.Sign(targetSpeed) && Mathf.Abs(targetSpeed) < Mathf.Abs(m_CurrentSpeed)))
                {
                    float a = Mathf.Abs(targetSpeed - m_CurrentSpeed) / Mathf.Max(Epsilon, m_DecelTime);
                    float delta = Mathf.Min(a * deltaTime, Mathf.Abs(m_CurrentSpeed - targetSpeed));
                    m_CurrentSpeed -= Mathf.Sign(m_CurrentSpeed) * delta;
                }
                else
                {
                    float a = Mathf.Abs(targetSpeed - m_CurrentSpeed) / Mathf.Max(Epsilon, m_AccelTime);
                    m_CurrentSpeed += Mathf.Sign(targetSpeed) * a * deltaTime;
                    if (Mathf.Sign(m_CurrentSpeed) == Mathf.Sign(targetSpeed) && Mathf.Abs(m_CurrentSpeed) > Mathf.Abs(targetSpeed))
                        m_CurrentSpeed = targetSpeed;
                }
            }
            else
            {
                m_CurrentSpeed = 0f;
            }

            float maxSpeed = GetMaxSpeed();
            m_CurrentSpeed = Mathf.Clamp(m_CurrentSpeed, -maxSpeed, maxSpeed);
            if (Mathf.Abs(m_CurrentSpeed) < Epsilon)
                m_CurrentSpeed = 0f;

            Value = ClampValue(Value + m_CurrentSpeed * deltaTime);

            bool hasInput = Mathf.Abs(input) > Epsilon;
            if (hasInput && HasRecentering)
                m_Recentering.CancelRecentering();
            return hasInput;
        }

        private float GetMaxSpeed()
        {
            float range = m_MaxValue - m_MinValue;
            if (!m_Wrap && range > 0f)
            {
                float threshold = range / 10f;
                if (m_CurrentSpeed > 0f && (m_MaxValue - Value) < threshold)
                {
                    float t = (m_MaxValue - Value) / threshold;
                    return Mathf.Lerp(0f, m_MaxSpeed, t);
                }
                if (m_CurrentSpeed < 0f && (Value - m_MinValue) < threshold)
                {
                    float t = (Value - m_MinValue) / threshold;
                    return Mathf.Lerp(0f, m_MaxSpeed, t);
                }
            }
            return m_MaxSpeed;
        }

        internal float ClampValue(float v)
        {
            float r = m_MaxValue - m_MinValue;
            if (m_Wrap && r > Epsilon)
            {
                v = (v - m_MinValue) % r;
                v += m_MinValue + ((v < 0f) ? r : 0f);
            }
            return Mathf.Clamp(v, m_MinValue, m_MaxValue);
        }
    }
}
