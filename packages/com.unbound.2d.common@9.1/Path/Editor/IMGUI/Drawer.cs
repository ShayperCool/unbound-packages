using UnityEngine;

namespace UnityEditor.U2D.Common.Path
{
    internal class Drawer : IDrawer
    {
        private const float k_PointSize = 0.06f;

        public void DrawCreatePointPreview(Vector3 position, Color color)
        {
            DrawHandleDot(position, color, k_PointSize * 0.9f);
        }

        public void DrawPoint(Vector3 position, Color color)
        {
            DrawHandleDot(position, color, k_PointSize);
        }

        public void DrawPointHovered(Vector3 position, Color color)
        {
            DrawHandleDot(position, color, k_PointSize * 1.25f);
        }

        public void DrawPointSelected(Vector3 position, Color color)
        {
            DrawHandleDot(position, color, k_PointSize * 1.25f);
        }

        public void DrawLine(Vector3 p1, Vector3 p2, float width, Color color)
        {
            Color prev = Handles.color;
            Handles.color = color;
            Handles.DrawAAPolyLine(width, p1, p2);
            Handles.color = prev;
        }

        public void DrawBezier(Vector3 p1, Vector3 p2, Vector3 p3, Vector3 p4, float width, Color color)
        {
            Handles.DrawBezier(p1, p4, p2, p3, color, null, width);
        }

        public void DrawTangent(Vector3 position, Vector3 tangent, Color color)
        {
            Color prev = Handles.color;
            Handles.color = color;
            Handles.DrawAAPolyLine(2f, position, tangent);
            DrawHandleDot(tangent, color, k_PointSize * 0.75f);
            Handles.color = prev;
        }

        private static void DrawHandleDot(Vector3 position, Color color, float scale)
        {
            Color prev = Handles.color;
            Handles.color = color;
            float size = HandleUtility.GetHandleSize(position) * scale;
            Handles.DotHandleCap(0, position, Quaternion.identity, size, EventType.Repaint);
            Handles.color = prev;
        }
    }
}
