#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal class ShapeEditorRectSelectionTool
    {
        private readonly HashSet<int> m_Selection = new HashSet<int>();
        private Vector2 m_StartPoint;
        private Vector2 m_EndPoint;
        private bool m_IsSelecting;

        public bool isSelecting => m_IsSelecting;
        public IReadOnlyCollection<int> selection => m_Selection;

        public Rect selectionRect => Rect.MinMaxRect(
            Mathf.Min(m_StartPoint.x, m_EndPoint.x),
            Mathf.Min(m_StartPoint.y, m_EndPoint.y),
            Mathf.Max(m_StartPoint.x, m_EndPoint.x),
            Mathf.Max(m_StartPoint.y, m_EndPoint.y));

        public void BeginSelection(Vector2 start)
        {
            m_StartPoint = start;
            m_EndPoint = start;
            m_IsSelecting = true;
        }

        public void UpdateSelection(Vector2 current)
        {
            if (m_IsSelecting)
                m_EndPoint = current;
        }

        public void EndSelection()
        {
            m_IsSelecting = false;
        }

        public void Clear()
        {
            m_Selection.Clear();
            m_IsSelecting = false;
        }
    }
}
#endif
