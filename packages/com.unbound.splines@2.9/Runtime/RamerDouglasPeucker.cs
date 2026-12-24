using System.Collections.Generic;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    internal class RamerDouglasPeucker<T> where T : IList<float3>
    {
        private T m_Points;
        private bool[] m_Keep;
        private float m_Epsilon;
        private int m_KeepCount;

        public RamerDouglasPeucker(T points)
        {
            m_Points = points;
        }

        public void Reduce(List<float3> results, float epsilon)
        {
            results.Clear();
            if (m_Points == null || m_Points.Count == 0)
                return;

            int count = m_Points.Count;
            if (count <= 2 || epsilon <= 0f)
            {
                for (int i = 0; i < count; i++)
                    results.Add(m_Points[i]);
                return;
            }

            m_Epsilon = epsilon;
            if (m_Keep == null || m_Keep.Length < count)
                m_Keep = new bool[count];
            else
                System.Array.Clear(m_Keep, 0, count);

            m_Keep[0] = true;
            m_Keep[count - 1] = true;
            m_KeepCount = 2;

            ReduceRange(0, count - 1);

            if (results.Capacity < m_KeepCount)
                results.Capacity = m_KeepCount;

            for (int i = 0; i < count; i++)
            {
                if (m_Keep[i])
                    results.Add(m_Points[i]);
            }
        }

        private void ReduceRange(int start, int end)
        {
            if (end - start <= 1)
                return;

            float3 a = m_Points[start];
            float3 b = m_Points[end];
            float maxDist = -1f;
            int maxIdx = -1;

            for (int i = start + 1; i < end; i++)
            {
                float d = SplineMath.DistancePointLine(m_Points[i], a, b);
                if (d > maxDist)
                {
                    maxDist = d;
                    maxIdx = i;
                }
            }

            if (maxIdx > start && maxDist > m_Epsilon)
            {
                m_Keep[maxIdx] = true;
                m_KeepCount++;
                ReduceRange(start, maxIdx);
                ReduceRange(maxIdx, end);
            }
        }
    }
}
