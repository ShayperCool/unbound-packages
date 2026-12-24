// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomEditor(typeof(ImageRecorderSettings))]
    internal class ImageRecorderEditor : RecorderEditor
    {
        private SerializedProperty m_OutputFormat;
        private SerializedProperty m_CaptureAlpha;
        private SerializedProperty m_JpegQuality;
        private SerializedProperty m_EXRCompression;
        private SerializedProperty m_ColorSpace;
        private SerializedProperty m_ImageInputSelector;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (serializedObject == null)
                return;
            m_OutputFormat = serializedObject.FindProperty("outputFormat");
            m_CaptureAlpha = serializedObject.FindProperty("captureAlpha");
            m_JpegQuality = serializedObject.FindProperty("m_JpegQuality");
            m_EXRCompression = serializedObject.FindProperty("m_EXRCompression");
            m_ColorSpace = serializedObject.FindProperty("m_ColorSpace");
            m_ImageInputSelector = serializedObject.FindProperty("m_ImageInputSelector");
        }

        protected override void ImageRenderOptionsGUI()
        {
            if (m_ImageInputSelector != null)
                EditorGUILayout.PropertyField(m_ImageInputSelector, new GUIContent("Capture"), true);
        }

        protected override void FileTypeAndFormatGUI()
        {
            if (m_OutputFormat != null)
                EditorGUILayout.PropertyField(m_OutputFormat, new GUIContent("Media File Format"));

            var settings = target as ImageRecorderSettings;
            if (settings == null)
                return;

            if (settings.OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.JPEG && m_JpegQuality != null)
                EditorGUILayout.IntSlider(m_JpegQuality, 1, 100, new GUIContent("Quality"));
            else if (settings.OutputFormat == ImageRecorderSettings.ImageRecorderOutputFormat.EXR)
            {
                if (m_EXRCompression != null)
                    EditorGUILayout.PropertyField(m_EXRCompression, new GUIContent("Compression"));
                if (m_ColorSpace != null)
                    EditorGUILayout.PropertyField(m_ColorSpace, new GUIContent("Color Space"));
            }

            if (m_CaptureAlpha != null && settings.OutputFormat != ImageRecorderSettings.ImageRecorderOutputFormat.JPEG)
                EditorGUILayout.PropertyField(m_CaptureAlpha, new GUIContent("Include Alpha"));
        }
    }
}
