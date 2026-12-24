// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;

namespace Unity.AI.Navigation.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(NavMeshModifier))]
    internal class NavMeshModifierEditor : UnityEditor.Editor
    {
        SerializedProperty m_IgnoreFromBuild;
        SerializedProperty m_OverrideArea;
        SerializedProperty m_Area;
        SerializedProperty m_OverrideGenerateLinks;
        SerializedProperty m_GenerateLinks;
        SerializedProperty m_ApplyToChildren;
        SerializedProperty m_AffectedAgents;

        void OnEnable()
        {
            m_IgnoreFromBuild = serializedObject.FindProperty("m_IgnoreFromBuild");
            m_OverrideArea = serializedObject.FindProperty("m_OverrideArea");
            m_Area = serializedObject.FindProperty("m_Area");
            m_OverrideGenerateLinks = serializedObject.FindProperty("m_OverrideGenerateLinks");
            m_GenerateLinks = serializedObject.FindProperty("m_GenerateLinks");
            m_ApplyToChildren = serializedObject.FindProperty("m_ApplyToChildren");
            m_AffectedAgents = serializedObject.FindProperty("m_AffectedAgents");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(m_IgnoreFromBuild);
            if (!m_IgnoreFromBuild.boolValue)
            {
                EditorGUILayout.PropertyField(m_OverrideArea);
                if (m_OverrideArea.boolValue)
                {
                    EditorGUI.indentLevel++;
                    NavMeshComponentsGUIUtility.AreaPopup("Area Type", m_Area);
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.PropertyField(m_OverrideGenerateLinks);
                if (m_OverrideGenerateLinks.boolValue)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(m_GenerateLinks);
                    EditorGUI.indentLevel--;
                }
            }

            EditorGUILayout.PropertyField(m_ApplyToChildren);
            NavMeshComponentsGUIUtility.AgentMaskPopup("Affected Agents", m_AffectedAgents);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
