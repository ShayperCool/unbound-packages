// MIT License - Copyright (c) 2026 Unbound Contributors
using UnityEditor;
using UnityEngine;

namespace Cinemachine.Editor
{
    internal class EmbeddeAssetEditor<T> where T : ScriptableObject
    {
        private UnityEditor.Editor m_Editor;
        private readonly string m_PropertyName;
        private readonly UnityEditor.Editor m_Owner;

        public EmbeddeAssetEditor(string propertyName, UnityEditor.Editor owner)
        {
            m_PropertyName = propertyName;
            m_Owner = owner;
        }

        public void OnDisable()
        {
            if (m_Editor != null)
            {
                UnityEngine.Object.DestroyImmediate(m_Editor);
                m_Editor = null;
            }
        }

        public void DrawEditorCombo(string title, string defaultName, string extension, string message, string showLabel, bool indent)
        {
            if (m_Owner == null || m_Owner.serializedObject == null)
                return;
            SerializedProperty prop = m_Owner.serializedObject.FindProperty(m_PropertyName);
            if (prop == null)
                return;

            EditorGUILayout.PropertyField(prop, new GUIContent(showLabel));
            if (prop.objectReferenceValue is T asset)
            {
                if (m_Editor == null || m_Editor.target != asset)
                {
                    OnDisable();
                    m_Editor = UnityEditor.Editor.CreateEditor(asset);
                }
                if (m_Editor != null)
                {
                    if (indent) EditorGUI.indentLevel++;
                    m_Editor.OnInspectorGUI();
                    if (indent) EditorGUI.indentLevel--;
                }
            }
        }
    }
}
