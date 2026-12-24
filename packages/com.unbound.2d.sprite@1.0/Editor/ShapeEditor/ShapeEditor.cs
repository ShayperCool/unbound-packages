#if UNITY_EDITOR
using System;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal class ShapeEditor
    {
        public Func<int> GetPointsCount = () => 0;
        public Func<int, Vector3> GetPointPosition = _ => Vector3.zero;
        public Action<int, Vector3> SetPointPosition = (_, __) => { };
        public Action<int, Vector3> InsertPointAt = (_, __) => { };
        public Action<int> RemovePointAt = _ => { };
        public Func<Vector2, Vector3> ScreenToLocal = p => p;
        public Func<Vector3, Vector2> LocalToScreen = p => p;
        public Action Repaint = () => { };
        public Action RecordUndo = () => { };

        public int activePoint { get; set; } = -1;
        public int activeEdge { get; set; } = -1;

        public void OnGUI()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint)
                return;

            int count = GetPointsCount != null ? GetPointsCount() : 0;
            if (count < 2)
                return;

            Handles.color = Color.white;
            for (int i = 0; i < count; i++)
            {
                Vector3 a = GetPointPosition(i);
                Vector3 b = GetPointPosition((i + 1) % count);
                Handles.DrawLine(a, b);
            }
        }
    }
}
#endif
