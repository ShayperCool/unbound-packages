// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace UnityEditor.Tilemaps
{
    [CustomGridBrush(true, false, false, "Group Brush")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/GroupBrush.html")]
    public class GroupBrush : GridBrush
    {
        [SerializeField]
        private Vector3Int m_Gap = Vector3Int.one;
        [SerializeField]
        private Vector3Int m_Limit = Vector3Int.one * 3;

        public Vector3Int gap
        {
            get => m_Gap;
            set => m_Gap = ClampNonNegative(value);
        }

        public Vector3Int limit
        {
            get => m_Limit;
            set => m_Limit = ClampNonNegative(value);
        }

        private static Vector3Int ClampNonNegative(Vector3Int v)
        {
            return new Vector3Int(
                v.x < 0 ? 0 : v.x,
                v.y < 0 ? 0 : v.y,
                v.z < 0 ? 0 : v.z);
        }

        public override void Pick(GridLayout grid, GameObject brushTarget, BoundsInt position, Vector3Int pickStart)
        {
            if (position.size.x > 1 || position.size.y > 1 || position.size.z > 1)
            {
                base.Pick(grid, brushTarget, position, pickStart);
                return;
            }

            if (brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            Vector3Int origin = position.position;
            if (tilemap.GetTile(origin) == null)
            {
                base.Pick(grid, brushTarget, position, pickStart);
                return;
            }

            Vector3Int minLimit = origin - m_Limit;
            Vector3Int maxLimit = origin + m_Limit;

            HashSet<Vector3Int> visited = new HashSet<Vector3Int>();
            Queue<Vector3Int> queue = new Queue<Vector3Int>();
            visited.Add(origin);
            queue.Enqueue(origin);

            Vector3Int minPos = origin;
            Vector3Int maxPos = origin;

            while (queue.Count > 0)
            {
                Vector3Int cur = queue.Dequeue();
                for (int dz = -m_Gap.z; dz <= m_Gap.z; dz++)
                {
                    for (int dy = -m_Gap.y; dy <= m_Gap.y; dy++)
                    {
                        for (int dx = -m_Gap.x; dx <= m_Gap.x; dx++)
                        {
                            if (dx == 0 && dy == 0 && dz == 0)
                                continue;

                            Vector3Int next = new Vector3Int(cur.x + dx, cur.y + dy, cur.z + dz);
                            if (next.x < minLimit.x || next.x > maxLimit.x ||
                                next.y < minLimit.y || next.y > maxLimit.y ||
                                next.z < minLimit.z || next.z > maxLimit.z)
                            {
                                continue;
                            }

                            if (visited.Contains(next))
                                continue;

                            if (tilemap.GetTile(next) != null)
                            {
                                visited.Add(next);
                                queue.Enqueue(next);

                                if (next.x < minPos.x) minPos.x = next.x;
                                if (next.y < minPos.y) minPos.y = next.y;
                                if (next.z < minPos.z) minPos.z = next.z;
                                if (next.x > maxPos.x) maxPos.x = next.x;
                                if (next.y > maxPos.y) maxPos.y = next.y;
                                if (next.z > maxPos.z) maxPos.z = next.z;
                            }
                        }
                    }
                }
            }

            Vector3Int newSize = maxPos - minPos + Vector3Int.one;
            Vector3Int newPivot = origin - minPos;
            UpdateSizeAndPivot(newSize, newPivot);

            foreach (Vector3Int cellPos in visited)
            {
                Vector3Int local = cellPos - minPos;
                SetTile(local, tilemap.GetTile(cellPos));
                SetMatrix(local, tilemap.GetTransformMatrix(cellPos));
                SetColor(local, tilemap.GetColor(cellPos));
            }
        }
    }

    [CustomEditor(typeof(GroupBrush))]
    public class GroupBrushEditor : GridBrushEditor
    {
        private Texture2D m_Icon;

        public override Texture2D icon
        {
            get
            {
                if (m_Icon == null)
                {
                    string file = EditorGUIUtility.isProSkin ? "d_GroupBrush.png" : "GroupBrush.png";
                    m_Icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unbound.2d.tilemap.extras/Editor/Brushes/GroupBrush/" + file);
                }
                return m_Icon;
            }
        }
    }
}
