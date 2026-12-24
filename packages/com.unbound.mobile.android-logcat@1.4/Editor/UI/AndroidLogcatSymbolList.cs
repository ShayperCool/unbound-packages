// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatSymbolList : AndroidLogcatReordableList
    {
        internal AndroidLogcatSymbolList(List<ReordableListItem> symbolPaths, Action onChanged = null)
            : base(symbolPaths, "Symbol Paths", onChanged)
        {
        }

        protected override void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
        {
            if (index < 0 || index >= m_Items.Count)
                return;

            var item = m_Items[index];
            float y = rect.y + 2f;
            float height = EditorGUIUtility.singleLineHeight;
            const float browseWidth = 28f;

            var toggleRect = new Rect(rect.x, y, 20f, height);
            var textRect = new Rect(rect.x + 24f, y, Mathf.Max(40f, rect.width - 28f - browseWidth), height);
            var browseRect = new Rect(rect.xMax - browseWidth, y, browseWidth, height);

            EditorGUI.BeginChangeCheck();
            item.Enabled = EditorGUI.Toggle(toggleRect, item.Enabled);
            item.Name = EditorGUI.TextField(textRect, item.Name ?? string.Empty);
            if (EditorGUI.EndChangeCheck())
                m_OnChanged?.Invoke();

            if (GUI.Button(browseRect, "...", EditorStyles.miniButton))
            {
                var startDir = !string.IsNullOrEmpty(item.Name) && Directory.Exists(item.Name) ? item.Name : string.Empty;
                var picked = EditorUtility.OpenFolderPanel("Select Android Symbol Directory", startDir, string.Empty);
                if (!string.IsNullOrEmpty(picked))
                {
                    item.Name = picked;
                    m_OnChanged?.Invoke();
                }
            }
        }

        protected override void OnAdd(ReorderableList list)
        {
            var picked = EditorUtility.OpenFolderPanel("Add Android Symbol Directory", string.Empty, string.Empty);
            if (!string.IsNullOrEmpty(picked))
            {
                m_Items.Add(new ReordableListItem { Name = picked, Enabled = true });
                m_OnChanged?.Invoke();
            }
            else
            {
                m_Items.Add(new ReordableListItem { Name = string.Empty, Enabled = true });
                m_OnChanged?.Invoke();
            }
        }
    }
}
