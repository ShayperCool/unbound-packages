// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using Cinemachine.Utility;
using UnityEngine;

namespace Cinemachine
{
    [Serializable]
    public struct AxisBase
    {
        [NoSaveDuringPlay]
        [Tooltip("The current value of the axis.")]
        public float m_Value;

        [Tooltip("The minimum value for the axis")]
        public float m_MinValue;

        [Tooltip("The maximum value for the axis")]
        public float m_MaxValue;

        [Tooltip("If checked, then the axis will wrap around at the min/max values, forming a loop")]
        public bool m_Wrap;

        public void Validate()
        {
            m_MaxValue = Mathf.Clamp(m_MaxValue, m_MinValue, m_MaxValue);
        }
    }

    [Serializable]
    public struct CinemachineInputAxisDriver
    {
        [Tooltip("Multiply the input by this amount prior to processing. Controls the input power. Set it to a negative value to invert the input")]
        public float multiplier;

        [Tooltip("The amount of time in seconds it takes to accelerate to a higher speed")]
        public float accelTime;

        [Tooltip("The amount of time in seconds it takes to decelerate to a lower speed")]
        public float decelTime;

        [Tooltip("The name of this axis as specified in Unity Input manager. Setting to an empty string will disable the automatic updating of this axis")]
        public string name;

        [NoSaveDuringPlay]
        [Tooltip("The value of the input axis. A value of 0 means no input. You can drive this directly from a custom input system, or you can set the Axis Name and have the value driven by the internal Input Manager")]
        public float inputValue;

        private float mCurrentSpeed;
        private const float Epsilon = UnityVectorExtensions.Epsilon;

        public void Validate()
        {
            accelTime = Mathf.Max(0f, accelTime);
            decelTime = Mathf.Max(0f, decelTime);
        }

        public bool Update(float deltaTime, ref AxisBase axis)
        {
            if (!string.IsNullOrEmpty(name))
            {
                try
                {
                    inputValue = CinemachineCore.GetInputAxis != null
                        ? CinemachineCore.GetInputAxis(name)
                        : 0f;
                }
                catch (ArgumentException)
                {
                    inputValue = 0f;
                }
            }

            float input = inputValue * multiplier;
            if (deltaTime < Epsilon)
            {
                mCurrentSpeed = 0f;
            }
            else
            {
                float speed = input / deltaTime;
                float dampTime = Mathf.Abs(speed) < Mathf.Abs(mCurrentSpeed) ? decelTime : accelTime;
                speed = mCurrentSpeed + Damper.Damp(speed - mCurrentSpeed, dampTime, deltaTime);
                mCurrentSpeed = speed;

                float range = axis.m_MaxValue - axis.m_MinValue;
                if (!axis.m_Wrap && decelTime > Epsilon && range > Epsilon)
                {
                    float v0 = ClampValue(ref axis, axis.m_Value);
                    float v = ClampValue(ref axis, v0 + speed * deltaTime);
                    float d = (speed > 0f) ? (axis.m_MaxValue - v) : (v - axis.m_MinValue);
                    if (d < (0.1f * range) && Mathf.Abs(speed) > Epsilon)
                        speed = Damper.Damp(v - v0, decelTime, deltaTime) / deltaTime;
                }
                input = speed * deltaTime;
            }

            axis.m_Value = ClampValue(ref axis, axis.m_Value + input);
            return Mathf.Abs(inputValue) > Epsilon;
        }

        public bool Update(float deltaTime, ref AxisState axis)
        {
            AxisBase a = new AxisBase
            {
                m_Value = axis.Value,
                m_MinValue = axis.m_MinValue,
                m_MaxValue = axis.m_MaxValue,
                m_Wrap = axis.m_Wrap
            };
            bool result = Update(deltaTime, ref a);
            axis.Value = a.m_Value;
            return result;
        }

        private float ClampValue(ref AxisBase axis, float v)
        {
            float r = axis.m_MaxValue - axis.m_MinValue;
            if (axis.m_Wrap && r > Epsilon)
            {
                v = (v - axis.m_MinValue) % r;
                v += axis.m_MinValue + ((v < 0f) ? r : 0f);
            }
            return Mathf.Clamp(v, axis.m_MinValue, axis.m_MaxValue);
        }
    }
}
