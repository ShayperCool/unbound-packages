// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System;
using UnityEditor.Recorder.Encoder;
using UnityEngine;

namespace UnityEditor.Recorder
{
    [CustomEditor(typeof(MovieRecorderSettings))]
    internal class MovieRecorderEditor : RecorderEditor
    {
        private SerializedProperty m_ImageInputSelector;
        private SerializedProperty m_CaptureAlpha;
        private SerializedProperty m_CaptureAudio;
        private SerializedProperty m_EncoderSettings;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (serializedObject == null)
                return;
            m_ImageInputSelector = serializedObject.FindProperty("m_ImageInputSelector");
            m_CaptureAlpha = serializedObject.FindProperty("captureAlpha");
            m_CaptureAudio = serializedObject.FindProperty("captureAudio");
            m_EncoderSettings = serializedObject.FindProperty("encoderSettings");
        }

        protected override void ImageRenderOptionsGUI()
        {
            if (m_ImageInputSelector != null)
                EditorGUILayout.PropertyField(m_ImageInputSelector, new GUIContent("Capture"), true);
        }

        protected override void OnEncodingGui()
        {
            var settings = target as MovieRecorderSettings;
            if (settings == null)
                return;

            var encoderTypes = EncoderTypeUtilities.GetEncoderSettingsTypes();
            if (encoderTypes.Count > 0)
            {
                string[] labels = new string[encoderTypes.Count];
                int currentIdx = 0;
                Type currentType = settings.EncoderSettings?.GetType();
                for (int i = 0; i < encoderTypes.Count; i++)
                {
                    labels[i] = EncoderTypeUtilities.GetDisplayName(encoderTypes[i]);
                    if (encoderTypes[i] == currentType)
                        currentIdx = i;
                }

                int nextIdx = EditorGUILayout.Popup("Encoder", currentIdx, labels);
                if (nextIdx != currentIdx && nextIdx >= 0 && nextIdx < encoderTypes.Count)
                {
                    settings.EncoderSettings = Activator.CreateInstance(encoderTypes[nextIdx]) as IEncoderSettings;
                    EditorUtility.SetDirty(settings);
                    serializedObject.Update();
                }
            }

            if (m_EncoderSettings != null)
                EditorGUILayout.PropertyField(m_EncoderSettings, new GUIContent("Encoder Settings"), true);
        }

        protected override void ExtraOptionsGUI()
        {
            if (m_CaptureAlpha != null)
                EditorGUILayout.PropertyField(m_CaptureAlpha, new GUIContent("Include Alpha"));
            if (m_CaptureAudio != null)
                EditorGUILayout.PropertyField(m_CaptureAudio, new GUIContent("Include Audio"));
        }
    }
}
