using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace UnityEditor.Rendering.PostProcessing
{
    public sealed class EffectListEditor
    {
        Editor m_BaseEditor;
        SerializedObject m_SerializedObject;
        SerializedProperty m_SettingsProperty;
        Dictionary<Type, Type> m_EditorTypes;
        readonly List<PostProcessEffectBaseEditor> m_Editors = new List<PostProcessEffectBaseEditor>();

        public PostProcessProfile asset { get; private set; }

        public EffectListEditor(Editor editor)
        {
            m_BaseEditor = editor;
        }

        public void Init(PostProcessProfile asset, SerializedObject serializedObject)
        {
            this.asset = asset;
            m_SerializedObject = serializedObject;
            m_SettingsProperty = serializedObject != null ? serializedObject.FindProperty("settings") : null;

            if (m_EditorTypes == null)
            {
                m_EditorTypes = new Dictionary<Type, Type>();
                foreach (var type in RuntimeUtilities.GetAllTypesDerivedFrom<PostProcessEffectBaseEditor>())
                {
                    if (type.IsAbstract)
                        continue;
                    var attr = type.GetAttribute<PostProcessEditorAttribute>();
                    if (attr != null)
                        m_EditorTypes[attr.settingsType] = type;
                }
            }

            RefreshEditors();
        }

        void RefreshEditors()
        {
            ClearEditors();
            if (asset == null || asset.settings == null)
                return;

            for (int i = 0; i < asset.settings.Count; i++)
            {
                var setting = asset.settings[i];
                if (setting == null)
                    continue;
                CreateEditor(setting, m_SettingsProperty != null && i < m_SettingsProperty.arraySize ? m_SettingsProperty.GetArrayElementAtIndex(i) : null);
            }
        }

        void CreateEditor(PostProcessEffectSettings settings, SerializedProperty property)
        {
            Type editorType;
            if (m_EditorTypes == null || !m_EditorTypes.TryGetValue(settings.GetType(), out editorType))
                editorType = typeof(DefaultPostProcessEffectEditor);

            var editor = (PostProcessEffectBaseEditor)Activator.CreateInstance(editorType);
            editor.baseProperty = property != null ? property.Copy() : null;
            editor.Init(settings, m_BaseEditor);
            m_Editors.Add(editor);
        }

        void ClearEditors()
        {
            for (int i = 0; i < m_Editors.Count; i++)
                m_Editors[i].OnDisable();
            m_Editors.Clear();
        }

        public void Clear()
        {
            ClearEditors();
            asset = null;
            m_SerializedObject = null;
            m_SettingsProperty = null;
        }

        public void OnGUI()
        {
            if (asset == null)
                return;

            if (asset.isDirty)
            {
                RefreshEditors();
                asset.isDirty = false;
            }

            for (int i = 0; i < m_Editors.Count; i++)
            {
                var editor = m_Editors[i];
                if (editor.target == null)
                    continue;

                EditorUtilities.DrawSplitter();
                EditorUtilities.DrawHeaderLabel(editor.GetDisplayTitle());
                editor.serializedObject.Update();
                editor.OnInspectorGUI();
                editor.serializedObject.ApplyModifiedProperties();
            }
        }
    }
}
