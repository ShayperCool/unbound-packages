// Copyright (c) 2026 Unbound Engine Contributors
// Licensed under the MIT License. See LICENSE.md in the package root.

using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Recorder
{
    public abstract class RecorderEditor : Editor
    {
        private SerializedProperty m_FileNameGenerator;
        private SerializedProperty m_Take;
        private readonly List<string> m_Errors = new List<string>();
        private readonly List<string> m_Warnings = new List<string>();

        protected virtual void OnEnable()
        {
            if (serializedObject == null || target == null)
                return;

            m_FileNameGenerator = serializedObject.FindProperty("fileNameGenerator");
            m_Take = serializedObject.FindProperty("take");
        }

        public override void OnInspectorGUI()
        {
            if (target == null)
                return;

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();

            ImageRenderOptionsGUI();
            AccumulationGUI();
            FileTypeAndFormatGUI();
            OnEncodingGui();
            ExtraOptionsGUI();
            DrawSeparator();
            NameAndPathGUI();
            OnValidateSettingsGUI();

            if (EditorGUI.EndChangeCheck())
                serializedObject.ApplyModifiedProperties();
        }

        protected virtual void ImageRenderOptionsGUI()
        {
        }

        protected virtual void AccumulationGUI()
        {
            var accProp = serializedObject.FindProperty("_accumulationSettings");
            if (accProp != null && target is RecorderSettings settings && settings.IsAccumulationSupported())
                EditorGUILayout.PropertyField(accProp, new GUIContent("Accumulation"), true);
        }

        protected virtual void FileTypeAndFormatGUI()
        {
        }

        protected virtual void OnEncodingGui()
        {
        }

        protected virtual void ExtraOptionsGUI()
        {
        }

        protected virtual void NameAndPathGUI()
        {
            if (m_FileNameGenerator != null)
                EditorGUILayout.PropertyField(m_FileNameGenerator, new GUIContent("Output File"), true);
            if (m_Take != null)
                EditorGUILayout.PropertyField(m_Take, new GUIContent("Take Number"));
        }

        protected virtual void OnValidateSettingsGUI()
        {
            if (!(target is RecorderSettings settings))
                return;

            m_Errors.Clear();
            m_Warnings.Clear();
            settings.GetErrors(m_Errors);
            settings.GetWarnings(m_Warnings);

            for (int i = 0; i < m_Errors.Count; i++)
                EditorGUILayout.HelpBox(m_Errors[i], MessageType.Error);

            for (int i = 0; i < m_Warnings.Count; i++)
                EditorGUILayout.HelpBox(m_Warnings[i], MessageType.Warning);
        }

        protected static void DrawSeparator()
        {
            var rect = EditorGUILayout.GetControlRect(false, 1.0f);
            rect.height = 1.0f;
            EditorGUI.DrawRect(rect, new Color(0.35f, 0.35f, 0.35f, 0.6f));
        }
    }
}
