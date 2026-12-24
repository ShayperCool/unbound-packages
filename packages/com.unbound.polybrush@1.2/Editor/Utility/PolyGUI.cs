// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using UnityEngine;

namespace UnityEditor.Polybrush
{
    internal static class PolyGUI
    {
        private static GUIStyle s_HeaderStyle;
        private static GUIStyle s_CenteredLabelStyle;

        internal static GUIStyle headerStyle
        {
            get
            {
                if (s_HeaderStyle == null)
                {
                    s_HeaderStyle = new GUIStyle(EditorStyles.boldLabel)
                    {
                        fontSize = 12,
                        margin = new RectOffset(4, 4, 6, 4)
                    };
                }
                return s_HeaderStyle;
            }
        }

        internal static GUIStyle centeredLabelStyle
        {
            get
            {
                if (s_CenteredLabelStyle == null)
                {
                    s_CenteredLabelStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
                    {
                        wordWrap = true
                    };
                }
                return s_CenteredLabelStyle;
            }
        }

        internal static void DrawSolidColorSwatch(Rect rect, Color color, bool selected)
        {
            EditorGUI.DrawRect(rect, selected ? Color.white : new Color(0.15f, 0.15f, 0.15f, 1f));
            var inner = new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f);
            EditorGUI.DrawRect(inner, color);
        }
    }
}
