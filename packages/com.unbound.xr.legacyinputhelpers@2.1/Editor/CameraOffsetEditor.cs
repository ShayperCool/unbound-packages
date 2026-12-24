// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using UnityEditor;

namespace UnityEditor.XR.LegacyInputHelpers
{
    [CustomEditor(typeof(CameraOffset))]
    [CanEditMultipleObjects]
    internal class CameraOffsetHelperEditor : Editor
    {
        private SerializedProperty m_CameraFloorOffsetObject;
        private SerializedProperty m_RequestedTrackingMode;
        private SerializedProperty m_CameraYOffset;

        private void OnEnable()
        {
            m_CameraFloorOffsetObject = serializedObject.FindProperty("m_CameraFloorOffsetObject");
            m_RequestedTrackingMode = serializedObject.FindProperty("m_RequestedTrackingMode");
            m_CameraYOffset = serializedObject.FindProperty("m_CameraYOffset");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(m_CameraFloorOffsetObject);
            EditorGUILayout.PropertyField(m_RequestedTrackingMode);
            EditorGUILayout.PropertyField(m_CameraYOffset);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
