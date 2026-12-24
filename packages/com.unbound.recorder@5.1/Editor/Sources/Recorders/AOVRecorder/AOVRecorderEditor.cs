// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomEditor(typeof(AOVRecorderSettings))]
    internal class AOVRecorderEditor : RecorderEditor
    {
        private SerializedProperty m_OutputFormat;
        private SerializedProperty m_AOVMultiSelection;
        private SerializedProperty m_EXRCompression;
        private SerializedProperty m_EXRCompressionLevel;
        private SerializedProperty m_IsMultiPartEXR;
        private SerializedProperty m_ColorSpace;
        private SerializedProperty m_AOVImageInputSelector;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (serializedObject == null)
                return;
            m_OutputFormat = serializedObject.FindProperty("m_OutputFormat");
            m_AOVMultiSelection = serializedObject.FindProperty("m_AOVMultiSelection");
            m_EXRCompression = serializedObject.FindProperty("m_EXRCompression");
            m_EXRCompressionLevel = serializedObject.FindProperty("m_EXRCompressionLevel");
            m_IsMultiPartEXR = serializedObject.FindProperty("m_IsMultiPartEXR");
            m_ColorSpace = serializedObject.FindProperty("m_ColorSpace");
            m_AOVImageInputSelector = serializedObject.FindProperty("m_AOVImageInputSelector");
        }

        protected override void ImageRenderOptionsGUI()
        {
            if (m_AOVImageInputSelector != null)
                EditorGUILayout.PropertyField(m_AOVImageInputSelector, new GUIContent("Capture"), true);
            if (m_AOVMultiSelection != null)
                EditorGUILayout.PropertyField(m_AOVMultiSelection, new GUIContent("AOVs To Capture"), true);
        }

        protected override void FileTypeAndFormatGUI()
        {
            if (m_OutputFormat != null)
                EditorGUILayout.PropertyField(m_OutputFormat, new GUIContent("Format"));

            var settings = target as AOVRecorderSettings;
            if (settings != null && settings.OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.EXR)
            {
                if (m_EXRCompression != null)
                    EditorGUILayout.PropertyField(m_EXRCompression, new GUIContent("EXR Compression"));
                if (m_EXRCompressionLevel != null)
                    EditorGUILayout.PropertyField(m_EXRCompressionLevel, new GUIContent("Compression Level"));
                if (m_IsMultiPartEXR != null)
                    EditorGUILayout.PropertyField(m_IsMultiPartEXR, new GUIContent("Multi-Part EXR"));
                if (m_ColorSpace != null)
                    EditorGUILayout.PropertyField(m_ColorSpace, new GUIContent("Color Space"));
            }
        }
    }
}
