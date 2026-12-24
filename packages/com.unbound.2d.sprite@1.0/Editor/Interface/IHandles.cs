#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal interface IHandles
    {
        Color color { get; set; }
        Matrix4x4 matrix { get; set; }
        void DrawLine(Vector3 p1, Vector3 p2);
        void DrawLines(Vector3[] lineSegments);
        void DrawDottedLine(Vector3 p1, Vector3 p2, float screenSpaceSize);
        void DrawPolyLine(params Vector3[] points);
    }

    internal class HandlesSystem : IHandles
    {
        public Color color
        {
            get => Handles.color;
            set => Handles.color = value;
        }

        public Matrix4x4 matrix
        {
            get => Handles.matrix;
            set => Handles.matrix = value;
        }

        public void DrawLine(Vector3 p1, Vector3 p2) => Handles.DrawLine(p1, p2);
        public void DrawLines(Vector3[] lineSegments) => Handles.DrawLines(lineSegments);
        public void DrawDottedLine(Vector3 p1, Vector3 p2, float screenSpaceSize) => Handles.DrawDottedLine(p1, p2, screenSpaceSize);
        public void DrawPolyLine(params Vector3[] points) => Handles.DrawPolyLine(points);
    }
}
#endif
