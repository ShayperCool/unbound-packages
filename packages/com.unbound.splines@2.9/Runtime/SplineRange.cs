using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;

namespace UnityEngine.Splines
{
    public enum SliceDirection
    {
        Forward = 0,
        Backward = 1
    }

    [Serializable]
    public struct SplineRange : IEnumerable<int>
    {
        [SerializeField]
        private int m_Start;

        [SerializeField]
        private int m_Count;

        [SerializeField]
        private SliceDirection m_Direction;

        public int Start
        {
            get => m_Start;
            set => m_Start = value;
        }

        public int End => m_Count <= 0 ? m_Start : this[m_Count - 1];

        public int Count
        {
            get => m_Count;
            set => m_Count = math.max(0, value);
        }

        public SliceDirection Direction
        {
            get => m_Direction;
            set => m_Direction = value;
        }

        public int this[int index] => m_Direction == SliceDirection.Backward ? m_Start - index : m_Start + index;

        public SplineRange(int start, int count)
            : this(start, count, count < 0 ? SliceDirection.Backward : SliceDirection.Forward)
        {
        }

        public SplineRange(int start, int count, SliceDirection direction)
        {
            m_Start = start;
            m_Count = math.abs(count);
            m_Direction = direction;
        }

        public IEnumerator<int> GetEnumerator()
        {
            return new SplineRangeEnumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public override string ToString()
        {
            return m_Direction == SliceDirection.Forward
                ? $"[{Start}..{End}]"
                : $"[{End}..{Start}]";
        }

        public struct SplineRangeEnumerator : IEnumerator<int>
        {
            private int m_Index;
            private readonly int m_Total;
            private readonly bool m_Reverse;
            private readonly int m_Start;

            public SplineRangeEnumerator(SplineRange range)
            {
                m_Index = -1;
                m_Total = range.Count;
                m_Reverse = range.Direction == SliceDirection.Backward;
                m_Start = range.Start;
            }

            public int Current => m_Reverse ? m_Start - m_Index : m_Start + m_Index;

            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                return ++m_Index < m_Total;
            }

            public void Reset()
            {
                m_Index = -1;
            }

            public void Dispose()
            {
            }
        }
    }
}
