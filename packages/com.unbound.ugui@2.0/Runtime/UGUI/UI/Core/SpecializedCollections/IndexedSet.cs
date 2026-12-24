// Clean-room Unbound UGUI IndexedSet (MIT License)
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.UI.Collections
{
    internal class IndexedSet<T> : IList<T>
    {
        private readonly List<T> m_List = new List<T>();
        private readonly Dictionary<T, int> m_Dictionary = new Dictionary<T, int>();

        public int Count => m_List.Count;
        public int Capacity => m_List.Capacity;
        public bool IsReadOnly => false;

        public T this[int index]
        {
            get => m_List[index];
            set
            {
                T old = m_List[index];
                m_Dictionary.Remove(old);
                m_List[index] = value;
                m_Dictionary[value] = index;
            }
        }

        public void Add(T item)
        {
            m_List.Add(item);
            m_Dictionary[item] = m_List.Count - 1;
        }

        public bool AddUnique(T item)
        {
            if (m_Dictionary.ContainsKey(item))
                return false;
            m_List.Add(item);
            m_Dictionary.Add(item, m_List.Count - 1);
            return true;
        }

        public bool Remove(T item)
        {
            if (!m_Dictionary.TryGetValue(item, out int index))
                return false;
            RemoveAt(index);
            return true;
        }

        public void RemoveAt(int index)
        {
            T item = m_List[index];
            m_Dictionary.Remove(item);
            int lastIndex = m_List.Count - 1;
            if (index != lastIndex)
            {
                T last = m_List[lastIndex];
                m_List[index] = last;
                m_Dictionary[last] = index;
            }
            m_List.RemoveAt(lastIndex);
        }

        public void Clear()
        {
            m_List.Clear();
            m_Dictionary.Clear();
        }

        public bool Contains(T item) => m_Dictionary.ContainsKey(item);
        public int IndexOf(T item) => m_Dictionary.TryGetValue(item, out int index) ? index : -1;
        public void CopyTo(T[] array, int arrayIndex) => m_List.CopyTo(array, arrayIndex);

        public void Insert(int index, T item)
        {
            throw new NotSupportedException("Random insertion is not supported by IndexedSet.");
        }

        public void RemoveAll(Predicate<T> match)
        {
            for (int i = m_List.Count - 1; i >= 0; i--)
            {
                if (match(m_List[i]))
                    RemoveAt(i);
            }
        }

        public void Sort(Comparison<T> sortLayoutFunction)
        {
            m_List.Sort(sortLayoutFunction);
            m_Dictionary.Clear();
            for (int i = 0; i < m_List.Count; i++)
                m_Dictionary[m_List[i]] = i;
        }

        public IEnumerator<T> GetEnumerator() => m_List.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
