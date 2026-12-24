// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomEditor(typeof(RecorderControllerSettings))]
    internal class RecorderSettingsPrefsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_RecordMode"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_FrameRatePlayback"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_FrameRateType"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_CustomFrameRateValue"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_CapFrameRate"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_ExitPlayMode"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}
