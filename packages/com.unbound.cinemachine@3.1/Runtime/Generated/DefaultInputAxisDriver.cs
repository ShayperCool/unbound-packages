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
            if (deltaTime <= 0f)
                return;

            float dampTime = Mathf.Abs(inputValue) < Mathf.Abs(m_CurrentVelocity) ? DecelTime : AccelTime;
            if (dampTime < 0.0001f)
                m_CurrentVelocity = inputValue;
            else
                m_CurrentVelocity += Damper.Damp(inputValue - m_CurrentVelocity, dampTime, deltaTime);

            axis.Value = axis.ClampValue(axis.Value + m_CurrentVelocity * deltaTime);
        }
    }
}
