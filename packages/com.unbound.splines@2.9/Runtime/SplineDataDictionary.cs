using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.Splines
{
    [Serializable]
    internal class SplineDataKeyValuePair<T>
    {
        public string Key;
        public SplineData<T> Value;
    }

    [Serializable]
    internal class SplineDataDictionary<T> : IEnumerable<SplineDataKeyValuePair<T>>
    {
        [SerializeField]
        private List<SplineDataKeyValuePair<T>> m_Data = new List<SplineDataKeyValuePair<T>>();

        public IEnumerable<string> Keys
        {
            get
            {
                for (int i = 0; i < m_Data.Count; i++)
                    yield return m_Data[i].Key;
            }
        }

        public IEnumerable<SplineData<T>> Values
        {
            get
            {
                for (int i = 0; i < m_Data.Count; i++)
                    yield return m_Data[i].Value;
            }
        }

        public SplineData<T> this[string key]
        {
            get
            {
                if (TryGetValue(key, out var val))
                    return val;
                throw new KeyNotFoundException($"Key '{key}' not found in SplineDataDictionary.");
            }
            set
            {
                if (string.IsNullOrEmpty(key))
                    throw new ArgumentNullException(nameof(key));

                for (int i = 0; i < m_Data.Count; i++)
                {
                    if (m_Data[i].Key == key)
                    {
                        m_Data[i].Value = value;
                        return;
                    }
                }

                m_Data.Add(new SplineDataKeyValuePair<T> { Key = key, Value = value });
            }
        }

        public bool Contains(string key)
        {
            return TryGetValue(key, out _);
        }

        public bool TryGetValue(string key, out SplineData<T> value)
        {
            if (m_Data != null && key != null)
            {
                for (int i = 0; i < m_Data.Count; i++)
                {
                    if (m_Data[i].Key == key)
                    {
                        value = m_Data[i].Value;
                        return true;
                    }
                }
            }
            value = null;
            return false;
        }

        public SplineData<T> GetOrCreate(string key)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            if (TryGetValue(key, out var existing))
                return existing;

            var created = new SplineData<T>();
            m_Data.Add(new SplineDataKeyValuePair<T> { Key = key, Value = created });
            return created;
        }

        public bool Remove(string key)
        {
            if (m_Data == null || key == null)
                return false;

            for (int i = 0; i < m_Data.Count; i++)
            {
                if (m_Data[i].Key == key)
                {
                    m_Data.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public void Clear()
        {
            m_Data.Clear();
        }

        internal void NotifySplineModified(SplineModificationData data)
        {
            if (m_Data == null)
                return;
            for (int i = 0; i < m_Data.Count; i++)
            {
                var val = m_Data[i].Value;
                if (val != null)
                    ((ISplineModificationHandler)val).OnSplineModified(data);
            }
        }

        public IEnumerator<SplineDataKeyValuePair<T>> GetEnumerator() => m_Data.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
