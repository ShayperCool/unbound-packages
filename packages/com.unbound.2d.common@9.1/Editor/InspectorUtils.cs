using System;
using UnityEngine;

namespace UnityEditor.U2D.Common
{
    internal class InspectorUtils
    {
        private static readonly Color k_SplitterDark = new Color(0.12f, 0.12f, 0.12f, 1.333f);
        private static readonly Color k_SplitterLight = new Color(0.6f, 0.6f, 0.6f, 1.333f);

        private static Color SplitterColor => EditorGUIUtility.isProSkin ? k_SplitterDark : k_SplitterLight;

        public static void DrawSplitter(bool isBoxed = false)
        {
            Rect rect = GUILayoutUtility.GetRect(1f, 1f);
            float xMin = rect.xMin;
            if (!isBoxed)
            {
                rect.xMin = 0f;
                rect.width += 4f;
            }
            else
            {
                rect.xMin = xMin;
            }

            if (Event.current != null && Event.current.type == EventType.Repaint)
                EditorGUI.DrawRect(rect, SplitterColor);
        }

        public static void DrawHeader(string title)
        {
            DrawHeader(EditorGUIUtility.TrTextContent(title));
        }

        public static void DrawHeader(GUIContent title)
        {
            Rect rect = GUILayoutUtility.GetRect(1f, 17f);
            EditorGUI.LabelField(rect, title, EditorStyles.boldLabel);
        }

        public static bool DrawHeaderFoldout(
            string title,
            bool state,
            bool isBoxed = false,
            Func<bool> hasMoreOptions = null,
            Action toggleMoreOption = null)
        {
            return DrawHeaderFoldout(EditorGUIUtility.TrTextContent(title), state, isBoxed, hasMoreOptions, toggleMoreOption);
        }

        public static bool DrawHeaderFoldout(
            GUIContent title,
            bool state,
            bool isBoxed = false,
            Func<bool> hasMoreOptions = null,
            Action toggleMoreOption = null)
        {
            Rect rect = GUILayoutUtility.GetRect(1f, 17f);
            if (!isBoxed)
            {
                rect.xMin = 0f;
                rect.width += 4f;
            }

            state = EditorGUI.Foldout(rect, state, title, true, EditorStyles.foldoutHeader);

            if (hasMoreOptions != null && toggleMoreOption != null)
            {
                Rect btnRect = new Rect(rect.xMax - 20f, rect.y + 1f, 16f, 16f);
                if (GUI.Button(btnRect, hasMoreOptions() ? "-" : "+", EditorStyles.miniButton))
                {
                    toggleMoreOption();
                }
            }

            return state;
        }
    }
}
