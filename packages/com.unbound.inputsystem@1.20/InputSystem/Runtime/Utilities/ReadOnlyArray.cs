// Clean-room Unbound Input System implementation.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.InputSystem.Utilities
{
    public unsafe partial struct ReadOnlyArray<TValue> : IReadOnlyList<TValue>
    {
        internal readonly TValue[] m_Array;
        internal readonly int m_StartIndex;
        internal readonly int m_Length;

        public int Count => m_Length;

        public TValue this[int index]
        {
            get
            {
                if (m_Array == null || (uint)index >= (uint)m_Length)
                    throw new ArgumentOutOfRangeException(nameof(index));
                return m_Array[m_StartIndex + index];
            }
        }

        public ReadOnlyArray(TValue[] array)
        {
            m_Array = array;
            m_StartIndex = 0;
            m_Length = array?.Length ?? 0;
        }

        public ReadOnlyArray(TValue[] array, int index, int length)
        {
            if (array == null && length > 0)
                throw new ArgumentNullException(nameof(array));
            if (index < 0 || length < 0 || (array != null && index + length > array.Length))
                throw new ArgumentOutOfRangeException(nameof(length));
            m_Array = array;
            m_StartIndex = index;
            m_Length = length;
        }

        public TValue[] ToArray()
        {
            if (m_Length == 0 || m_Array == null)
                return Array.Empty<TValue>();
            var result = new TValue[m_Length];
            Array.Copy(m_Array, m_StartIndex, result, 0, m_Length);
            return result;
        }

        public int IndexOf(Predicate<TValue> predicate)
        {
            if (predicate == null)
                throw new ArgumentNullException(nameof(predicate));
            if (m_Array == null)
                return -1;
            for (int i = 0; i < m_Length; i++)
            {
                if (predicate(m_Array[m_StartIndex + i]))
                    return i;
            }
            return -1;
        }

        public Enumerator GetEnumerator() => new Enumerator(m_Array, m_StartIndex, m_Length);

        IEnumerator<TValue> System.Collections.Generic.IEnumerable<TValue>.GetEnumerator() => GetEnumerator();
        IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        public static implicit operator ReadOnlyArray<TValue>(TValue[] array) => new ReadOnlyArray<TValue>(array);

        public unsafe partial struct Enumerator : IEnumerator<TValue>
        {
            private readonly TValue[] m_Array;
            private readonly int m_IndexStart;
            private readonly int m_IndexEnd;
            private int m_Index;

            internal Enumerator(TValue[] array, int index, int length)
            {
                m_Array = array;
                m_IndexStart = index - 1;
                m_IndexEnd = index + length;
                m_Index = m_IndexStart;
            }

            public TValue Current
            {
                get
                {
                    if (m_Array == null || m_Index <= m_IndexStart || m_Index >= m_IndexEnd)
                        throw new InvalidOperationException("Enumerator is not positioned on a valid element.");
                    return m_Array[m_Index];
                }
            }

            object System.Collections.IEnumerator.Current => Current;

            public bool MoveNext()
            {
                if (m_Array == null)
                    return false;
                if (m_Index < m_IndexEnd)
                    m_Index++;
                return m_Index < m_IndexEnd;
            }

            public void Reset() => m_Index = m_IndexStart;

            public void Dispose() { }
        }
    }
}
