using System;
using UnityEngine;

namespace UnityEditor.TerrainTools
{
    public class FilterStackView
    {
        private readonly GUIContent m_Label;
        private readonly SerializedObject m_SerializedFilterStack;

        public FilterContext FilterContext { get; set; }
        public SerializedObject serializedFilterStack => m_SerializedFilterStack;
        public event Action<FilterStack> onChanged;

        public FilterStackView(GUIContent label, SerializedObject serializedFilterStackObject)
        {
            m_Label = label ?? GUIContent.none;
            m_SerializedFilterStack = serializedFilterStackObject;
        }

        public void OnGUI()
        {
            if (m_SerializedFilterStack == null || m_SerializedFilterStack.targetObject == null)
                return;

            m_SerializedFilterStack.Update();
            FilterStack stack = m_SerializedFilterStack.targetObject as FilterStack;
            if (stack == null)
                return;

            EditorGUILayout.LabelField(m_Label, EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            if (stack.filters != null)
            {
                for (int i = 0; i < stack.filters.Count; i++)
                {
                    Filter f = stack.filters[i];
                    if (f == null) continue;
                    Rect rect = EditorGUILayout.GetControlRect(false, f.GetElementHeight());
                    f.DrawGUI(rect, FilterContext);
                }
            }
            if (EditorGUI.EndChangeCheck())
            {
                m_SerializedFilterStack.ApplyModifiedProperties();
                onChanged?.Invoke(stack);
            }
        }

        public void OnSceneGUI(SceneView sceneView)
        {
            FilterStack stack = m_SerializedFilterStack?.targetObject as FilterStack;
            if (stack?.filters == null)
                return;

            for (int i = 0; i < stack.filters.Count; i++)
            {
                Filter f = stack.filters[i];
                if (f != null && f.enabled)
                    f.SceneGUI(sceneView, FilterContext);
            }
        }
    }
}
