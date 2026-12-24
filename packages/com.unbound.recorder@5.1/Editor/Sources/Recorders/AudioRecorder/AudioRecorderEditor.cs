// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomEditor(typeof(AudioRecorderSettings))]
    internal class AudioRecorderEditor : RecorderEditor
    {
        private SerializedProperty m_AudioInputSettings;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (serializedObject != null)
                m_AudioInputSettings = serializedObject.FindProperty("m_AudioInputSettings");
        }

        protected override void ExtraOptionsGUI()
        {
            if (m_AudioInputSettings != null)
                EditorGUILayout.PropertyField(m_AudioInputSettings, new GUIContent("Audio Input"), true);
        }
    }
}
