using UnityEngine;

namespace UnityEditor.U2D
{
    internal static class SpriteShapeEditorGUI
    {
        internal static void DrawHeader(string title)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }
    }
}
