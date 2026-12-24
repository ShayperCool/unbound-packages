// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    internal static class StatusBarHelper
    {
        public static void DrawStatusBar(string message, MessageType messageType = MessageType.None)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (messageType != MessageType.None)
            {
                string icon = messageType == MessageType.Error ? "console.erroricon.sml"
                    : messageType == MessageType.Warning ? "console.warnicon.sml"
                    : "console.infoicon.sml";
                GUILayout.Label(EditorGUIUtility.IconContent(icon), GUILayout.Width(18), GUILayout.Height(18));
            }
            GUILayout.Label(message ?? string.Empty, EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }
    }
}
