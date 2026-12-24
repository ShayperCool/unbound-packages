// Copyright (c) 2026 Unbound Contributors
// SPDX-License-Identifier: MIT

using System;
using Unity.PerformanceTesting.Data;
using UnityEngine;

namespace Unity.PerformanceTesting
{
    internal static class ResourcesLoader
    {
        internal const string RunPlayerPrefsKey = "PT_Run";
        internal const string SettingsPlayerPrefsKey = "PT_Settings";
        internal const string RunResourceName = "PerformanceTestRunInfo";
        internal const string SettingsResourceName = "PerformanceTestRunSettings";

        public static Run LoadRun()
        {
            string json = LoadJson(RunPlayerPrefsKey, RunResourceName);
            if (string.IsNullOrEmpty(json))
                return null;

            try
            {
                return JsonUtility.FromJson<Run>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to deserialize PerformanceTest Run metadata: {ex.Message}");
                return null;
            }
        }

        public static RunSettings LoadRunSettings()
        {
            string json = LoadJson(SettingsPlayerPrefsKey, SettingsResourceName);
            if (string.IsNullOrEmpty(json))
                return new RunSettings();

            try
            {
                return JsonUtility.FromJson<RunSettings>(json) ?? new RunSettings();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to deserialize PerformanceTest RunSettings: {ex.Message}");
                return new RunSettings();
            }
        }

        private static string LoadJson(string prefsKey, string resourceName)
        {
#if UNITY_EDITOR
            if (PlayerPrefs.HasKey(prefsKey))
            {
                string val = PlayerPrefs.GetString(prefsKey, string.Empty);
                if (!string.IsNullOrEmpty(val))
                    return val;
            }
#endif
            var textAsset = Resources.Load<TextAsset>(resourceName);
            return textAsset != null ? textAsset.text : null;
        }
    }
}
