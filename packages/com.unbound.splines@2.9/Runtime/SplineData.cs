using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public enum PathIndexUnit
    {
        Distance = 0,
        Normalized = 1,
        Knot = 2
    }

    [Serializable]
    public class SplineData<T> : IEnumerable<DataPoint<T>>, ISplineModificationHandler
    {
        private static readonly DataPointComparer s_Comparer = new DataPointComparer();

        private sealed class DataPointComparer : IComparer<DataPoint<T>>
        {
            public int Compare(DataPoint<T> x, DataPoint<T> y) => x.Index.CompareTo(y.Index);
        }

        [SerializeField]
        private PathIndexUnit m_IndexUnit = PathIndexUnit.Knot;

        [SerializeField]
        private List<DataPoint<T>> m_DataPoints = new List<DataPoint<T>>();

        [NonSerialized]
        private T m_DefaultValue;

        [NonSerialized]
        private bool m_NeedsSort;

        public PathIndexUnit PathIndexUnit
        {
            get => m_IndexUnit;
            set => m_IndexUnit = value;
        }

        public T DefaultValue
        {
            get => m_DefaultValue;
            set => m_DefaultValue = value;
        }

        public int Count => m_DataPoints.Count;

        public IEnumerable<float> Indexes
        {
            get
            {
                for (int i = 0; i < m_DataPoints.Count; i++)
                    yield return m_DataPoints[i].Index;
            }
        }

        public DataPoint<T> this[int index]
        {
            get => m_DataPoints[index];
            set => SetDataPoint(index, value);
        }

        public event Action Changed;

        [Obsolete("Use Changed instead.", false)]
        public event Action changed;

        public SplineData()
        {
        }

        public SplineData(T init)
        {
            m_DefaultValue = init;
            m_DataPoints.Add(new DataPoint<T>(0f, init));
        }

        public SplineData(IEnumerable<DataPoint<T>> dataPoints)
        {
            if (dataPoints != null)
            {
                m_DataPoints.AddRange(dataPoints);
                m_DataPoints.Sort(s_Comparer);
            }
        }

        private void RaiseChanged()
        {
            Changed?.Invoke();
            changed?.Invoke();
        }

        public void Add(float t, T data)
        {
            Add(new DataPoint<T>(t, data));
        }

        public int Add(DataPoint<T> dataPoint)
        {
            SortIfNecessary();
            int idx = m_DataPoints.BinarySearch(dataPoint, s_Comparer);
            if (idx < 0)
                idx = ~idx;
            else
            {
                while (idx < m_DataPoints.Count && m_DataPoints[idx].Index <= dataPoint.Index)
                    idx++;
            }
            m_DataPoints.Insert(idx, dataPoint);
            RaiseChanged();
            return idx;
        }

        public int AddDataPointWithDefaultValue(float t, bool useDefaultValue = false)
        {
            SortIfNecessary();
            T value = m_DefaultValue;
            if (!useDefaultValue && m_DataPoints.Count > 0)
            {
                int prevIdx = -1;
                for (int i = 0; i < m_DataPoints.Count; i++)
                {
                    if (m_DataPoints[i].Index <= t)
                        prevIdx = i;
                    else
                        break;
                }
                value = prevIdx >= 0 ? m_DataPoints[prevIdx].Value : m_DataPoints[0].Value;
            }
            return Add(new DataPoint<T>(t, value));
        }

        public void SetDataPoint(int index, DataPoint<T> value)
        {
            m_DataPoints[index] = value;
            m_NeedsSort = true;
            SortIfNecessary();
            RaiseChanged();
        }

        public void SetDataPointNoSort(int index, DataPoint<T> value)
        {
            m_DataPoints[index] = value;
            m_NeedsSort = true;
            RaiseChanged();
        }

        public int MoveDataPoint(int index, float newIndex)
        {
            if (index < 0 || index >= m_DataPoints.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            var dp = m_DataPoints[index];
            m_DataPoints.RemoveAt(index);
            dp.Index = newIndex;
            return Add(dp);
        }

        public void RemoveAt(int index)
        {
            m_DataPoints.RemoveAt(index);
            RaiseChanged();
        }

        public bool RemoveDataPoint(float t)
        {
            SortIfNecessary();
            for (int i = 0; i < m_DataPoints.Count; i++)
            {
                if (math.abs(m_DataPoints[i].Index - t) <= 1e-5f)
                {
                    m_DataPoints.RemoveAt(i);
                    RaiseChanged();
                    return true;
                }
            }
            return false;
        }

        public void Clear()
        {
            m_DataPoints.Clear();
            m_NeedsSort = false;
            RaiseChanged();
        }

        public void SortIfNecessary()
        {
            if (!m_NeedsSort)
                return;
            m_DataPoints.Sort(s_Comparer);
            m_NeedsSort = false;
        }

        public float GetNormalizedInterpolation<TSplineType>(TSplineType spline, float t)
            where TSplineType : ISpline
        {
            return SplineUtility.GetNormalizedInterpolation(spline, t, m_IndexUnit);
        }

        private static float GetUnitPeriod<TSplineType>(TSplineType spline, PathIndexUnit unit)
            where TSplineType : ISpline
        {
            switch (unit)
            {
                case PathIndexUnit.Distance:
                    return spline.GetLength();
                case PathIndexUnit.Normalized:
                    return 1f;
                case PathIndexUnit.Knot:
                    return spline.Closed ? spline.Count : math.max(0, spline.Count - 1);
                default:
                    return 1f;
            }
        }

        private static float ConvertIndexPreservingRevolutions<TSplineType>(
            TSplineType spline,
            float value,
            PathIndexUnit fromUnit,
            PathIndexUnit toUnit)
            where TSplineType : ISpline
        {
            if (fromUnit == toUnit)
                return value;

            if (spline.Closed)
            {
                float fromPeriod = GetUnitPeriod(spline, fromUnit);
                float toPeriod = GetUnitPeriod(spline, toUnit);
                if (fromPeriod > 1e-8f)
                {
                    float revolutions = math.floor(value / fromPeriod);
                    float remainder = value - revolutions * fromPeriod;
                    float convertedRem = SplineUtility.ConvertIndexUnit(spline, remainder, fromUnit, toUnit);
                    return revolutions * toPeriod + convertedRem;
                }
            }

            return SplineUtility.ConvertIndexUnit(spline, value, fromUnit, toUnit);
        }

        public void ConvertPathUnit<TSplineType>(TSplineType spline, PathIndexUnit toUnit)
            where TSplineType : ISpline
        {
            if (toUnit == m_IndexUnit)
                return;

            if (spline != null && spline.Count > 0)
            {
                for (int i = 0; i < m_DataPoints.Count; i++)
                {
                    var dp = m_DataPoints[i];
                    dp.Index = ConvertIndexPreservingRevolutions(spline, dp.Index, m_IndexUnit, toUnit);
                    m_DataPoints[i] = dp;
                }
            }

            m_IndexUnit = toUnit;
            m_NeedsSort = true;
            SortIfNecessary();
            RaiseChanged();
        }

        public T Evaluate<TSpline, TInterpolator>(TSpline spline, float t, TInterpolator interpolator)
            where TSpline : ISpline
            where TInterpolator : IInterpolator<T>
        {
            return Evaluate(spline, t, m_IndexUnit, interpolator);
        }

        public T Evaluate<TSpline, TInterpolator>(
            TSpline spline,
            float t,
            PathIndexUnit indexUnit,
            TInterpolator interpolator)
            where TSpline : ISpline
            where TInterpolator : IInterpolator<T>
        {
            if (spline == null || spline.Count < 1 || m_DataPoints.Count == 0)
                return default;

            if (m_NeedsSort)
                SortIfNecessary();

            int count = m_DataPoints.Count;
            if (count == 1)
                return m_DataPoints[0].Value;

            float query = indexUnit == m_IndexUnit
                ? t
                : ConvertIndexPreservingRevolutions(spline, t, indexUnit, m_IndexUnit);

            var first = m_DataPoints[0];
            var last = m_DataPoints[count - 1];

            if (query <= first.Index)
            {
                if (!spline.Closed || query == first.Index)
                    return first.Value;

                float period = GetUnitPeriod(spline, m_IndexUnit);
                float wrapSpan = (period - last.Index) + first.Index;
                if (period <= 1e-8f || wrapSpan <= 1e-8f)
                    return first.Value;

                float wrapped = query - math.floor(query / period) * period;
                if (wrapped >= last.Index)
                {
                    float alpha = (wrapped - last.Index) / wrapSpan;
                    return interpolator.Interpolate(last.Value, first.Value, math.saturate(alpha));
                }
                if (wrapped <= first.Index)
                {
                    float alpha = ((period - last.Index) + wrapped) / wrapSpan;
                    return interpolator.Interpolate(last.Value, first.Value, math.saturate(alpha));
                }
                query = wrapped;
            }
            else if (query >= last.Index)
            {
                if (!spline.Closed || query == last.Index)
                    return last.Value;

                float period = GetUnitPeriod(spline, m_IndexUnit);
                float wrapSpan = (period - last.Index) + first.Index;
                if (period <= 1e-8f || wrapSpan <= 1e-8f)
                    return last.Value;

                float wrapped = query - math.floor(query / period) * period;
                if (wrapped >= last.Index)
                {
                    float alpha = (wrapped - last.Index) / wrapSpan;
                    return interpolator.Interpolate(last.Value, first.Value, math.saturate(alpha));
                }
                if (wrapped <= first.Index)
                {
                    float alpha = ((period - last.Index) + wrapped) / wrapSpan;
                    return interpolator.Interpolate(last.Value, first.Value, math.saturate(alpha));
                }
                query = wrapped;
            }

            // Binary search for enclosing bracket [lo, hi]
            int lo = 0;
            int hi = count - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (m_DataPoints[mid].Index <= query)
                    lo = mid;
                else
                    hi = mid;
            }

            var a = m_DataPoints[lo];
            var b = m_DataPoints[hi];
            float span = b.Index - a.Index;
            float factor = span > 1e-8f ? math.saturate((query - a.Index) / span) : 0f;
            return interpolator.Interpolate(a.Value, b.Value, factor);
        }

        void ISplineModificationHandler.OnSplineModified(SplineModificationData data)
        {
            if (m_DataPoints.Count == 0 || m_IndexUnit != PathIndexUnit.Knot)
                return;

            if (data.Modification == SplineModification.KnotInserted && data.KnotIndex >= 0)
            {
                for (int i = 0; i < m_DataPoints.Count; i++)
                {
                    var dp = m_DataPoints[i];
                    if (dp.Index >= data.KnotIndex)
                    {
                        dp.Index += 1f;
                        m_DataPoints[i] = dp;
                    }
                }
            }
            else if (data.Modification == SplineModification.KnotRemoved && data.KnotIndex >= 0)
            {
                for (int i = 0; i < m_DataPoints.Count; i++)
                {
                    var dp = m_DataPoints[i];
                    if (dp.Index > data.KnotIndex)
                    {
                        dp.Index = math.max(data.KnotIndex, dp.Index - 1f);
                        m_DataPoints[i] = dp;
                    }
                }
            }
        }

        public IEnumerator<DataPoint<T>> GetEnumerator()
        {
            SortIfNecessary();
            return m_DataPoints.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
