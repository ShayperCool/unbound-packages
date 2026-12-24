// Clean-room Unbound Input System implementation.
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;

namespace UnityEngine.InputSystem
{
    public unsafe partial struct InputControlList<TControl> : IList<TControl>, IReadOnlyList<TControl>, IDisposable
        where TControl : InputControl
    {
        private TControl[] m_Array;
        private int m_Count;

        public int Count => m_Count;
        public bool IsReadOnly => false;

        public int Capacity
        {
            get => m_Array?.Length ?? 0;
            set
            {
                if (value < m_Count)
                    throw new ArgumentOutOfRangeException(nameof(value));
                if (value == 0)
                {
                    m_Array = null;
                    return;
                }
                if (m_Array == null)
                    m_Array = new TControl[value];
                else if (m_Array.Length != value)
                    Array.Resize(ref m_Array, value);
            }
        }

        public TControl this[int index]
        {
            get
            {
                if ((uint)index >= (uint)m_Count)
                    throw new ArgumentOutOfRangeException(nameof(index));
                return m_Array[index];
            }
            set
            {
                if ((uint)index >= (uint)m_Count)
                    throw new ArgumentOutOfRangeException(nameof(index));
                m_Array[index] = value;
            }
        }

        public InputControlList(Allocator allocator, int initialCapacity = 0)
        {
            m_Array = initialCapacity > 0 ? new TControl[initialCapacity] : null;
            m_Count = 0;
        }

        public InputControlList(IEnumerable<TControl> values, Allocator allocator = Allocator.Persistent)
        {
            m_Array = null;
            m_Count = 0;
            if (values != null)
            {
                foreach (var v in values)
                    Add(v);
            }
        }

        public InputControlList(params TControl[] values)
        {
            if (values != null && values.Length > 0)
            {
                m_Array = new TControl[values.Length];
                Array.Copy(values, m_Array, values.Length);
                m_Count = values.Length;
            }
            else
            {
                m_Array = null;
                m_Count = 0;
            }
        }

        public void Resize(int size)
        {
            if (size < 0) throw new ArgumentOutOfRangeException(nameof(size));
            if (size > Capacity) Capacity = Math.Max(size, Math.Max(4, Capacity * 2));
            m_Count = size;
        }

        public void Add(TControl item)
        {
            if (m_Array == null || m_Count >= m_Array.Length)
                Capacity = Math.Max(4, (m_Array?.Length ?? 0) * 2);
            m_Array[m_Count++] = item;
        }

        public void AddSlice<TList>(TList list, int count = -1, int destinationIndex = -1, int sourceIndex = 0)
            where TList : IReadOnlyList<TControl>
        {
            if (list == null) return;
            int n = count < 0 ? list.Count - sourceIndex : count;
            for (int i = 0; i < n; i++)
            {
                var item = list[sourceIndex + i];
                if (destinationIndex >= 0 && destinationIndex + i < m_Count)
                    m_Array[destinationIndex + i] = item;
                else
                    Add(item);
            }
        }

        public void AddRange(IEnumerable<TControl> list, int count = -1, int destinationIndex = -1)
        {
            if (list == null) return;
            int added = 0;
            foreach (var item in list)
            {
                if (count >= 0 && added >= count) break;
                if (destinationIndex >= 0 && destinationIndex + added < m_Count)
                    m_Array[destinationIndex + added] = item;
                else
                    Add(item);
                added++;
            }
        }

        public bool Remove(TControl item)
        {
            int idx = IndexOf(item);
            if (idx < 0) return false;
            RemoveAt(idx);
            return true;
        }

        public void RemoveAt(int index)
        {
            if ((uint)index >= (uint)m_Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            for (int i = index; i < m_Count - 1; i++)
                m_Array[i] = m_Array[i + 1];
            m_Array[--m_Count] = null;
        }

        public void CopyTo(TControl[] array, int arrayIndex)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (m_Count > 0 && m_Array != null)
                Array.Copy(m_Array, 0, array, arrayIndex, m_Count);
        }

        public int IndexOf(TControl item) => IndexOf(item, 0, -1);

        public int IndexOf(TControl item, int startIndex, int count = -1)
        {
            if (m_Array == null || m_Count == 0) return -1;
            int end = count < 0 ? m_Count : Math.Min(m_Count, startIndex + count);
            for (int i = startIndex; i < end; i++)
            {
                if (ReferenceEquals(m_Array[i], item))
                    return i;
            }
            return -1;
        }

        public void Insert(int index, TControl item)
        {
            if (index < 0 || index > m_Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (m_Array == null || m_Count >= m_Array.Length)
                Capacity = Math.Max(4, (m_Array?.Length ?? 0) * 2);
            for (int i = m_Count; i > index; i--)
                m_Array[i] = m_Array[i - 1];
            m_Array[index] = item;
            m_Count++;
        }

        public void Clear()
        {
            if (m_Array != null && m_Count > 0)
                Array.Clear(m_Array, 0, m_Count);
            m_Count = 0;
        }

        public bool Contains(TControl item) => IndexOf(item) >= 0;
        public bool Contains(TControl item, int startIndex, int count = -1) => IndexOf(item, startIndex, count) >= 0;

        public void SwapElements(int index1, int index2)
        {
            if ((uint)index1 >= (uint)m_Count || (uint)index2 >= (uint)m_Count)
                throw new ArgumentOutOfRangeException();
            var tmp = m_Array[index1];
            m_Array[index1] = m_Array[index2];
            m_Array[index2] = tmp;
        }

        public void Sort<TCompare>(int startIndex, int count, TCompare comparer) where TCompare : IComparer<TControl>
        {
            if (m_Array != null && count > 1)
                Array.Sort(m_Array, startIndex, count, comparer);
        }

        public TControl[] ToArray(bool dispose = false)
        {
            var result = m_Count == 0 ? Array.Empty<TControl>() : new TControl[m_Count];
            if (m_Count > 0 && m_Array != null)
                Array.Copy(m_Array, result, m_Count);
            if (dispose)
                Dispose();
            return result;
        }

        public void Dispose()
        {
            m_Array = null;
            m_Count = 0;
        }

        public IEnumerator<TControl> GetEnumerator()
        {
            for (int i = 0; i < m_Count; i++)
                yield return m_Array[i];
        }

        IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => $"InputControlList<{typeof(TControl).Name}>[{m_Count}]";
    }
}
