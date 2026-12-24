using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    public sealed class Spline
    {
        public const int k_Precision = 128;
        public const float k_Step = 1f / k_Precision;

        public AnimationCurve curve;

        [SerializeField]
        bool m_Loop;

        [SerializeField]
        float m_ZeroValue;

        [SerializeField]
        float m_Range;

        AnimationCurve m_InternalLoopingCurve;
        int frameCount = -1;
        int m_CachedLoopKeyCount = -1;
        float m_CachedFirstTime;
        float m_CachedFirstVal;
        float m_CachedLastTime;
        float m_CachedLastVal;

        public float[] cachedData;

        public Spline(AnimationCurve curve, float zeroValue, bool loop, Vector2 bounds)
        {
            this.curve = curve;
            m_ZeroValue = zeroValue;
            m_Loop = loop;
            m_Range = bounds.magnitude;
            cachedData = new float[k_Precision];
            for (int i = 0; i < k_Precision; i++)
                cachedData[i] = zeroValue;
        }

        internal void MarkCached(int frame)
        {
            frameCount = frame;
        }

        internal Spline CreateEmptyClone()
        {
            return new Spline(curve, m_ZeroValue, m_Loop, new Vector2(m_Range, 0f));
        }

        public void Cache(int frame)
        {
            if (frame == frameCount)
                return;

            int length = curve != null ? curve.length : 0;

            if (m_Loop && length > 1)
            {
                var first = curve[0];
                var last = curve[length - 1];
                if (m_InternalLoopingCurve == null
                    || m_CachedLoopKeyCount != length
                    || m_CachedFirstTime != first.time
                    || m_CachedFirstVal != first.value
                    || m_CachedLastTime != last.time
                    || m_CachedLastVal != last.value)
                {
                    if (m_InternalLoopingCurve == null)
                        m_InternalLoopingCurve = new AnimationCurve();

                    var prev = last;
                    prev.time -= m_Range;
                    var next = first;
                    next.time += m_Range;
                    m_InternalLoopingCurve.keys = curve.keys;
                    m_InternalLoopingCurve.AddKey(prev);
                    m_InternalLoopingCurve.AddKey(next);

                    m_CachedLoopKeyCount = length;
                    m_CachedFirstTime = first.time;
                    m_CachedFirstVal = first.value;
                    m_CachedLastTime = last.time;
                    m_CachedLastVal = last.value;
                }
            }

            if (cachedData == null || cachedData.Length != k_Precision)
                cachedData = new float[k_Precision];

            for (int i = 0; i < k_Precision; i++)
                cachedData[i] = Evaluate((float)i * k_Step, length);

            frameCount = frame;
        }

        public float Evaluate(float t, int length)
        {
            if (length == 0 || curve == null)
                return m_ZeroValue;

            if (!m_Loop || length == 1)
                return curve.Evaluate(t);

            if (m_InternalLoopingCurve != null)
                return m_InternalLoopingCurve.Evaluate(t);

            return curve.Evaluate(t);
        }

        public float Evaluate(float t)
        {
            return Evaluate(t, curve != null ? curve.length : 0);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                if (curve != null)
                    hash = hash * 23 + curve.GetHashCode();
                hash = hash * 23 + m_Loop.GetHashCode();
                hash = hash * 23 + m_ZeroValue.GetHashCode();
                hash = hash * 23 + m_Range.GetHashCode();
                return hash;
            }
        }
    }
}
