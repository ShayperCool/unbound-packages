using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public class SplinePath : SplinePath<SplineSlice<Spline>>
    {
        public SplinePath(IEnumerable<SplineSlice<Spline>> slices)
            : base(slices)
        {
        }
    }

    public class SplinePath<T> : ISpline, IHasEmptyCurves where T : ISpline
    {
        private T[] m_Slices = Array.Empty<T>();
        private int[] m_Splits = Array.Empty<int>();
        private int m_TotalCount;

        public IReadOnlyList<T> Slices
        {
            get => m_Slices;
            set
            {
                if (value == null)
                {
                    m_Slices = Array.Empty<T>();
                }
                else
                {
                    var arr = new T[value.Count];
                    for (int i = 0; i < value.Count; i++)
                        arr[i] = value[i];
                    m_Slices = arr;
                }
                BuildBranchData();
            }
        }

        public IReadOnlyList<int> EmptyCurves => m_Splits;

        public bool Closed => false;

        public int Count => m_TotalCount;

        public SplinePath(IEnumerable<T> slices)
        {
            if (slices != null)
            {
                var list = new List<T>(slices);
                m_Slices = list.ToArray();
            }
            else
            {
                m_Slices = Array.Empty<T>();
            }
            BuildBranchData();
        }

        private void BuildBranchData()
        {
            m_TotalCount = 0;
            if (m_Slices == null || m_Slices.Length == 0)
            {
                m_Splits = Array.Empty<int>();
                return;
            }

            var splits = new List<int>(m_Slices.Length);
            for (int i = 0; i < m_Slices.Length; i++)
            {
                int sliceCount = m_Slices[i] != null ? m_Slices[i].Count : 0;
                if (sliceCount <= 0)
                    continue;

                if (m_Slices[i] is IHasEmptyCurves subEmpty && subEmpty.EmptyCurves != null)
                {
                    var subList = subEmpty.EmptyCurves;
                    for (int e = 0; e < subList.Count; e++)
                        splits.Add(m_TotalCount + subList[e]);
                }

                m_TotalCount += sliceCount;

                // Bridge curve from last knot of this slice to first knot of next non-empty slice is empty
                if (i < m_Slices.Length - 1)
                    splits.Add(m_TotalCount - 1);
            }

            // Trim trailing split if the last slices were empty
            while (splits.Count > 0 && splits[splits.Count - 1] >= m_TotalCount - 1)
                splits.RemoveAt(splits.Count - 1);

            m_Splits = splits.ToArray();
        }

        private SplineKnotIndex GetBranchKnotIndex(int knotIndex)
        {
            int acc = 0;
            for (int i = 0; i < m_Slices.Length; i++)
            {
                int sliceCount = m_Slices[i] != null ? m_Slices[i].Count : 0;
                if (knotIndex < acc + sliceCount)
                    return new SplineKnotIndex(i, knotIndex - acc);
                acc += sliceCount;
            }

            if (m_Slices.Length > 0)
            {
                int last = m_Slices.Length - 1;
                int c = m_Slices[last] != null ? m_Slices[last].Count : 0;
                return new SplineKnotIndex(last, math.max(0, c - 1));
            }

            return SplineKnotIndex.Invalid;
        }

        internal bool IsEmptyCurve(int curveIndex)
        {
            for (int i = 0; i < m_Splits.Length; i++)
            {
                if (m_Splits[i] == curveIndex)
                    return true;
            }
            return false;
        }

        public BezierKnot this[int index]
        {
            get
            {
                var idx = GetBranchKnotIndex(index);
                return m_Slices[idx.Spline][idx.Knot];
            }
        }

        public BezierKnot this[SplineKnotIndex index] => m_Slices[index.Spline][index.Knot];

        public BezierCurve GetCurve(int knot)
        {
            if (m_TotalCount < 2)
                return default;

            var idx = GetBranchKnotIndex(knot);
            var slice = m_Slices[idx.Spline];
            if (idx.Knot < slice.Count - 1)
                return slice.GetCurve(idx.Knot);

            BezierKnot k = slice[idx.Knot];
            return new BezierCurve(k.Position, k.Position, k.Position, k.Position);
        }

        public float GetCurveLength(int index)
        {
            if (IsEmptyCurve(index) || index < 0 || index >= m_TotalCount - 1)
                return 0f;

            var idx = GetBranchKnotIndex(index);
            var slice = m_Slices[idx.Spline];
            if (idx.Knot >= slice.Count - 1)
                return 0f;
            return slice.GetCurveLength(idx.Knot);
        }

        public float GetLength()
        {
            float total = 0f;
            for (int i = 0; i < m_Slices.Length; i++)
            {
                if (m_Slices[i] != null)
                    total += m_Slices[i].GetLength();
            }
            return total;
        }

        public float3 GetCurveUpVector(int index, float t)
        {
            if (m_TotalCount < 2)
                return new float3(0f, 1f, 0f);

            var idx = GetBranchKnotIndex(index);
            var slice = m_Slices[idx.Spline];
            if (idx.Knot < slice.Count - 1)
                return slice.GetCurveUpVector(idx.Knot, t);
            return math.rotate(slice[idx.Knot].Rotation, new float3(0f, 1f, 0f));
        }

        public float GetCurveInterpolation(int curveIndex, float curveDistance)
        {
            if (IsEmptyCurve(curveIndex) || curveIndex < 0 || curveIndex >= m_TotalCount - 1)
                return 0f;

            var idx = GetBranchKnotIndex(curveIndex);
            var slice = m_Slices[idx.Spline];
            if (idx.Knot >= slice.Count - 1)
                return 0f;
            return slice.GetCurveInterpolation(idx.Knot, curveDistance);
        }

        public IEnumerator<BezierKnot> GetEnumerator()
        {
            for (int i = 0; i < m_Slices.Length; i++)
            {
                var slice = m_Slices[i];
                if (slice == null)
                    continue;
                int c = slice.Count;
                for (int k = 0; k < c; k++)
                    yield return slice[k];
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Serializable]
    internal class SplinePathRef
    {
        [Serializable]
        public class SliceRef
        {
            [SerializeField]
            public int Index;

            [SerializeField]
            public SplineRange Range;
        }

        [SerializeField]
        public SliceRef[] Splines;
    }
}
