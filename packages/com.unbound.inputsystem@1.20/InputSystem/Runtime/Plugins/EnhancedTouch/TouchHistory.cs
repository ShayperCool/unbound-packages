// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.InputSystem.EnhancedTouch
{
    public unsafe partial struct TouchHistory : IReadOnlyList<Touch>
    {
        private readonly Finger m_Finger;
        private readonly int m_Count;

        internal TouchHistory(Finger finger, int count)
        {
            m_Finger = finger;
            m_Count = count;
        }

        public int Count => m_Count;

        public Touch this[int index]
        {
            get
            {
                if (m_Finger == null || index < 0 || index >= m_Count)
                    throw new ArgumentOutOfRangeException(nameof(index));
                return m_Finger.GetHistoryRecord(index);
            }
        }

        public IEnumerator<Touch> GetEnumerator()
        {
            return new Enumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private struct Enumerator : IEnumerator<Touch>
        {
            private readonly TouchHistory m_History;
            private int m_Index;

            public Enumerator(TouchHistory history)
            {
                m_History = history;
                m_Index = -1;
            }

            public Touch Current => m_History[m_Index];
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++m_Index < m_History.Count;
            public void Reset() => m_Index = -1;
            public void Dispose() { }
        }
    }
}
