// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Unity.Android.Logcat
{
    [Serializable]
    internal class ReordableListItem
    {
        [SerializeField]
        internal string Name;

        [SerializeField]
        internal bool Enabled;
    }

    internal class AndroidLogcatReordableList
    {
        protected readonly List<ReordableListItem> m_Items;
        protected readonly string m_HeaderTitle;
        protected readonly ReorderableList m_ReorderableList;
        protected readonly Action m_OnChanged;

        internal AndroidLogcatReordableList(
            List<ReordableListItem> items,
            string headerTitle,
            Action onChanged = null)
        {
            m_Items = items ?? new List<ReordableListItem>();
            m_HeaderTitle = headerTitle ?? string.Empty;
            m_OnChanged = onChanged;

            m_ReorderableList = new ReorderableList(m_Items, typeof(ReordableListItem), draggable: true, displayHeader: true, displayAddButton: true, displayRemoveButton: true)
            {
                drawHeaderCallback = DrawHeader,
                drawElementCallback = DrawElement,
                onAddCallback = OnAdd,
                onRemoveCallback = OnRemove,
                onReorderCallback = _ => m_OnChanged?.Invoke()
            };
        }

        internal void OnGUI()
        {
            m_ReorderableList.DoLayoutList();
        }

        protected virtual void DrawHeader(Rect rect)
        {
            EditorGUI.LabelField(rect, m_HeaderTitle);
        }

        protected virtual void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
        {
            if (index < 0 || index >= m_Items.Count)
                return;

            var item = m_Items[index];
            float y = rect.y + 2f;
            float height = EditorGUIUtility.singleLineHeight;

            var toggleRect = new Rect(rect.x, y, 20f, height);
            var textRect = new Rect(rect.x + 24f, y, Mathf.Max(40f, rect.width - 24f), height);

            EditorGUI.BeginChangeCheck();
            item.Enabled = EditorGUI.Toggle(toggleRect, item.Enabled);
            item.Name = EditorGUI.TextField(textRect, item.Name ?? string.Empty);
            if (EditorGUI.EndChangeCheck())
                m_OnChanged?.Invoke();
        }

        protected virtual void OnAdd(ReorderableList list)
        {
            m_Items.Add(new ReordableListItem { Name = string.Empty, Enabled = true });
            m_OnChanged?.Invoke();
        }

        protected virtual void OnRemove(ReorderableList list)
        {
            if (list.index >= 0 && list.index < m_Items.Count)
            {
                m_Items.RemoveAt(list.index);
                m_OnChanged?.Invoke();
            }
        }
    }
}
