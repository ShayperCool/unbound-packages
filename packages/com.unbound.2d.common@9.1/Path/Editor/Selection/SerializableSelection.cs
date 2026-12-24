using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    [Serializable]
    internal abstract class SerializableSelection<T> : ISelection<T>, ISerializationCallbackReceiver
    {
        private readonly HashSet<T> m_Selection = new HashSet<T>();
        private readonly HashSet<T> m_TemporalSelection = new HashSet<T>();
        private bool m_SelectionInProgress;
        private T m_ActiveElement;

        [SerializeField]
        private T[] m_Keys = Array.Empty<T>();

        protected SerializableSelection()
        {
            m_ActiveElement = GetInvalidElement();
        }

        protected abstract T GetInvalidElement();

        public int Count
        {
            get
            {
                if (m_TemporalSelection.Count == 0)
                    return m_Selection.Count;
                if (m_Selection.Count == 0)
                    return m_TemporalSelection.Count;

                int count = m_Selection.Count;
                foreach (T item in m_TemporalSelection)
                {
                    if (!m_Selection.Contains(item))
                        count++;
                }
                return count;
            }
        }

        public T activeElement
        {
            get => m_ActiveElement;
            set
            {
                m_ActiveElement = value;
                if (!EqualityComparer<T>.Default.Equals(value, GetInvalidElement()))
                    Select(value, true);
            }
        }

        public T[] elements
        {
            get
            {
                var set = new HashSet<T>(m_Selection);
                set.UnionWith(m_TemporalSelection);
                var result = new T[set.Count];
                set.CopyTo(result);
                return result;
            }
            set
            {
                Clear();
                if (value == null) return;
                for (int i = 0; i < value.Length; i++)
                    m_Selection.Add(value[i]);
                if (value.Length > 0)
                    m_ActiveElement = value[value.Length - 1];
            }
        }

        public void Clear()
        {
            m_Selection.Clear();
            m_TemporalSelection.Clear();
            m_ActiveElement = GetInvalidElement();
        }

        public void BeginSelection()
        {
            m_SelectionInProgress = true;
            m_TemporalSelection.Clear();
        }

        public void EndSelection(bool select)
        {
            m_SelectionInProgress = false;
            if (select)
            {
                m_Selection.UnionWith(m_TemporalSelection);
            }
            else
            {
                m_Selection.ExceptWith(m_TemporalSelection);
                if (!m_Selection.Contains(m_ActiveElement))
                    m_ActiveElement = GetInvalidElement();
            }
            m_TemporalSelection.Clear();
        }

        public bool Select(T element, bool select)
        {
            bool changed;
            if (m_SelectionInProgress)
            {
                changed = select ? m_TemporalSelection.Add(element) : m_TemporalSelection.Remove(element);
            }
            else
            {
                changed = select ? m_Selection.Add(element) : m_Selection.Remove(element);
            }

            if (select && changed)
            {
                m_ActiveElement = element;
            }
            else if (!select && EqualityComparer<T>.Default.Equals(m_ActiveElement, element) && !Contains(element))
            {
                m_ActiveElement = GetInvalidElement();
            }
            return changed;
        }

        public bool Contains(T element)
        {
            return m_Selection.Contains(element) || m_TemporalSelection.Contains(element);
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            m_Keys = new T[m_Selection.Count];
            m_Selection.CopyTo(m_Keys);
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            m_Selection.Clear();
            m_TemporalSelection.Clear();
            m_ActiveElement = GetInvalidElement();
            if (m_Keys != null)
            {
                for (int i = 0; i < m_Keys.Length; i++)
                    m_Selection.Add(m_Keys[i]);
                if (m_Keys.Length > 0)
                    m_ActiveElement = m_Keys[m_Keys.Length - 1];
            }
        }
    }
}
