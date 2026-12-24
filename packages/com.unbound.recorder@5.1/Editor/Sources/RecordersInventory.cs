// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal class RecorderInfo
    {
        public Type settingsType;
        public Type recorderType;
        public string displayName;
        public string iconName;
        public bool isDeprecated;
    }

    internal static class RecordersInventory
    {
        private static Dictionary<Type, RecorderInfo> s_BySettingsType;

        private static void EnsureInitialized()
        {
            if (s_BySettingsType != null)
                return;

            s_BySettingsType = new Dictionary<Type, RecorderInfo>();
            var types = TypeCache.GetTypesWithAttribute<RecorderSettingsAttribute>();
            for (int i = 0; i < types.Count; i++)
            {
                var settingsType = types[i];
                if (settingsType == null || settingsType.IsAbstract || !typeof(RecorderSettings).IsAssignableFrom(settingsType))
                    continue;

                var attr = settingsType.GetCustomAttribute<RecorderSettingsAttribute>(false);
                if (attr == null || attr.recorderType == null)
                    continue;

                bool deprecated = settingsType.GetCustomAttribute<ObsoleteAttribute>(false) != null;
                s_BySettingsType[settingsType] = new RecorderInfo
                {
                    settingsType = settingsType,
                    recorderType = attr.recorderType,
                    displayName = attr.displayName ?? settingsType.Name,
                    iconName = attr.iconName,
                    isDeprecated = deprecated
                };
            }
        }

        public static IEnumerable<RecorderInfo> BuiltInRecorderInfos
        {
            get
            {
                EnsureInitialized();
                foreach (var info in s_BySettingsType.Values)
                {
                    if (!info.isDeprecated)
                        yield return info;
                }
            }
        }

        public static RecorderInfo GetRecorderInfo(Type settingsType)
        {
            if (settingsType == null)
                return null;
            EnsureInitialized();
            return s_BySettingsType.TryGetValue(settingsType, out var info) ? info : null;
        }

        public static Recorder CreateRecorder(RecorderSettings settings)
        {
            if (settings == null)
                return null;

            var info = GetRecorderInfo(settings.GetType());
            if (info == null || info.recorderType == null)
                return null;

            var recorder = ScriptableObject.CreateInstance(info.recorderType) as Recorder;
            if (recorder != null)
            {
                recorder.hideFlags = HideFlags.HideAndDontSave;
                recorder.SettingsBase = settings;
            }
            return recorder;
        }

        public static RecorderSettings CreateDefaultRecorderSettings(Type settingsType)
        {
            if (settingsType == null || !typeof(RecorderSettings).IsAssignableFrom(settingsType))
                return null;

            var info = GetRecorderInfo(settingsType);
            var settings = ScriptableObject.CreateInstance(settingsType) as RecorderSettings;
            if (settings != null && info != null)
                settings.name = info.displayName;
            return settings;
        }
    }
}
