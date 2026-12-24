// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace UnityEditor.Recorder
{
    internal class VisualListItem<T> : VisualElement where T : VisualElement
    {
        private readonly List<T> m_Items = new List<T>();
        private T m_Selected;

        public event Action<T> OnSelectionChanged;

        public IReadOnlyList<T> Items => m_Items;
        public T Selected => m_Selected;

        public void AddItem(T item)
        {
            if (item == null || m_Items.Contains(item))
                return;
            m_Items.Add(item);
            Add(item);
        }

        public void RemoveItem(T item)
        {
            if (item == null || !m_Items.Remove(item))
                return;
            Remove(item);
            if (ReferenceEquals(m_Selected, item))
            {
                m_Selected = m_Items.Count > 0 ? m_Items[0] : null;
                OnSelectionChanged?.Invoke(m_Selected);
            }
        }

        public void Select(T item)
        {
            if (ReferenceEquals(m_Selected, item))
                return;
            m_Selected = item;
            OnSelectionChanged?.Invoke(m_Selected);
        }

        public void ClearItems()
        {
            m_Items.Clear();
            Clear();
            m_Selected = null;
        }
    }
}
