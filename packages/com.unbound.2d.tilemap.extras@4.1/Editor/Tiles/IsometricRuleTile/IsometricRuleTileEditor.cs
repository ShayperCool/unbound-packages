// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor
{
    [CustomEditor(typeof(IsometricRuleTile), true)]
    [CanEditMultipleObjects]
    public class IsometricRuleTileEditor : RuleTileEditor
    {
        public override bool ContainsMousePosition(Rect rect)
        {
            Event e = Event.current;
            if (e == null)
                return false;

            Vector2 center = rect.center;
            Vector2 half = rect.size * 0.5f;
            if (half.x <= 0f || half.y <= 0f)
                return false;

            Vector2 rel = e.mousePosition - center;
            return (Math.Abs(rel.x) / half.x + Math.Abs(rel.y) / half.y) <= 1f;
        }

        public override int GetArrowIndex(Vector3Int position)
        {
            if (position == Vector3Int.zero)
                return -1;

            int isoX = position.x - position.y;
            int isoY = position.x + position.y;
            int dx = Math.Sign(isoX);
            int dy = Math.Sign(isoY);
            return (1 - dy) * 3 + (dx + 1);
        }

        public override Vector2 GetMatrixSize(BoundsInt bounds)
        {
            float span = (bounds.size.x + bounds.size.y) * k_SingleLineHeight * 0.5f;
            return new Vector2(span * 2f, span);
        }

        public override void RuleMatrixOnGUI(RuleTile tile, Rect rect, BoundsInt bounds, RuleTile.TilingRule tilingRule)
        {
            if (tilingRule == null)
                return;

            Dictionary<Vector3Int, int> neighbors = tilingRule.GetNeighbors();
            float cellW = k_SingleLineHeight;
            float cellH = k_SingleLineHeight * 0.5f;
            Vector2 origin = new Vector2(rect.center.x, rect.center.y);

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    Vector3Int pos = new Vector3Int(x, y, 0);
                    float px = origin.x + (x - y) * (cellW * 0.5f) - cellW * 0.5f;
                    float py = origin.y - (x + y) * (cellH * 0.5f) - cellH * 0.5f;
                    Rect cellRect = new Rect(px, py, cellW, cellH);
                    RuleMatrixIconOnGUI(tilingRule, neighbors, pos, cellRect);
                }
            }
        }

        protected override void CreatePreview()
        {
            base.CreatePreview();
            if (m_PreviewGrid != null)
            {
                m_PreviewGrid.cellLayout = GridLayout.CellLayout.Isometric;
                m_PreviewGrid.cellSize = new Vector3(1f, 0.5f, 1f);
            }
        }

        public override void OnPreviewSettings()
        {
            base.OnPreviewSettings();
        }
    }
}
