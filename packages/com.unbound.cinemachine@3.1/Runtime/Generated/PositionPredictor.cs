using UnityEngine;

namespace Unity.Cinemachine
{
    public partial struct PositionPredictor
    {
        public float Smoothing;

        private Vector3 m_Velocity;
        private Vector3 m_SmoothDampVelocity;
        private Vector3 m_Pos;
        private bool m_HavePos;

        public Vector3 CurrentPosition => m_Pos;
        public bool IsEmpty => !m_HavePos;

        public void Reset()
        {
            m_HavePos = false;
            m_Velocity = Vector3.zero;
            m_SmoothDampVelocity = Vector3.zero;
        }

        public void AddPosition(Vector3 pos, float deltaTime)
        {
            if (deltaTime < 0f)
                Reset();
            if (m_HavePos && deltaTime > UnityVectorExtensions.Epsilon)
            {
                Vector3 vel = (pos - m_Pos) / deltaTime;
                bool slow = vel.sqrMagnitude < m_Velocity.sqrMagnitude;
                float smoothTime = Smoothing * (slow ? 0.1f : 0.2f);
                if (smoothTime < UnityVectorExtensions.Epsilon)
                    m_Velocity = vel;
                else
                    m_Velocity = Vector3.SmoothDamp(m_Velocity, vel, ref m_SmoothDampVelocity, smoothTime, float.PositiveInfinity, deltaTime);
            }
            m_Pos = pos;
            m_HavePos = true;
        }

        public Vector3 PredictPositionDelta(float lookaheadTime)
        {
            return m_HavePos ? m_Velocity * lookaheadTime : Vector3.zero;
        }

        public void ApplyTransformDelta(Vector3 positionDelta)
        {
            m_Pos += positionDelta;
        }

        public void ApplyRotationDelta(Quaternion rotationDelta)
        {
            m_Velocity = rotationDelta * m_Velocity;
            m_SmoothDampVelocity = rotationDelta * m_SmoothDampVelocity;
        }
    }
}
