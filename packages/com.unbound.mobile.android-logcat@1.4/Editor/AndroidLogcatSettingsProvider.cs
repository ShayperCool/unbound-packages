// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using UnityEditor;
using UnityEngine;

namespace Unity.Android.Logcat
{
    internal class AndroidLogcatSettingsProvider : SettingsProvider
    {
        private const string kSettingsPath = "Preferences/Analysis/Android Logcat Settings";

        private AndroidLogcatReordableListWithReset m_RegexList;
        private AndroidLogcatReordableListWithReset m_ExtensionsList;

        private AndroidLogcatSettingsProvider(string path, SettingsScope scope)
            : base(path, scope)
        {
            keywords = new[] { "Android", "Logcat", "Memory", "Stacktrace", "Symbols", "Font", "Color" };
        }

        [SettingsProvider]
        internal static SettingsProvider CreateAndroidLogcatSettingsProvider()
        {
            if (!AndroidBridge.AndroidExtensionsInstalled)
                return null;

            return new AndroidLogcatSettingsProvider(kSettingsPath, SettingsScope.User);
        }

        public override void OnGUI(string searchContext)
        {
            var runtime = AndroidLogcatManager.instance.Runtime;
            if (runtime == null || !runtime.IsInitialized)
            {
                EditorGUILayout.HelpBox("Android Logcat runtime is not initialized.", MessageType.Info);
                return;
            }

            var settings = runtime.Settings;
            if (m_RegexList == null)
            {
                m_RegexList = new AndroidLogcatReordableListWithReset(
                    settings.StacktraceResolveRegex,
                    "Stacktrace Resolve Regular Expressions",
                    AndroidLogcatSettings.CreateDefaultRegexList,
                    () => AndroidLogcatSettings.Save(settings));
            }

            if (m_ExtensionsList == null)
            {
                m_ExtensionsList = new AndroidLogcatReordableListWithReset(
                    settings.SymbolExtensions,
                    "Symbol File Extensions",
                    AndroidLogcatSettings.CreateDefaultSymbolExtensions,
                    () => AndroidLogcatSettings.Save(settings));
            }

            EditorGUI.BeginChangeCheck();

            GUILayout.Label("General", EditorStyles.boldLabel);
            AndroidLogcatCallbacks.ShowDuringBuildRun = EditorGUILayout.Toggle("Show During Build & Run", AndroidLogcatCallbacks.ShowDuringBuildRun);
            settings.MaxCachedMessageCount = EditorGUILayout.IntField("Max Cached Message Count", settings.MaxCachedMessageCount);
            settings.MaxDisplayedMessageCount = EditorGUILayout.IntField("Max Displayed Message Count", settings.MaxDisplayedMessageCount);
            settings.MaxExitedPackagesToShow = EditorGUILayout.IntField("Max Exited Packages To Show", settings.MaxExitedPackagesToShow);
            settings.MemoryRequestIntervalMS = EditorGUILayout.IntField("Memory Request Interval (ms)", settings.MemoryRequestIntervalMS);

            EditorGUILayout.Space(6f);
            GUILayout.Label("Messages Appearance", EditorStyles.boldLabel);
            settings.MessageFont = (Font)EditorGUILayout.ObjectField("Message Font", settings.MessageFont, typeof(Font), allowSceneObjects: false);
            settings.MessageFontSize = EditorGUILayout.IntField("Message Font Size", settings.MessageFontSize);

            foreach (Priority p in Enum.GetValues(typeof(Priority)))
            {
                var current = settings.GetMessageColor(p);
                var next = EditorGUILayout.ColorField($"{p} Color", current);
                if (next != current)
                    settings.SetMessageColor(p, next);
            }

            EditorGUILayout.Space(6f);
            m_RegexList.OnGUI();
            EditorGUILayout.Space(4f);
            m_ExtensionsList.OnGUI();

            if (EditorGUI.EndChangeCheck())
                AndroidLogcatSettings.Save(settings);

            EditorGUILayout.Space(8f);
            if (GUILayout.Button("Reset To Defaults", GUILayout.Width(160f)))
            {
                settings.Reset();
                m_RegexList = null;
                m_ExtensionsList = null;
                AndroidLogcatSettings.Save(settings);
            }
        }
    }
}
