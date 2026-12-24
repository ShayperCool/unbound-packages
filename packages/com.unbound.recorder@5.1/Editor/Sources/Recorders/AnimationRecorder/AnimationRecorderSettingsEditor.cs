// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomEditor(typeof(AnimationRecorderSettings))]
    internal class AnimationRecorderSettingsEditor : RecorderEditor
    {
        private SerializedProperty m_AnimationInputSettings;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (serializedObject != null)
                m_AnimationInputSettings = serializedObject.FindProperty("m_AnimationInputSettings");
        }

        protected override void ExtraOptionsGUI()
        {
            if (m_AnimationInputSettings != null)
                EditorGUILayout.PropertyField(m_AnimationInputSettings, new GUIContent("Animation Input"), true);
        }
    }
}
