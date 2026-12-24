// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.Tilemaps
{
    [CustomGridBrush(true, false, false, "Line Brush")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/LineBrush.html")]
    public class LineBrush : GridBrush
    {
        public bool fillGaps;
        public Vector3Int lineStart = Vector3Int.zero;

        [NonSerialized]
        public bool lineStartActive;

        private bool m_IsMoving;

        public bool IsMoving => m_IsMoving;

        public override void Paint(GridLayout grid, GameObject brushTarget, Vector3Int position)
        {
            if (m_IsMoving)
            {
                base.Paint(grid, brushTarget, position);
                return;
            }

            if (lineStartActive)
            {
                Vector2Int startPos = new Vector2Int(lineStart.x, lineStart.y);
                Vector2Int endPos = new Vector2Int(position.x, position.y);
                if (startPos == endPos)
                {
                    base.Paint(grid, brushTarget, position);
                }
                else
                {
                    foreach (Vector2Int pt in GetPointsOnLine(startPos, endPos, fillGaps))
                    {
                        base.Paint(grid, brushTarget, new Vector3Int(pt.x, pt.y, position.z));
                    }
                }
                lineStartActive = false;
            }
            else
            {
                lineStart = position;
                lineStartActive = true;
            }
        }

        public override void MoveStart(GridLayout grid, GameObject brushTarget, BoundsInt position)
        {
            base.MoveStart(grid, brushTarget, position);
            m_IsMoving = true;
        }

        public override void MoveEnd(GridLayout grid, GameObject brushTarget, BoundsInt position)
        {
            base.MoveEnd(grid, brushTarget, position);
            m_IsMoving = false;
        }

        public static IEnumerable<Vector2Int> GetPointsOnLine(Vector2Int p1, Vector2Int p2)
        {
            int x0 = p1.x;
            int y0 = p1.y;
            int x1 = p2.x;
            int y1 = p2.y;

            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                yield return new Vector2Int(x0, y0);
                if (x0 == x1 && y0 == y1)
                    yield break;

                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        public static IEnumerable<Vector2Int> GetPointsOnLine(Vector2Int startPos, Vector2Int endPos, bool fillGaps)
        {
            if (!fillGaps || startPos == endPos)
            {
                foreach (Vector2Int pt in GetPointsOnLine(startPos, endPos))
                    yield return pt;
                yield break;
            }

            bool hasPrev = false;
            Vector2Int prev = default;
            foreach (Vector2Int curr in GetPointsOnLine(startPos, endPos))
            {
                if (hasPrev && curr.x != prev.x && curr.y != prev.y)
                {
                    yield return new Vector2Int(prev.x, curr.y);
                }
                yield return curr;
                prev = curr;
                hasPrev = true;
            }
        }
    }

    [CustomEditor(typeof(LineBrush))]
    public class LineBrushEditor : GridBrushEditor
    {
        private Texture2D m_Icon;

        private LineBrush lineBrush => target as LineBrush;

        public override Texture2D icon
        {
            get
            {
                if (m_Icon == null)
                {
                    string file = EditorGUIUtility.isProSkin ? "d_LineBrush.png" : "LineBrush.png";
                    m_Icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unbound.2d.tilemap.extras/Editor/Brushes/LineBrush/" + file);
                }
                return m_Icon;
            }
        }

        public override void OnPaintSceneGUI(GridLayout grid, GameObject brushTarget, BoundsInt position, GridBrushBase.Tool tool, bool executing)
        {
            base.OnPaintSceneGUI(grid, brushTarget, position, tool, executing);
            if (lineBrush != null && lineBrush.lineStartActive)
            {
                Vector2Int start = new Vector2Int(lineBrush.lineStart.x, lineBrush.lineStart.y);
                Vector2Int end = new Vector2Int(position.x, position.y);
                foreach (Vector2Int pt in LineBrush.GetPointsOnLine(start, end, lineBrush.fillGaps))
                {
                    PaintPreview(grid, brushTarget, new Vector3Int(pt.x, pt.y, position.z));
                }
            }
        }

        public override void ClearPreview()
        {
            base.ClearPreview();
        }
    }
}
