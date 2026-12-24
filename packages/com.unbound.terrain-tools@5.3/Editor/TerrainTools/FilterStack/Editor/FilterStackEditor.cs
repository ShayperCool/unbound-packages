using UnityEngine;

namespace UnityEditor.TerrainTools
{
    [CustomEditor(typeof(FilterStack))]
    internal class FilterStackEditor : Editor
    {
        private FilterStackView m_View;

        private void OnEnable()
        {
            if (target != null)
                m_View = new FilterStackView(new GUIContent("Filter Stack"), serializedObject);
        }

        public override void OnInspectorGUI()
        {
            m_View?.OnGUI();
        }
    }
}
