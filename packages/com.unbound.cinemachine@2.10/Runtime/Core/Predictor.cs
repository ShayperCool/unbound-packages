// MIT License - Copyright (c) 2026 Unbound Contributors
using System;
using UnityEngine;

namespace Cinemachine.Utility
{
    public static class Damper
    {
        private const float Epsilon = UnityVectorExtensions.Epsilon;
        public const float kNegligibleResidual = 0.01f;
        private const float kLogNegligibleResidual = -4.605170186f; // ln(0.01)

        private static float DecayConstant(float time, float residual)
        {
            return Mathf.Log(1f / residual) / time;
        }

        private static float DecayedRemainder(float initial, float decayConstant, float deltaTime)
        {
            return initial / Mathf.Exp(decayConstant * deltaTime);
        }

        public static float Damp(float initial, float dampTime, float deltaTime)
        {
            if (deltaTime <= 0f)
                return 0f;
            if (dampTime < Epsilon || Mathf.Abs(initial) < Epsilon)
                return initial;
            float k = -kLogNegligibleResidual / dampTime;
            return initial * (1f - Mathf.Exp(-k * deltaTime));
        }

        public static Vector3 Damp(Vector3 initial, Vector3 dampTime, float deltaTime)
        {
            return new Vector3(
                Damp(initial.x, dampTime.x, deltaTime),
                Damp(initial.y, dampTime.y, deltaTime),
                Damp(initial.z, dampTime.z, deltaTime));
        }

        public static Vector3 Damp(Vector3 initial, float dampTime, float deltaTime)
        {
            return new Vector3(
                Damp(initial.x, dampTime, deltaTime),
                Damp(initial.y, dampTime, deltaTime),
                Damp(initial.z, dampTime, deltaTime));
        }
    }

    public class PositionPredictor
    {
        private Vector3 m_Position;
        private Vector3 m_Velocity;
        private Vector3 m_SmoothDampVelocity;
        private bool m_HavePos;

        public float Smoothing;

        public bool IsEmpty()
        {
            return !m_HavePos;
        }

        public void ApplyTransformDelta(Vector3 positionDelta)
        {
            m_Position += positionDelta;
        }

        public void Reset()
        {
            m_HavePos = false;
            m_Position = Vector3.zero;
            m_Velocity = Vector3.zero;
            m_SmoothDampVelocity = Vector3.zero;
        }

        public void AddPosition(Vector3 pos, float deltaTime, float lookaheadTime)
        {
            if (deltaTime < 0f)
            {
                Reset();
                m_Position = pos;
                m_HavePos = true;
                return;
            }

            if (!m_HavePos)
            {
                m_Position = pos;
                m_Velocity = Vector3.zero;
                m_SmoothDampVelocity = Vector3.zero;
                m_HavePos = true;
                return;
            }

            if (deltaTime > 0f)
            {
                Vector3 vel = (pos - m_Position) / deltaTime;
                if (vel.sqrMagnitude < UnityVectorExtensions.Epsilon * UnityVectorExtensions.Epsilon)
                    vel = Vector3.zero;

                if (Smoothing <= UnityVectorExtensions.Epsilon)
                {
                    m_Velocity = vel;
                }
                else
                {
                    float smoothTime = Mathf.Max(0.001f, Smoothing * 0.1f * Mathf.Max(lookaheadTime, 0.1f));
                    m_Velocity = Vector3.SmoothDamp(m_Velocity, vel, ref m_SmoothDampVelocity, smoothTime, float.PositiveInfinity, deltaTime);
                }
                m_Position = pos;
            }
        }

        public Vector3 PredictPositionDelta(float lookaheadTime)
        {
            if (!m_HavePos || lookaheadTime <= 0f)
                return Vector3.zero;
            return m_Velocity * lookaheadTime;
        }

        public Vector3 PredictPosition(float lookaheadTime)
        {
            return m_Position + PredictPositionDelta(lookaheadTime);
        }
    }

    public class HeadingTracker
    {
        private struct Item
        {
            public Vector3 velocity;
            public float weight;
            public float time;
        }

        private readonly Item[] mHistory;
        private int mTop;
        private int mBottom;
        private int mCount;
        private Vector3 mHeadingSum;
        private float mWeightSum;
        private float mWeightTime;
        private Vector3 mLastGoodHeading = Vector3.zero;
        private readonly float mDecayExponent;

        public HeadingTracker(int filterSize)
        {
            filterSize = Mathf.Max(0, filterSize);
            mHistory = filterSize > 0 ? new Item[filterSize] : Array.Empty<Item>();
            float historyHalfLife = filterSize / 5f;
            mDecayExponent = -Mathf.Log(2f) / Mathf.Max(historyHalfLife, 0.001f);
            ClearHistory();
        }

        public int FilterSize => mHistory.Length;

        private void ClearHistory()
        {
            mTop = mBottom = mCount = 0;
            mWeightSum = 0f;
            mHeadingSum = Vector3.zero;
            mWeightTime = 0f;
        }

        private float Decay(float time)
        {
            return Mathf.Exp(time * mDecayExponent);
        }

        public void Add(Vector3 velocity)
        {
            if (FilterSize == 0)
            {
                mLastGoodHeading = velocity;
                return;
            }

            float weight = velocity.magnitude;
            if (weight > UnityVectorExtensions.Epsilon)
            {
                Item item = new Item
                {
                    velocity = velocity,
                    weight = weight,
                    time = CinemachineCore.CurrentTime
                };
                if (mCount == FilterSize)
                    PopBottom();
                ++mCount;
                mHistory[mTop] = item;
                if (++mTop == FilterSize)
                    mTop = 0;

                mWeightSum *= Decay(item.time - mWeightTime);
                mWeightTime = item.time;
                mWeightSum += weight;
                mHeadingSum += item.velocity;
            }
        }

        private void PopBottom()
        {
            if (mCount > 0)
            {
                float time = CinemachineCore.CurrentTime;
                Item item = mHistory[mBottom];
                if (++mBottom == FilterSize)
                    mBottom = 0;
                --mCount;

                float decay = Decay(time - item.time);
                mWeightSum -= item.weight * decay;
                mHeadingSum -= item.velocity * decay;
                if (mWeightSum <= UnityVectorExtensions.Epsilon || mCount == 0)
                    ClearHistory();
            }
        }

        public void DecayHistory()
        {
            float time = CinemachineCore.CurrentTime;
            float decay = Decay(time - mWeightTime);
            mWeightSum *= decay;
            mWeightTime = time;
            if (mWeightSum < UnityVectorExtensions.Epsilon)
                ClearHistory();
            else
                mHeadingSum *= decay;
        }

        public Vector3 GetReliableHeading()
        {
            if (mWeightSum > UnityVectorExtensions.Epsilon && (mCount == mHistory.Length || mLastGoodHeading.AlmostZero()))
            {
                Vector3 h = mHeadingSum / mWeightSum;
                if (!h.AlmostZero())
                    mLastGoodHeading = h.normalized;
            }
            return mLastGoodHeading;
        }
    }
}
