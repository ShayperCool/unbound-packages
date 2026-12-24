#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal static class ImporterEditorUtils
    {
        public static void DrawSectionHeader(string title)
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }
    }
}
#endif
