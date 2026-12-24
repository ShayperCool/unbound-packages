// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatStatusBar
    {
        internal bool Connected { get; set; }
        internal string Message { get; set; } = string.Empty;

        internal void OnGUI(int displayedCount, int cachedCount)
        {
            GUILayout.BeginHorizontal(AndroidLogcatStyles.StatusBarStyle);

            var statusColor = Connected ? new Color(0.35f, 0.85f, 0.45f, 1f) : new Color(0.85f, 0.35f, 0.35f, 1f);
            var prev = GUI.color;
            GUI.color = statusColor;
            GUILayout.Label(Connected ? "● Connected" : "● Disconnected", EditorStyles.miniLabel, GUILayout.Width(95f));
            GUI.color = prev;

            GUILayout.Label(Message ?? string.Empty, EditorStyles.miniLabel, GUILayout.ExpandWidth(true));

            GUILayout.Label($"Displayed: {displayedCount} / Cached: {cachedCount}", EditorStyles.miniLabel, GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();
        }
    }
}
