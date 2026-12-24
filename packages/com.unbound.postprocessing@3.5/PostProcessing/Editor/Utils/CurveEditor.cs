using UnityEngine;

namespace UnityEditor.Rendering.PostProcessing
{
    sealed class CurveEditor
    {
        internal void OnGUI(Rect rect)
        {
            EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f, 1f));
        }
    }
}
