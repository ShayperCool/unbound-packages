// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine;

namespace Unity.AI.Navigation.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(NavMeshLink))]
    internal class NavMeshLinkEditor : UnityEditor.Editor
    {
        SerializedProperty m_AgentTypeID;
        SerializedProperty m_StartPoint;
        SerializedProperty m_EndPoint;
        SerializedProperty m_StartTransform;
        SerializedProperty m_EndTransform;
        SerializedProperty m_Activated;
        SerializedProperty m_Width;
        SerializedProperty m_CostModifier;
        SerializedProperty m_IsOverridingCost;
        SerializedProperty m_Bidirectional;
        SerializedProperty m_AutoUpdatePosition;
        SerializedProperty m_Area;

        void OnEnable()
        {
            m_AgentTypeID = serializedObject.FindProperty("m_AgentTypeID");
            m_StartPoint = serializedObject.FindProperty("m_StartPoint");
            m_EndPoint = serializedObject.FindProperty("m_EndPoint");
            m_StartTransform = serializedObject.FindProperty("m_StartTransform");
            m_EndTransform = serializedObject.FindProperty("m_EndTransform");
            m_Activated = serializedObject.FindProperty("m_Activated");
            m_Width = serializedObject.FindProperty("m_Width");
            m_CostModifier = serializedObject.FindProperty("m_CostModifier");
            m_IsOverridingCost = serializedObject.FindProperty("m_IsOverridingCost");
            m_Bidirectional = serializedObject.FindProperty("m_Bidirectional");
            m_AutoUpdatePosition = serializedObject.FindProperty("m_AutoUpdatePosition");
            m_Area = serializedObject.FindProperty("m_Area");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            NavMeshComponentsGUIUtility.AgentTypePopup("Agent Type", m_AgentTypeID);
            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(m_StartTransform);
            using (new EditorGUI.DisabledScope(m_StartTransform.objectReferenceValue != null))
                EditorGUILayout.PropertyField(m_StartPoint);

            EditorGUILayout.PropertyField(m_EndTransform);
            using (new EditorGUI.DisabledScope(m_EndTransform.objectReferenceValue != null))
                EditorGUILayout.PropertyField(m_EndPoint);

            EditorGUILayout.PropertyField(m_Activated);
            EditorGUILayout.PropertyField(m_Width);
            EditorGUILayout.PropertyField(m_IsOverridingCost, new GUIContent("Cost Override"));
            if (m_IsOverridingCost.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(m_CostModifier);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.PropertyField(m_Bidirectional);
            EditorGUILayout.PropertyField(m_AutoUpdatePosition, new GUIContent("Auto Update"));
            NavMeshComponentsGUIUtility.AreaPopup("Area Type", m_Area);

            if (serializedObject.ApplyModifiedProperties())
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    if (targets[i] is NavMeshLink link)
                        link.UpdateLink();
                }
            }
        }

        void OnSceneGUI()
        {
            var link = (NavMeshLink)target;
            if (link == null)
                return;

            var mat = Matrix4x4.TRS(link.transform.position, link.transform.rotation, Vector3.one);
            Vector3 startWorld = link.startTransform != null ? link.startTransform.position : mat.MultiplyPoint3x4(link.startPoint);
            Vector3 endWorld = link.endTransform != null ? link.endTransform.position : mat.MultiplyPoint3x4(link.endPoint);

            var prevColor = Handles.color;
            Handles.color = link.activated ? new Color(0.15f, 0.85f, 0.95f, 1.0f) : new Color(0.5f, 0.5f, 0.5f, 0.8f);
            Handles.DrawLine(startWorld, endWorld);
            Handles.color = prevColor;
        }
    }
}
