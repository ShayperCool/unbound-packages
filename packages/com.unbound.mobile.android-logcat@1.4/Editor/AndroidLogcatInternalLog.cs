// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatInternalLog : EditorWindow
    {
        private const int kMaxEntries = 10000;

        private static readonly AndroidLogcatFastListView s_ListView =
            new AndroidLogcatFastListView(() => EditorStyles.label, kMaxEntries);

        private static AndroidLogcatInternalLog s_Instance;

        internal static void ShowLog(bool immediate = false)
        {
            var window = GetWindow<AndroidLogcatInternalLog>("Internal Log", focus: true);
            s_Instance = window;
            if (immediate)
                window.Repaint();
        }

        internal static void Log(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;

            var timestamped = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
            s_ListView.AddEntry(timestamped);

            if (s_Instance != null && AndroidLogcatDispatcher.isMainThread)
                s_Instance.Repaint();
        }

        internal static void Log(string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format))
                return;

            var msg = (args != null && args.Length > 0) ? string.Format(format, args) : format;
            Log(msg);
        }

        internal static void Clear()
        {
            s_ListView.ClearEntries();
            if (s_Instance != null)
                s_Instance.Repaint();
        }

        private void OnEnable()
        {
            s_Instance = this;
        }

        private void OnDisable()
        {
            if (s_Instance == this)
                s_Instance = null;
        }

        private void OnGUI()
        {
            GUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(60f)))
                Clear();
            GUILayout.FlexibleSpace();
            GUILayout.Label($"Entries: {s_ListView.Count}", EditorStyles.miniLabel);
            GUILayout.EndHorizontal();

            var listRect = new Rect(0f, EditorStyles.toolbar.fixedHeight, position.width, Mathf.Max(0f, position.height - EditorStyles.toolbar.fixedHeight));
            s_ListView.OnGUI(listRect);
        }
    }
}
