// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor
{
    [CustomEditor(typeof(HexagonalRuleTile), true)]
    [CanEditMultipleObjects]
    public class HexagonalRuleTileEditor : RuleTileEditor
    {
        public HexagonalRuleTile hexTile => target as HexagonalRuleTile;

        public override int GetArrowIndex(Vector3Int position)
        {
            if (position == Vector3Int.zero)
                return -1;

            Vector3 world = HexagonalRuleTile.TilemapPositionToWorldPosition(position);
            if (hexTile != null && hexTile.m_FlatTop)
            {
                float tmp = world.x;
                world.x = world.y;
                world.y = tmp;
            }

            int dx = Math.Abs(world.x) < 0.001f ? 0 : Math.Sign(world.x);
            int dy = Math.Abs(world.y) < 0.001f ? 0 : Math.Sign(world.y);
            return (1 - dy) * 3 + (dx + 1);
        }

        public override BoundsInt GetRuleGUIBounds(BoundsInt bounds, RuleTile.TilingRule rule)
        {
            BoundsInt b = base.GetRuleGUIBounds(bounds, rule);
            return b;
        }

        public override Vector2 GetMatrixSize(BoundsInt bounds)
        {
            Vector2 size = base.GetMatrixSize(bounds);
            if (hexTile != null && hexTile.m_FlatTop)
                return new Vector2(size.y, size.x + k_SingleLineHeight * 0.5f);
            return new Vector2(size.x + k_SingleLineHeight * 0.5f, size.y);
        }

        public override void RuleMatrixOnGUI(RuleTile tile, Rect rect, BoundsInt bounds, RuleTile.TilingRule tilingRule)
        {
            if (tilingRule == null)
                return;

            Dictionary<Vector3Int, int> neighbors = tilingRule.GetNeighbors();
            bool flatTop = hexTile != null && hexTile.m_FlatTop;
            float step = k_SingleLineHeight;

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    Vector3Int pos = new Vector3Int(x, y, 0);
                    float oddOffset = (y % 2 != 0) ? step * 0.5f : 0f;
                    Rect cellRect = flatTop
                        ? new Rect(
                            rect.xMin + (bounds.yMax - 1 - y) * step,
                            rect.yMin + (x - bounds.xMin) * step + oddOffset,
                            step,
                            step)
                        : new Rect(
                            rect.xMin + (x - bounds.xMin) * step + oddOffset,
                            rect.yMin + (bounds.yMax - 1 - y) * step,
                            step,
                            step);

                    RuleMatrixIconOnGUI(tilingRule, neighbors, pos, cellRect);
                }
            }
        }

        protected override void CreatePreview()
        {
            base.CreatePreview();
            if (m_PreviewGrid != null)
            {
                m_PreviewGrid.cellLayout = GridLayout.CellLayout.Hexagon;
                m_PreviewGrid.cellSwizzle = (hexTile != null && hexTile.m_FlatTop)
                    ? GridLayout.CellSwizzle.YXZ
                    : GridLayout.CellSwizzle.XYZ;
            }
        }
    }
}
