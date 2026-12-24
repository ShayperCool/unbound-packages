// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine;

namespace Unity.AI.Navigation.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(NavMeshModifierVolume))]
    internal class NavMeshModifierVolumeEditor : UnityEditor.Editor
    {
        SerializedProperty m_Size;
        SerializedProperty m_Center;
        SerializedProperty m_Area;
        SerializedProperty m_AffectedAgents;

        void OnEnable()
        {
            m_Size = serializedObject.FindProperty("m_Size");
            m_Center = serializedObject.FindProperty("m_Center");
            m_Area = serializedObject.FindProperty("m_Area");
            m_AffectedAgents = serializedObject.FindProperty("m_AffectedAgents");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(m_Size);
            EditorGUILayout.PropertyField(m_Center);
            NavMeshComponentsGUIUtility.AreaPopup("Area Type", m_Area);
            NavMeshComponentsGUIUtility.AgentMaskPopup("Affected Agents", m_AffectedAgents);

            serializedObject.ApplyModifiedProperties();
        }

        void OnSceneGUI()
        {
            var volume = (NavMeshModifierVolume)target;
            if (volume == null)
                return;

            var prevMatrix = Handles.matrix;
            var prevColor = Handles.color;
            var worldCenter = volume.transform.TransformPoint(volume.center);
            var worldSize = Vector3.Scale(NavMeshSurface.Abs(volume.size), NavMeshSurface.Abs(volume.transform.lossyScale));
            Handles.matrix = Matrix4x4.TRS(worldCenter, volume.transform.rotation, Vector3.one);
            Handles.color = new Color(1.0f, 0.6f, 0.1f, 0.9f);
            Handles.DrawWireCube(Vector3.zero, worldSize);
            Handles.color = prevColor;
            Handles.matrix = prevMatrix;
        }
    }
}
