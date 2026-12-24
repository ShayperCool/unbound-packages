#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    [CustomEditor(typeof(GridPalette))]
    public class GridPaletteEditor : Editor
    {
        private SerializedProperty m_CellSizing;
        private SerializedProperty m_TransparencySortMode;
        private SerializedProperty m_TransparencySortAxis;

        public GridPaletteEditor()
        {
        }

        private void OnEnable()
        {
            if (serializedObject != null)
            {
                m_CellSizing = serializedObject.FindProperty("cellSizing");
                m_TransparencySortMode = serializedObject.FindProperty("m_TransparencySortMode");
                m_TransparencySortAxis = serializedObject.FindProperty("m_TransparencySortAxis");
            }
        }

        public override void OnInspectorGUI()
        {
            if (serializedObject == null)
                return;

            serializedObject.Update();
            if (m_CellSizing != null)
                EditorGUILayout.PropertyField(m_CellSizing);
            if (m_TransparencySortMode != null)
                EditorGUILayout.PropertyField(m_TransparencySortMode);

            if (m_TransparencySortAxis != null && m_TransparencySortMode != null)
            {
                bool prevEnabled = GUI.enabled;
                GUI.enabled = m_TransparencySortMode.intValue == (int)TransparencySortMode.CustomAxis;
                EditorGUILayout.PropertyField(m_TransparencySortAxis);
                GUI.enabled = prevEnabled;
            }

            if (serializedObject.ApplyModifiedProperties())
            {
                GridPaintingState.FlushCache();
            }
        }
    }
}
#endif
