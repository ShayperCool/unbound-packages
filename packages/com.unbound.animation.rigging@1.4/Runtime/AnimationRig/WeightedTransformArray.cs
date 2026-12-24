using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.Animations.Rigging
{
    [Serializable]
    public struct WeightedTransformArray : IList<WeightedTransform>, IList
    {
        public static readonly int k_MaxLength = 8;

        [SerializeField, NotKeyable] private int m_Length;
        [SerializeField] private WeightedTransform m_Item0;
        [SerializeField] private WeightedTransform m_Item1;
        [SerializeField] private WeightedTransform m_Item2;
        [SerializeField] private WeightedTransform m_Item3;
        [SerializeField] private WeightedTransform m_Item4;
        [SerializeField] private WeightedTransform m_Item5;
        [SerializeField] private WeightedTransform m_Item6;
        [SerializeField] private WeightedTransform m_Item7;

        public WeightedTransformArray(int size)
        {
            m_Length = Mathf.Clamp(size, 0, k_MaxLength);
            m_Item0 = default;
            m_Item1 = default;
            m_Item2 = default;
            m_Item3 = default;
            m_Item4 = default;
            m_Item5 = default;
            m_Item6 = default;
            m_Item7 = default;
        }

        public int Count => m_Length;
        public bool IsFixedSize => false;
        public bool IsReadOnly => false;
        bool ICollection.IsSynchronized => false;
        object ICollection.SyncRoot => null;

        object IList.this[int index]
        {
            get => this[index];
            set => this[index] = (WeightedTransform)value;
        }

        public WeightedTransform this[int index]
        {
            get
            {
                if (index < 0 || index >= k_MaxLength)
                    throw new IndexOutOfRangeException($"Index {index} is out of range [0, {k_MaxLength - 1}].");

                switch (index)
                {
                    case 0: return m_Item0;
                    case 1: return m_Item1;
                    case 2: return m_Item2;
                    case 3: return m_Item3;
                    case 4: return m_Item4;
                    case 5: return m_Item5;
                    case 6: return m_Item6;
                    case 7: return m_Item7;
                    default: throw new IndexOutOfRangeException();
                }
            }
            set
            {
                if (index < 0 || index >= k_MaxLength)
                    throw new IndexOutOfRangeException($"Index {index} is out of range [0, {k_MaxLength - 1}].");

                switch (index)
                {
                    case 0: m_Item0 = value; break;
                    case 1: m_Item1 = value; break;
                    case 2: m_Item2 = value; break;
                    case 3: m_Item3 = value; break;
                    case 4: m_Item4 = value; break;
                    case 5: m_Item5 = value; break;
                    case 6: m_Item6 = value; break;
                    case 7: m_Item7 = value; break;
                }
            }
        }

        public Transform GetTransform(int index)
        {
            return this[index].transform;
        }

        public void SetTransform(int index, Transform transform)
        {
            var item = this[index];
            item.transform = transform;
            this[index] = item;
        }

        public float GetWeight(int index)
        {
            return this[index].weight;
        }

        public void SetWeight(int index, float weight)
        {
            var item = this[index];
            item.weight = weight;
            this[index] = item;
        }

        public void Add(WeightedTransform value)
        {
            if (m_Length >= k_MaxLength)
                throw new ArgumentException($"WeightedTransformArray cannot hold more than {k_MaxLength} elements.");

            this[m_Length] = value;
            m_Length++;
        }

        int IList.Add(object value)
        {
            Add((WeightedTransform)value);
            return m_Length - 1;
        }

        public void Clear()
        {
            m_Length = 0;
            m_Item0 = default;
            m_Item1 = default;
            m_Item2 = default;
            m_Item3 = default;
            m_Item4 = default;
            m_Item5 = default;
            m_Item6 = default;
            m_Item7 = default;
        }

        public bool Contains(WeightedTransform value)
        {
            return IndexOf(value) >= 0;
        }

        bool IList.Contains(object value)
        {
            return value is WeightedTransform wt && Contains(wt);
        }

        public int IndexOf(WeightedTransform value)
        {
            for (int i = 0; i < m_Length; i++)
            {
                if (this[i].Equals(value))
                    return i;
            }
            return -1;
        }

        int IList.IndexOf(object value)
        {
            return value is WeightedTransform wt ? IndexOf(wt) : -1;
        }

        public void Insert(int index, WeightedTransform value)
        {
            if (m_Length >= k_MaxLength)
                throw new ArgumentException($"WeightedTransformArray cannot hold more than {k_MaxLength} elements.");
            if (index < 0 || index > m_Length)
                throw new IndexOutOfRangeException($"Insert index {index} is out of range [0, {m_Length}].");

            for (int i = m_Length; i > index; i--)
                this[i] = this[i - 1];

            this[index] = value;
            m_Length++;
        }

        void IList.Insert(int index, object value)
        {
            Insert(index, (WeightedTransform)value);
        }

        public bool Remove(WeightedTransform value)
        {
            int idx = IndexOf(value);
            if (idx < 0)
                return false;

            RemoveAt(idx);
            return true;
        }

        void IList.Remove(object value)
        {
            if (value is WeightedTransform wt)
                Remove(wt);
        }

        public void RemoveAt(int index)
        {
            if (index < 0 || index >= m_Length)
                throw new IndexOutOfRangeException($"RemoveAt index {index} is out of range [0, {m_Length - 1}].");

            for (int i = index; i < m_Length - 1; i++)
                this[i] = this[i + 1];

            m_Length--;
            this[m_Length] = default;
        }

        public void CopyTo(WeightedTransform[] array, int arrayIndex)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));
            if (arrayIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            if (array.Length - arrayIndex < m_Length)
                throw new ArgumentException("Destination array is not long enough.");

            for (int i = 0; i < m_Length; i++)
                array[arrayIndex + i] = this[i];
        }

        void ICollection.CopyTo(Array array, int arrayIndex)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));
            if (arrayIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            if (array.Length - arrayIndex < m_Length)
                throw new ArgumentException("Destination array is not long enough.");

            for (int i = 0; i < m_Length; i++)
                array.SetValue(this[i], arrayIndex + i);
        }

        public static void OnValidate(ref WeightedTransformArray array, float min = 0f, float max = 1f)
        {
            for (int i = 0; i < k_MaxLength; i++)
            {
                float w = array.GetWeight(i);
                array.SetWeight(i, Mathf.Clamp(w, min, max));
            }
        }

        public IEnumerator<WeightedTransform> GetEnumerator()
        {
            return new Enumerator(this);
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return new Enumerator(this);
        }

        [Serializable]
        private struct Enumerator : IEnumerator<WeightedTransform>
        {
            private WeightedTransformArray m_Array;
            private int m_Index;

            public Enumerator(WeightedTransformArray array)
            {
                m_Array = array;
                m_Index = -1;
            }

            public WeightedTransform Current => m_Array[m_Index];
            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                m_Index++;
                return m_Index < m_Array.Count;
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
