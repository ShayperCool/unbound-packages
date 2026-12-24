// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal readonly struct RecorderPreferencesWindowGUIScope : IDisposable
    {
        private readonly float m_PrevLabelWidth;

        public RecorderPreferencesWindowGUIScope(float labelWidth = 220.0f)
        {
            m_PrevLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = labelWidth;
            EditorGUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 8, 8) });
        }

        public void Dispose()
        {
            EditorGUILayout.EndVertical();
            EditorGUIUtility.labelWidth = m_PrevLabelWidth;
        }
    }
}
