using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public struct NativeSpline : ISpline, IDisposable
    {
        private const int SegmentResolution = CurveUtility.DefaultLutResolution;

        [ReadOnly]
        private NativeArray<BezierKnot> m_Knots;

        [ReadOnly]
        private NativeArray<BezierCurve> m_Curves;

        [ReadOnly]
        private NativeArray<DistanceToInterpolation> m_SegmentLengths;

        [ReadOnly]
        private NativeArray<float3> m_UpVectors;

        [ReadOnly]
        private NativeArray<float> m_CumulativeCurveLengths;

        private bool m_Closed;
        private float m_Length;
        private bool m_HasUpVectors;

        public NativeArray<BezierKnot> Knots => m_Knots;
        public NativeArray<BezierCurve> Curves => m_Curves;
        public bool Closed => m_Closed;
        public int Count => m_Knots.IsCreated ? m_Knots.Length : 0;

        public BezierKnot this[int index] => m_Knots[index];

        public NativeSpline(ISpline spline, Allocator allocator = Allocator.Temp)
            : this(spline, float4x4.identity, false, allocator)
        {
        }

        public NativeSpline(ISpline spline, bool cacheUpVectors, Allocator allocator = Allocator.Temp)
            : this(spline, float4x4.identity, cacheUpVectors, allocator)
        {
        }

        public NativeSpline(ISpline spline, float4x4 transform, Allocator allocator = Allocator.Temp)
            : this(spline, transform, false, allocator)
        {
        }

        public NativeSpline(ISpline spline, float4x4 transform, bool cacheUpVectors, Allocator allocator = Allocator.Temp)
            : this(
                spline,
                spline is IHasEmptyCurves empty ? empty.EmptyCurves : null,
                spline != null && spline.Closed,
                transform,
                cacheUpVectors,
                allocator)
        {
        }

        public NativeSpline(
            IReadOnlyList<BezierKnot> knots,
            bool closed,
            float4x4 transform,
            Allocator allocator = Allocator.Temp)
            : this(knots, null, closed, transform, false, allocator)
        {
        }

        public NativeSpline(
            IReadOnlyList<BezierKnot> knots,
            bool closed,
            float4x4 transform,
            bool cacheUpVectors,
            Allocator allocator = Allocator.Temp)
            : this(knots, null, closed, transform, cacheUpVectors, allocator)
        {
        }

        public NativeSpline(
            IReadOnlyList<BezierKnot> knots,
            IReadOnlyList<int> splits,
            bool closed,
            float4x4 transform,
            Allocator allocator = Allocator.Temp)
            : this(knots, splits, closed, transform, false, allocator)
        {
        }

        public NativeSpline(
            IReadOnlyList<BezierKnot> knots,
            IReadOnlyList<int> splits,
            bool closed,
            float4x4 transform,
            bool cacheUpVectors,
            Allocator allocator = Allocator.Temp)
        {
            int knotCount = knots != null ? knots.Count : 0;
            m_Closed = closed;
            m_Length = 0f;
            m_HasUpVectors = cacheUpVectors && knotCount > 0;

            m_Knots = new NativeArray<BezierKnot>(knotCount, allocator);
            m_Curves = new NativeArray<BezierCurve>(knotCount, allocator);
            m_SegmentLengths = new NativeArray<DistanceToInterpolation>(knotCount * SegmentResolution, allocator);
            m_UpVectors = new NativeArray<float3>(m_HasUpVectors ? knotCount * SegmentResolution : 0, allocator);
            m_CumulativeCurveLengths = new NativeArray<float>(knotCount, allocator);

            if (knotCount == 0)
                return;

            bool isIdentity = MathUtility.All(transform, float4x4.identity);
            for (int i = 0; i < knotCount; i++)
                m_Knots[i] = isIdentity ? knots[i] : knots[i].Transform(transform);

            int curveCount = closed ? knotCount : math.max(0, knotCount - 1);
            float runningLength = 0f;

            for (int i = 0; i < curveCount; i++)
            {
                bool isSplit = false;
                if (splits != null)
                {
                    for (int s = 0; s < splits.Count; s++)
                    {
                        if (splits[s] == i)
                        {
                            isSplit = true;
                            break;
                        }
                    }
                }

                int next = (i + 1) % knotCount;
                BezierKnot k0 = m_Knots[i];
                BezierKnot k1 = m_Knots[next];
                int segOffset = i * SegmentResolution;

                if (isSplit)
                {
                    var emptyCurve = new BezierCurve(k0.Position, k0.Position, k0.Position, k0.Position);
                    m_Curves[i] = emptyCurve;
                    for (int j = 0; j < SegmentResolution; j++)
                        m_SegmentLengths[segOffset + j] = new DistanceToInterpolation { Distance = 0f, T = j / (float)(SegmentResolution - 1) };
                    if (m_HasUpVectors)
                    {
                        float3 up = math.rotate(k0.Rotation, new float3(0f, 1f, 0f));
                        for (int j = 0; j < SegmentResolution; j++)
                            m_UpVectors[segOffset + j] = up;
                    }
                }
                else
                {
                    var curve = new BezierCurve(k0, k1);
                    m_Curves[i] = curve;
                    CurveUtility.CalculateCurveLengthsSlice(curve, m_SegmentLengths, segOffset, SegmentResolution);
                    float segLen = m_SegmentLengths[segOffset + SegmentResolution - 1].Distance;
                    runningLength += segLen;

                    if (m_HasUpVectors)
                    {
                        float3 startUp = math.rotate(k0.Rotation, new float3(0f, 1f, 0f));
                        float3 endUp = math.rotate(k1.Rotation, new float3(0f, 1f, 0f));
                        CurveUtility.EvaluateUpVectorsNative(curve, startUp, endUp, m_UpVectors, segOffset, SegmentResolution);
                    }
                }

                m_CumulativeCurveLengths[i] = runningLength;
            }

            // Fill trailing slot for open splines
            if (!closed && knotCount > 0)
            {
                int last = knotCount - 1;
                m_Curves[last] = new BezierCurve(m_Knots[last].Position, m_Knots[last].Position, m_Knots[last].Position, m_Knots[last].Position);
                m_CumulativeCurveLengths[last] = runningLength;
            }

            m_Length = runningLength;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetLength() => m_Length;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public BezierCurve GetCurve(int index) => m_Curves[index];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetCurveLength(int curveIndex)
        {
            int count = Count;
            if (count < 2)
                return 0f;
            int maxCurve = m_Closed ? count - 1 : count - 2;
            if (curveIndex < 0 || curveIndex > maxCurve)
                return 0f;
            return m_SegmentLengths[curveIndex * SegmentResolution + SegmentResolution - 1].Distance;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetCurveInterpolation(int curveIndex, float curveDistance)
        {
            int count = Count;
            if (count < 2)
                return 0f;
            int maxCurve = m_Closed ? count - 1 : count - 2;
            if (curveIndex < 0 || curveIndex > maxCurve)
                return 0f;
            return CurveUtility.GetDistanceToInterpolationNative(
                m_SegmentLengths,
                curveIndex * SegmentResolution,
                SegmentResolution,
                curveDistance);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float3 GetCurveUpVector(int index, float t)
        {
            int count = Count;
            if (count == 0)
                return new float3(0f, 1f, 0f);
            if (count == 1)
                return math.rotate(m_Knots[0].Rotation, new float3(0f, 1f, 0f));

            int maxCurve = m_Closed ? count - 1 : count - 2;
            int ci = math.clamp(index, 0, maxCurve);
            if (m_HasUpVectors && m_UpVectors.IsCreated && m_UpVectors.Length > 0)
                return CurveUtility.SampleUpVectorNativeLut(m_UpVectors, ci * SegmentResolution, SegmentResolution, t);

            int next = (ci + 1) % count;
            float3 startUp = math.rotate(m_Knots[ci].Rotation, new float3(0f, 1f, 0f));
            float3 endUp = math.rotate(m_Knots[next].Rotation, new float3(0f, 1f, 0f));
            return CurveUtility.EvaluateUpVector(m_Curves[ci], t, startUp, endUp);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int SplineToCurveTFast(float splineT, out float curveT)
        {
            int count = m_Knots.Length;
            if (count <= 1)
            {
                curveT = 0f;
                return 0;
            }

            int curveCount = m_Closed ? count : count - 1;
            float targetDist = math.clamp(splineT, 0f, 1f) * m_Length;
            if (targetDist <= 0f || m_Length <= 1e-12f)
            {
                curveT = 0f;
                return 0;
            }

            if (targetDist >= m_Length)
            {
                int lastCurve = curveCount - 1;
                while (lastCurve > 0 && m_SegmentLengths[lastCurve * SegmentResolution + SegmentResolution - 1].Distance <= 1e-12f)
                    lastCurve--;
                curveT = 1f;
                return lastCurve;
            }

            int lo = 0;
            int hi = curveCount - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (m_CumulativeCurveLengths[mid] < targetDist)
                    lo = mid + 1;
                else
                    hi = mid;
            }

            float prevCum = lo > 0 ? m_CumulativeCurveLengths[lo - 1] : 0f;
            float localDist = targetDist - prevCum;
            curveT = CurveUtility.GetDistanceToInterpolationNative(
                m_SegmentLengths,
                lo * SegmentResolution,
                SegmentResolution,
                localDist);
            return lo;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal bool EvaluateFast(float t, out float3 position, out float3 tangent, out float3 upVector)
        {
            int count = m_Knots.IsCreated ? m_Knots.Length : 0;
            if (count < 1)
            {
                position = float3.zero;
                tangent = float3.zero;
                upVector = new float3(0f, 1f, 0f);
                return false;
            }

            if (count == 1)
            {
                BezierKnot k0 = m_Knots[0];
                position = k0.Position;
                tangent = float3.zero;
                upVector = math.rotate(k0.Rotation, new float3(0f, 1f, 0f));
                return true;
            }

            int ci = SplineToCurveTFast(t, out float ct);
            BezierCurve curve = m_Curves[ci];
            float u = 1f - ct;
            float u2 = u * u;
            float t2 = ct * ct;
            position = (u2 * u) * curve.P0
                     + (3f * u2 * ct) * curve.P1
                     + (3f * u * t2) * curve.P2
                     + (t2 * ct) * curve.P3;
            tangent = (3f * u2) * (curve.P1 - curve.P0)
                    + (6f * u * ct) * (curve.P2 - curve.P1)
                    + (3f * t2) * (curve.P3 - curve.P2);

            if (m_HasUpVectors)
            {
                upVector = CurveUtility.SampleUpVectorNativeLut(m_UpVectors, ci * SegmentResolution, SegmentResolution, ct);
            }
            else
            {
                int next = (ci + 1) % count;
                float3 startUp = math.rotate(m_Knots[ci].Rotation, new float3(0f, 1f, 0f));
                float3 endUp = math.rotate(m_Knots[next].Rotation, new float3(0f, 1f, 0f));
                upVector = CurveUtility.EvaluateUpVector(curve, ct, startUp, endUp);
            }
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal float CurveToSplineTFast(int curveIndex, float localT)
        {
            if (m_Length <= 1e-12f || !m_Knots.IsCreated || m_Knots.Length <= 1)
                return 0f;

            int curveCount = m_Closed ? m_Knots.Length : m_Knots.Length - 1;
            int ci = math.clamp(curveIndex, 0, curveCount - 1);
            float prevCum = ci > 0 ? m_CumulativeCurveLengths[ci - 1] : 0f;

            float scaled = math.clamp(localT, 0f, 1f) * (SegmentResolution - 1);
            int idx = (int)scaled;
            int segOffset = ci * SegmentResolution;
            float localDist;
            if (idx >= SegmentResolution - 1)
            {
                localDist = m_SegmentLengths[segOffset + SegmentResolution - 1].Distance;
            }
            else
            {
                float frac = scaled - idx;
                localDist = math.lerp(
                    m_SegmentLengths[segOffset + idx].Distance,
                    m_SegmentLengths[segOffset + idx + 1].Distance,
                    frac);
            }

            return math.clamp((prevCum + localDist) / m_Length, 0f, 1f);
        }

        public void Dispose()
        {
            if (m_Knots.IsCreated) m_Knots.Dispose();
            if (m_Curves.IsCreated) m_Curves.Dispose();
            if (m_SegmentLengths.IsCreated) m_SegmentLengths.Dispose();
            if (m_UpVectors.IsCreated) m_UpVectors.Dispose();
            if (m_CumulativeCurveLengths.IsCreated) m_CumulativeCurveLengths.Dispose();
            m_HasUpVectors = false;
            m_Length = 0f;
        }

        public IEnumerator<BezierKnot> GetEnumerator()
        {
            int count = Count;
            for (int i = 0; i < count; i++)
                yield return m_Knots[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
