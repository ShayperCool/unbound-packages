using System;
using UnityEngine;

namespace Unity.Cinemachine
{
    [Serializable]
    public partial struct DefaultInputAxisDriver
    {
        public float AccelTime;
        public float DecelTime;

        private float m_CurrentVelocity;

        public static DefaultInputAxisDriver Default => new DefaultInputAxisDriver
        {
            AccelTime = 0.05f,
            DecelTime = 0.05f,
        };

        public void Validate()
        {
            AccelTime = Mathf.Max(0f, AccelTime);
            DecelTime = Mathf.Max(0f, DecelTime);
        }

        public void Reset(ref InputAxis axis)
        {
            m_CurrentVelocity = 0f;
            axis.Reset();
        }

        public void CancelCurrentInput(ref InputAxis axis)
        {
            m_CurrentVelocity = 0f;
        }

        public void ProcessInput(ref InputAxis axis, float inputValue, float deltaTime)
        {
            if (deltaTime < 0f)
            {
                m_CurrentVelocity = 0f;
                return;
            }
            if (deltaTime <= 0f)
                return;

            if ((axis.Restrictions & InputAxis.RestrictionFlags.Momentary) != 0)
            {
                float target = axis.ClampValue(axis.Center + inputValue);
                float dampTime = Mathf.Abs(target - axis.Center) < Mathf.Abs(axis.Value - axis.Center)
                    ? DecelTime
                    : AccelTime;
                axis.Value = dampTime < 0.0001f
                    ? target
                    : axis.ClampValue(axis.Value + Damper.Damp(target - axis.Value, dampTime, deltaTime));
                m_CurrentVelocity = 0f;
                return;
            }

            float velDampTime = Mathf.Abs(inputValue) < Mathf.Abs(m_CurrentVelocity) ? DecelTime : AccelTime;
            if (velDampTime < 0.0001f)
                m_CurrentVelocity = inputValue;
            else
                m_CurrentVelocity += Damper.Damp(inputValue - m_CurrentVelocity, velDampTime, deltaTime);

            float rawNext = axis.Value + m_CurrentVelocity * deltaTime;
            float clampedNext = axis.ClampValue(rawNext);
            if (!axis.Wrap)
            {
                if ((rawNext >= axis.Range.y && m_CurrentVelocity > 0f) ||
                    (rawNext <= axis.Range.x && m_CurrentVelocity < 0f))
                {
                    m_CurrentVelocity = 0f;
                }
            }
            axis.Value = clampedNext;
        }
    }
}
