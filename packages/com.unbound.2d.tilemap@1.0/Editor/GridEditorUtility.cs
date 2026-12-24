#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    internal static class GridEditorUtility
    {
        public static void DrawGridMarquee(GridLayout gridLayout, BoundsInt area, Color color)
        {
            if (gridLayout == null)
                return;

            Color prevColor = Handles.color;
            Handles.color = color;
            try
            {
                Vector3 min = gridLayout.CellToWorld(area.min);
                Vector3 max = gridLayout.CellToWorld(area.max);
                Vector3 p0 = new Vector3(min.x, min.y, min.z);
                Vector3 p1 = new Vector3(max.x, min.y, min.z);
                Vector3 p2 = new Vector3(max.x, max.y, min.z);
                Vector3 p3 = new Vector3(min.x, max.y, min.z);
                Handles.DrawLine(p0, p1);
                Handles.DrawLine(p1, p2);
                Handles.DrawLine(p2, p3);
                Handles.DrawLine(p3, p0);
            }
            finally
            {
                Handles.color = prevColor;
            }
        }
    }
}
#endif
