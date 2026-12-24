// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class PolyGUILayout
    {
        internal static int Toolbar(int selected, GUIContent[] contents, float height = 28f)
        {
            if (contents == null || contents.Length == 0)
                return selected;
            return GUILayout.Toolbar(selected, contents, GUILayout.Height(height));
        }

        internal static float Slider(GUIContent label, float value, float min, float max)
        {
            return EditorGUILayout.Slider(label, value, min, max);
        }

        internal static bool FoldoutHeader(bool expanded, string title)
        {
            return EditorGUILayout.Foldout(expanded, title, true, EditorStyles.foldoutHeader);
        }

        internal static bool IconButton(Texture2D icon, string fallbackText, string tooltip, float width = 24f, float height = 22f)
        {
            var content = icon != null ? new GUIContent(icon, tooltip) : new GUIContent(fallbackText, tooltip);
            return GUILayout.Button(content, GUILayout.Width(width), GUILayout.Height(height));
        }
    }
}
