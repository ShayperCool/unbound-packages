// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Unity.PerformanceTesting.Editor.UIElements
{
    internal class ToolbarWithSearch
    {
        private readonly SearchField m_SearchField;

        public ToolbarWithSearch()
        {
            m_SearchField = new SearchField();
        }

        public string OnGUI(
            string currentSearch,
            bool hasNewData,
            bool hasResults,
            Action onRefresh,
            Action onClear,
            Action onExportCsv)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                string refreshLabel = hasNewData ? "Refresh (New Data available)" : "Refresh";
                if (GUILayout.Button(refreshLabel, EditorStyles.toolbarButton, GUILayout.ExpandWidth(false)))
                    onRefresh?.Invoke();

                using (new EditorGUI.DisabledScope(!hasResults))
                {
                    if (GUILayout.Button("Clear Results", EditorStyles.toolbarButton, GUILayout.ExpandWidth(false)))
                        onClear?.Invoke();

                    if (GUILayout.Button("Export CSV", EditorStyles.toolbarButton, GUILayout.ExpandWidth(false)))
                        onExportCsv?.Invoke();
                }

                GUILayout.FlexibleSpace();

                Rect searchRect = GUILayoutUtility.GetRect(180f, 320f, 18f, 18f, EditorStyles.toolbarSearchField);
                currentSearch = m_SearchField.OnToolbarGUI(searchRect, currentSearch ?? string.Empty);
            }

            return currentSearch;
        }
    }
}
