// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;

namespace UnityEngine
{
    public class HexagonalRuleTile<T> : HexagonalRuleTile
    {
        public sealed override Type m_NeighborType => typeof(T);
    }

    [Serializable]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/RuleTile.html")]
    public class HexagonalRuleTile : RuleTile
    {
        private static readonly float s_TilemapToWorldYScale = Mathf.Sqrt(0.75f);
        private static readonly float s_InvTilemapToWorldYScale = 1f / Mathf.Sqrt(0.75f);

        // Precomputed cos/sin for 0, 60, 120, 180, 240, 300 degrees
        private static readonly float[] s_CosTable =
        {
            1f, 0.5f, -0.5f, -1f, -0.5f, 0.5f
        };

        private static readonly float[] s_SinTable =
        {
            0f, Mathf.Sqrt(0.75f), Mathf.Sqrt(0.75f), 0f, -Mathf.Sqrt(0.75f), -Mathf.Sqrt(0.75f)
        };

        [DontOverride]
        public bool m_FlatTop;

        public override int m_RotationAngle => 60;

        public static Vector3 TilemapPositionToWorldPosition(Vector3Int tilemapPosition)
        {
            float x = tilemapPosition.x + (tilemapPosition.y % 2 != 0 ? 0.5f : 0f);
            float y = tilemapPosition.y * s_TilemapToWorldYScale;
            return new Vector3(x, y, 0f);
        }

        public static Vector3Int WorldPositionToTilemapPosition(Vector3 worldPosition)
        {
            int y = Mathf.RoundToInt(worldPosition.y * s_InvTilemapToWorldYScale);
            int x = (y % 2 != 0)
                ? Mathf.RoundToInt(worldPosition.x - 0.5f)
                : Mathf.RoundToInt(worldPosition.x);
            return new Vector3Int(x, y, 0);
        }

        public override Vector3Int GetOffsetPosition(Vector3Int position, Vector3Int offset)
        {
            Vector3Int result = position + offset;
            if (offset.y % 2 != 0 && position.y % 2 != 0)
                result.x += 1;
            return result;
        }

        public override Vector3Int GetOffsetPositionReverse(Vector3Int position, Vector3Int offset)
        {
            return GetOffsetPosition(position, GetRotatedPosition(offset, 180));
        }

        public override Vector3Int GetRotatedPosition(Vector3Int position, int rotation)
        {
            if (rotation == 0)
                return position;

            Vector3 world = TilemapPositionToWorldPosition(position);
            float cos;
            float sin;

            int signedDeg = m_FlatTop ? rotation : -rotation;
            int modDeg = signedDeg % 360;
            if (modDeg < 0)
                modDeg += 360;

            if (modDeg % 60 == 0)
            {
                int idx = modDeg / 60;
                cos = s_CosTable[idx];
                sin = s_SinTable[idx];
            }
            else
            {
                float rad = signedDeg * Mathf.Deg2Rad;
                cos = Mathf.Cos(rad);
                sin = Mathf.Sin(rad);
            }

            float rx = world.x * cos - world.y * sin;
            float ry = world.x * sin + world.y * cos;
            return WorldPositionToTilemapPosition(new Vector3(rx, ry, 0f));
        }

        public override Vector3Int GetMirroredPosition(Vector3Int position, bool mirrorX, bool mirrorY)
        {
            if (!mirrorX && !mirrorY)
                return position;

            Vector3 world = TilemapPositionToWorldPosition(position);
            if (m_FlatTop)
            {
                if (mirrorX) world.y = -world.y;
                if (mirrorY) world.x = -world.x;
            }
            else
            {
                if (mirrorX) world.x = -world.x;
                if (mirrorY) world.y = -world.y;
            }

            return WorldPositionToTilemapPosition(world);
        }
    }
}
