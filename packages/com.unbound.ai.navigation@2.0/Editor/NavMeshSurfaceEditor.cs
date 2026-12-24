// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;
using UnityEngine;

namespace Unity.AI.Navigation.Editor
{
    [CanEditMultipleObjects]
    [CustomEditor(typeof(NavMeshSurface))]
    internal class NavMeshSurfaceEditor : UnityEditor.Editor
    {
        SerializedProperty m_AgentTypeID;
        SerializedProperty m_CollectObjects;
        SerializedProperty m_Size;
        SerializedProperty m_Center;
        SerializedProperty m_LayerMask;
        SerializedProperty m_UseGeometry;
        SerializedProperty m_DefaultArea;
        SerializedProperty m_GenerateLinks;
        SerializedProperty m_IgnoreNavMeshAgent;
        SerializedProperty m_IgnoreNavMeshObstacle;
        SerializedProperty m_OverrideTileSize;
        SerializedProperty m_TileSize;
        SerializedProperty m_OverrideVoxelSize;
        SerializedProperty m_VoxelSize;
        SerializedProperty m_MinRegionArea;
        SerializedProperty m_BuildHeightMesh;
        SerializedProperty m_NavMeshData;

        void OnEnable()
        {
            m_AgentTypeID = serializedObject.FindProperty("m_AgentTypeID");
            m_CollectObjects = serializedObject.FindProperty("m_CollectObjects");
            m_Size = serializedObject.FindProperty("m_Size");
            m_Center = serializedObject.FindProperty("m_Center");
            m_LayerMask = serializedObject.FindProperty("m_LayerMask");
            m_UseGeometry = serializedObject.FindProperty("m_UseGeometry");
            m_DefaultArea = serializedObject.FindProperty("m_DefaultArea");
            m_GenerateLinks = serializedObject.FindProperty("m_GenerateLinks");
            m_IgnoreNavMeshAgent = serializedObject.FindProperty("m_IgnoreNavMeshAgent");
            m_IgnoreNavMeshObstacle = serializedObject.FindProperty("m_IgnoreNavMeshObstacle");
            m_OverrideTileSize = serializedObject.FindProperty("m_OverrideTileSize");
            m_TileSize = serializedObject.FindProperty("m_TileSize");
            m_OverrideVoxelSize = serializedObject.FindProperty("m_OverrideVoxelSize");
            m_VoxelSize = serializedObject.FindProperty("m_VoxelSize");
            m_MinRegionArea = serializedObject.FindProperty("m_MinRegionArea");
            m_BuildHeightMesh = serializedObject.FindProperty("m_BuildHeightMesh");
            m_NavMeshData = serializedObject.FindProperty("m_NavMeshData");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            NavMeshComponentsGUIUtility.AgentTypePopup("Agent Type", m_AgentTypeID);
            NavMeshComponentsGUIUtility.AreaPopup("Default Area", m_DefaultArea);
            EditorGUILayout.PropertyField(m_GenerateLinks);
            EditorGUILayout.PropertyField(m_UseGeometry);

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(m_CollectObjects);
            if ((CollectObjects)m_CollectObjects.enumValueIndex == CollectObjects.Volume)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(m_Size);
                EditorGUILayout.PropertyField(m_Center);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.PropertyField(m_LayerMask);
            EditorGUILayout.PropertyField(m_IgnoreNavMeshAgent);
            EditorGUILayout.PropertyField(m_IgnoreNavMeshObstacle);

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(m_OverrideVoxelSize);
            if (m_OverrideVoxelSize.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(m_VoxelSize);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.PropertyField(m_OverrideTileSize);
            if (m_OverrideTileSize.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(m_TileSize);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.PropertyField(m_MinRegionArea);
            EditorGUILayout.PropertyField(m_BuildHeightMesh);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(m_NavMeshData);

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Clear"))
                    NavMeshAssetManager.instance.ClearSurfaces(targets);

                if (GUILayout.Button("Bake"))
                    NavMeshAssetManager.instance.StartBakingSurfaces(targets);
            }
        }

        void OnSceneGUI()
        {
            var surface = (NavMeshSurface)target;
            if (surface == null || surface.collectObjects != CollectObjects.Volume)
                return;

            var prevMatrix = Handles.matrix;
            var prevColor = Handles.color;
            Handles.matrix = Matrix4x4.TRS(surface.transform.position, surface.transform.rotation, Vector3.one);
            Handles.color = new Color(0.2f, 0.7f, 1.0f, 0.9f);
            Handles.DrawWireCube(surface.center, NavMeshSurface.Abs(surface.size));
            Handles.color = prevColor;
            Handles.matrix = prevMatrix;
        }
    }
}
