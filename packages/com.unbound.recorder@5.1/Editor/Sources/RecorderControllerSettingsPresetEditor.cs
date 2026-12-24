// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomEditor(typeof(RecorderControllerSettingsPreset))]
    internal class RecorderControllerSettingsPresetEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var preset = target as RecorderControllerSettingsPreset;
            if (preset == null)
                return;

            EditorGUILayout.LabelField("Recorder Settings Preset", EditorStyles.boldLabel);
            if (GUILayout.Button("Apply To Global Recorder Settings"))
            {
                var global = RecorderControllerSettings.GetGlobalSettings();
                preset.ApplyTo(global);
                global.Save();
            }

            EditorGUI.BeginDisabledGroup(true);
            DrawDefaultInspector();
            EditorGUI.EndDisabledGroup();
        }
    }
}
