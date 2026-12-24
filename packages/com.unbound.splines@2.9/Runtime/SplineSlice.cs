using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public struct SplineSlice<T> : ISpline where T : ISpline
    {
        public T Spline;
        public SplineRange Range;
        public float4x4 Transform;

        public SplineSlice(T spline, SplineRange range)
            : this(spline, range, float4x4.identity)
        {
        }

        public SplineSlice(T spline, SplineRange range, float4x4 transform)
        {
            Spline = spline;
            Range = range;
            Transform = transform;
        }

        public bool Closed => false;

        public int Count
        {
            get
            {
                if (Spline == null || Spline.Count == 0 || Range.Count <= 0)
                    return 0;

                if (Spline.Closed)
                    return math.clamp(Range.Count, 0, Spline.Count + 1);

                if (Range.Direction == SliceDirection.Backward)
                    return math.clamp(Range.Count, 0, math.max(0, Range.Start + 1));

                return math.clamp(Range.Count, 0, math.max(0, Spline.Count - Range.Start));
            }
        }

        private int MapIndex(int index)
        {
            int raw = Range[index];
            int srcCount = Spline.Count;
            if (Spline.Closed && srcCount > 0)
                return ((raw % srcCount) + srcCount) % srcCount;
            return math.clamp(raw, 0, math.max(0, srcCount - 1));
        }

        public BezierKnot this[int index]
        {
            get
            {
                BezierKnot knot = Spline[MapIndex(index)];
                if (Range.Direction == SliceDirection.Backward)
                    knot = new BezierKnot(knot.Position, knot.TangentOut, knot.TangentIn, knot.Rotation);
                if (!MathUtility.All(Transform, float4x4.identity))
                    knot = knot.Transform(Transform);
                return knot;
            }
        }

        public BezierCurve GetCurve(int index)
        {
            int count = Count;
            if (count < 2)
                return default;
            int i0 = math.clamp(index, 0, count - 2);
            return new BezierCurve(this[i0], this[i0 + 1]);
        }

        public float GetCurveLength(int index)
        {
            int count = Count;
            if (count < 2 || index < 0 || index >= count - 1)
                return 0f;

            if (MathUtility.All(Transform, float4x4.identity))
            {
                int srcCurveIdx = Range.Direction == SliceDirection.Backward
                    ? MapIndex(index + 1)
                    : MapIndex(index);
                return Spline.GetCurveLength(srcCurveIdx);
            }

            return CurveUtility.CalculateLength(GetCurve(index));
        }

        public float GetLength()
        {
            int curveCount = Count - 1;
            if (curveCount <= 0)
                return 0f;

            float total = 0f;
            for (int i = 0; i < curveCount; i++)
                total += GetCurveLength(i);
            return total;
        }

        public float3 GetCurveUpVector(int index, float t)
        {
            int count = Count;
            if (count < 2)
                return new float3(0f, 1f, 0f);

            int i0 = math.clamp(index, 0, count - 2);
            int srcCurveIdx = Range.Direction == SliceDirection.Backward
                ? MapIndex(i0 + 1)
                : MapIndex(i0);
            float srcT = Range.Direction == SliceDirection.Backward ? 1f - math.clamp(t, 0f, 1f) : math.clamp(t, 0f, 1f);
            float3 up = Spline.GetCurveUpVector(srcCurveIdx, srcT);
            if (!MathUtility.All(Transform, float4x4.identity))
                up = MathUtility.SafeNormalize(math.rotate(Transform, up), new float3(0f, 1f, 0f));
            return up;
        }

        public float GetCurveInterpolation(int curveIndex, float curveDistance)
        {
            int count = Count;
            if (count < 2 || curveIndex < 0 || curveIndex >= count - 1)
                return 0f;

            if (MathUtility.All(Transform, float4x4.identity))
            {
                if (Range.Direction == SliceDirection.Backward)
                {
                    int srcCurveIdx = MapIndex(curveIndex + 1);
                    float curveLen = Spline.GetCurveLength(srcCurveIdx);
                    return 1f - Spline.GetCurveInterpolation(srcCurveIdx, math.max(0f, curveLen - curveDistance));
                }

                return Spline.GetCurveInterpolation(MapIndex(curveIndex), curveDistance);
            }

            return CurveUtility.GetDistanceToInterpolation(GetCurve(curveIndex), curveDistance);
        }

        public IEnumerator<BezierKnot> GetEnumerator()
        {
            int count = Count;
            for (int i = 0; i < count; i++)
                yield return this[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
