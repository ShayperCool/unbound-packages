// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatProjectSettingsProvider : SettingsProvider
    {
        private const string kProjectSettingsPath = "Project/Analysis/Android Logcat Settings";

        private AndroidLogcatSymbolList m_SymbolList;

        private AndroidLogcatProjectSettingsProvider(string path, SettingsScope scope)
            : base(path, scope)
        {
            keywords = new[] { "Android", "Logcat", "Symbols", "Stacktrace" };
        }

        [SettingsProvider]
        internal static SettingsProvider CreateAndroidLogcatProjectSettingsProvider()
        {
            if (!AndroidBridge.AndroidExtensionsInstalled)
                return null;

            return new AndroidLogcatProjectSettingsProvider(kProjectSettingsPath, SettingsScope.Project);
        }

        public override void OnGUI(string searchContext)
        {
            var runtime = AndroidLogcatManager.instance.Runtime;
            if (runtime == null || !runtime.IsInitialized)
            {
                EditorGUILayout.HelpBox("Android Logcat runtime is not initialized.", MessageType.Info);
                return;
            }

            if (m_SymbolList == null)
                m_SymbolList = new AndroidLogcatSymbolList(runtime.UserSettings.SymbolPaths);

            GUILayout.Label("Android Logcat Project Settings", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Configure directories containing unstripped .so / .sym.so / .so.dbg native symbol files for Stacktrace Utility resolution.",
                MessageType.Info);

            m_SymbolList.OnGUI();
        }
    }
}
