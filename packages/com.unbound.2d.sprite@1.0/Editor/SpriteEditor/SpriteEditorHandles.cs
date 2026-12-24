#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal static class SpriteEditorHandles
    {
        public static void DrawRect(Rect rect, Color color)
        {
            Color prev = Handles.color;
            Handles.color = color;
            Vector3 p0 = new Vector3(rect.xMin, rect.yMin, 0f);
            Vector3 p1 = new Vector3(rect.xMax, rect.yMin, 0f);
            Vector3 p2 = new Vector3(rect.xMax, rect.yMax, 0f);
            Vector3 p3 = new Vector3(rect.xMin, rect.yMax, 0f);
            Handles.DrawLine(p0, p1);
            Handles.DrawLine(p1, p2);
            Handles.DrawLine(p2, p3);
            Handles.DrawLine(p3, p0);
            Handles.color = prev;
        }

        public static Vector2 PointSlider(Vector2 pos, MouseCursor cursor, GUIStyle dragDot, GUIStyle dragDotActive)
        {
            return pos;
        }
    }
}
#endif
