// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Recorder
{
    internal class RecorderPreferencesSettingsProvider : SettingsProvider
    {
        public RecorderPreferencesSettingsProvider(string path, SettingsScope scope)
            : base(path, scope)
        {
        }

        [SettingsProvider]
        public static SettingsProvider CreateRecorderPreferencesProvider()
        {
            return new RecorderPreferencesSettingsProvider("Preferences/Recorder", SettingsScope.User)
            {
                label = "Recorder",
                keywords = new HashSet<string>(new[] { "Recorder", "Verbose", "GameObject" })
            };
        }

        public override void OnGUI(string searchContext)
        {
            using (new RecorderPreferencesWindowGUIScope())
            {
                RecorderOptions.VerboseMode = EditorGUILayout.Toggle("Verbose Mode", RecorderOptions.VerboseMode);
                RecorderOptions.ShowRecorderGameObject = EditorGUILayout.Toggle("Show Recorder GameObject", RecorderOptions.ShowRecorderGameObject);
            }
        }
    }
}
