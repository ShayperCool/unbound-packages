#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Tilemaps;

namespace UnityEditor.Tilemaps
{
    [MovedFrom(true, "UnityEditor", "UnityEditor")]
    public class GridBrush : GridBrushBase
    {
        private static readonly Matrix4x4 s_FlipXScale = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
        private static readonly Matrix4x4 s_FlipYScale = Matrix4x4.Scale(new Vector3(1f, -1f, 1f));
        private static readonly Matrix4x4 s_Rot180Z = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 180f));
        private static readonly Matrix4x4 s_FlipXRot180 = s_Rot180Z * s_FlipXScale;
        private static readonly Matrix4x4 s_FlipYRot180 = s_Rot180Z * s_FlipYScale;
        private static readonly Matrix4x4 s_RotCW90 = new Matrix4x4(
            new Vector4(0f, -1f, 0f, 0f),
            new Vector4(1f, 0f, 0f, 0f),
            new Vector4(0f, 0f, 1f, 0f),
            new Vector4(0f, 0f, 0f, 1f));
        private static readonly Matrix4x4 s_RotCCW90 = new Matrix4x4(
            new Vector4(0f, 1f, 0f, 0f),
            new Vector4(-1f, 0f, 0f, 0f),
            new Vector4(0f, 0f, 1f, 0f),
            new Vector4(0f, 0f, 0f, 1f));
        private static readonly Matrix4x4 s_RotCW60 = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -60f));
        private static readonly Matrix4x4 s_RotCCW60 = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 60f));

        [SerializeField]
        [HideInInspector]
        private BrushCell[] m_Cells;

        [SerializeField]
        [HideInInspector]
        private Vector3Int m_Size;

        [SerializeField]
        [HideInInspector]
        private Vector3Int m_Pivot;

        [SerializeField]
        [HideInInspector]
        private bool m_CanChangeZPosition;

        [SerializeField]
        private bool m_FloodFillContiguousOnly = true;

        [SerializeField]
        [HideInInspector]
        private GridLayout.CellLayout m_LastPickedLayout = GridLayout.CellLayout.Rectangle;

        [SerializeField]
        [HideInInspector]
        private GridLayout.CellSwizzle m_LastPickedCellSwizzle = GridLayout.CellSwizzle.XYZ;

        [SerializeField]
        [HideInInspector]
        private Vector3 m_LastPickedCellSize = Vector3.one;

        [SerializeField]
        [HideInInspector]
        private Vector3 m_LastPickedCellGap = Vector3.zero;

        [NonSerialized]
        private TileChangeData[] m_TileChangeDataArray;

        [NonSerialized]
        private BrushCell[] m_ScratchCells;

        [NonSerialized]
        private Vector3Int m_SavedSize;

        [NonSerialized]
        private Vector3Int m_SavedPivot;

        [NonSerialized]
        private BrushCell[] m_SavedCells;

        [NonSerialized]
        private bool m_HasSavedState;

        public Vector3Int size
        {
            get => m_Size;
            set
            {
                m_Size = value;
                SizeUpdated();
            }
        }

        public Vector3Int pivot
        {
            get => m_Pivot;
            set => m_Pivot = value;
        }

        public BrushCell[] cells => m_Cells;

        public int cellCount => m_Cells != null ? m_Cells.Length : 0;

        public bool canChangeZPosition
        {
            get => m_CanChangeZPosition;
            set => m_CanChangeZPosition = value;
        }

        public GridLayout.CellLayout lastPickedCellLayout => m_LastPickedLayout;

        public GridLayout.CellSwizzle lastPickedCellSwizzle => m_LastPickedCellSwizzle;

        public Vector3 lastPickedCellSize => m_LastPickedCellSize;

        public Vector3 lastPickedCellGap => m_LastPickedCellGap;

        public GridBrush()
        {
            Init(Vector3Int.one, Vector3Int.zero);
        }

        public void Init(Vector3Int newSize)
        {
            Init(newSize, Vector3Int.zero);
        }

        public void Init(Vector3Int newSize, Vector3Int newPivot)
        {
            m_Size = newSize;
            m_Pivot = newPivot;
            SizeUpdated();
        }

        public void UpdateSizeAndPivot(Vector3Int newSize, Vector3Int newPivot)
        {
            m_Size = newSize;
            m_Pivot = newPivot;
            SizeUpdated();
        }

        public void Reset()
        {
            UpdateSizeAndPivot(Vector3Int.one, Vector3Int.zero);
        }

        private void SizeUpdated()
        {
            int count = (m_Size.x > 0 && m_Size.y > 0 && m_Size.z > 0)
                ? m_Size.x * m_Size.y * m_Size.z
                : 0;
            m_Cells = new BrushCell[count];
            for (int i = 0; i < count; i++)
                m_Cells[i] = new BrushCell();
        }

        public int GetCellIndex(int x, int y, int z)
        {
            return x + m_Size.x * y + m_Size.x * m_Size.y * z;
        }

        public int GetCellIndex(Vector3Int brushPosition)
        {
            return GetCellIndex(brushPosition.x, brushPosition.y, brushPosition.z);
        }

        public int GetCellIndex(int x, int y, int z, int sizex, int sizey, int sizez)
        {
            return x + sizex * y + sizex * sizey * z;
        }

        public int GetCellIndexWrapAround(int x, int y, int z)
        {
            int sx = m_Size.x;
            int sy = m_Size.y;
            int sz = m_Size.z;
            int wx = x % sx;
            if (wx < 0) wx += sx;
            int wy = y % sy;
            if (wy < 0) wy += sy;
            int wz = z % sz;
            if (wz < 0) wz += sz;
            return wx + sx * wy + sx * sy * wz;
        }

        private void ValidateCellPosition(Vector3Int position)
        {
            if (position.x < 0 || position.x >= m_Size.x ||
                position.y < 0 || position.y >= m_Size.y ||
                position.z < 0 || position.z >= m_Size.z)
            {
                throw new ArgumentException("Position is out of bounds for the current brush size.", nameof(position));
            }
        }

        public void SetTile(Vector3Int position, TileBase tile)
        {
            ValidateCellPosition(position);
            m_Cells[GetCellIndex(position)].tile = tile;
        }

        public void SetMatrix(Vector3Int position, Matrix4x4 matrix)
        {
            ValidateCellPosition(position);
            m_Cells[GetCellIndex(position)].matrix = matrix;
        }

        public void SetColor(Vector3Int position, Color color)
        {
            ValidateCellPosition(position);
            m_Cells[GetCellIndex(position)].color = color;
        }

        public override void Paint(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            Vector3Int min = position - m_Pivot;
            BoxFill(gridLayout, brushTarget, new BoundsInt(min, m_Size));
        }

        public override void Erase(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            Vector3Int min = position - m_Pivot;
            BoxErase(gridLayout, brushTarget, new BoundsInt(min, m_Size));
        }

        public override void BoxFill(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            if (brushTarget == null || m_Cells == null || m_Cells.Length == 0)
                return;

            int sx = m_Size.x;
            int sy = m_Size.y;
            int sz = m_Size.z;
            if (sx <= 0 || sy <= 0 || sz <= 0)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            int minX = position.xMin;
            int minY = position.yMin;
            int minZ = position.zMin;
            int maxX = position.xMax;
            int maxY = position.yMax;
            int maxZ = position.zMax;
            int dx = maxX - minX;
            int dy = maxY - minY;
            int dz = maxZ - minZ;
            if (dx <= 0 || dy <= 0 || dz <= 0)
                return;

            bool anyNonNull = false;
            bool anyNull = false;
            int brushLen = m_Cells.Length;
            for (int i = 0; i < brushLen; i++)
            {
                BrushCell c = m_Cells[i];
                if (c != null && c.tile != null)
                    anyNonNull = true;
                else
                    anyNull = true;
            }

            if (!anyNonNull)
                return;

            int sxy = sx * sy;
            int count;
            if (!anyNull)
            {
                count = dx * dy * dz;
            }
            else
            {
                count = 0;
                for (int z = 0; z < dz; z++)
                {
                    int wz = (z % sz) * sxy;
                    for (int y = 0; y < dy; y++)
                    {
                        int wy = wz + (y % sy) * sx;
                        for (int x = 0; x < dx; x++)
                        {
                            BrushCell cell = m_Cells[wy + (x % sx)];
                            if (cell != null && cell.tile != null)
                                count++;
                        }
                    }
                }
                if (count == 0)
                    return;
            }

            TileChangeData[] changes = m_TileChangeDataArray;
            if (changes == null || changes.Length != count)
            {
                changes = new TileChangeData[count];
                m_TileChangeDataArray = changes;
            }

            int writeIdx = 0;
            for (int z = 0; z < dz; z++)
            {
                int wz = (z % sz) * sxy;
                int pz = minZ + z;
                for (int y = 0; y < dy; y++)
                {
                    int wy = wz + (y % sy) * sx;
                    int py = minY + y;
                    for (int x = 0; x < dx; x++)
                    {
                        BrushCell cell = m_Cells[wy + (x % sx)];
                        if (cell == null || cell.tile == null)
                            continue;

                        changes[writeIdx++] = new TileChangeData
                        {
                            position = new Vector3Int(minX + x, py, pz),
                            tile = cell.tile,
                            color = cell.color,
                            transform = cell.matrix
                        };
                    }
                }
            }

            tilemap.SetTiles(changes, false);
        }

        public override void BoxErase(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            if (brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            int minX = position.xMin;
            int minY = position.yMin;
            int minZ = position.zMin;
            int dx = position.xMax - minX;
            int dy = position.yMax - minY;
            int dz = position.zMax - minZ;
            int count = dx * dy * dz;
            if (dx <= 0 || dy <= 0 || dz <= 0 || count <= 0)
                return;

            TileChangeData[] changes = m_TileChangeDataArray;
            if (changes == null || changes.Length != count)
            {
                changes = new TileChangeData[count];
                m_TileChangeDataArray = changes;
            }

            Matrix4x4 identity = Matrix4x4.identity;
            Color white = Color.white;
            int writeIdx = 0;
            for (int z = 0; z < dz; z++)
            {
                int pz = minZ + z;
                for (int y = 0; y < dy; y++)
                {
                    int py = minY + y;
                    for (int x = 0; x < dx; x++)
                    {
                        changes[writeIdx++] = new TileChangeData
                        {
                            position = new Vector3Int(minX + x, py, pz),
                            tile = null,
                            color = white,
                            transform = identity
                        };
                    }
                }
            }

            tilemap.SetTiles(changes, false);
        }

        public override void FloodFill(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            if (cellCount == 0 || brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            TileBase fillTile = m_Cells[0]?.tile;
            if (m_FloodFillContiguousOnly)
            {
                tilemap.FloodFill(position, fillTile);
            }
            else
            {
                TileBase existing = tilemap.GetTile(position);
                if (existing != null && existing != fillTile)
                    tilemap.SwapTile(existing, fillTile);
                else
                    tilemap.FloodFill(position, fillTile);
            }
        }

        public override void Pick(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, Vector3Int pickStart)
        {
            Reset();
            int sizeX = Math.Max(0, position.size.x);
            int sizeY = Math.Max(0, position.size.y);
            UpdateSizeAndPivot(new Vector3Int(sizeX, sizeY, 1), new Vector3Int(pickStart.x, pickStart.y, 0));

            if (gridLayout != null)
            {
                m_LastPickedLayout = gridLayout.cellLayout;
                m_LastPickedCellSize = gridLayout.cellSize;
                m_LastPickedCellGap = gridLayout.cellGap;
                m_LastPickedCellSwizzle = gridLayout.cellSwizzle;
            }

            if (brushTarget == null || sizeX <= 0 || sizeY <= 0)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            int minX = position.xMin;
            int minY = position.yMin;
            int minZ = position.zMin;
            int maxZ = position.zMax;
            for (int z = minZ; z < maxZ; z++)
            {
                for (int y = 0; y < sizeY; y++)
                {
                    int wy = y * sizeX;
                    int ty = minY + y;
                    for (int x = 0; x < sizeX; x++)
                    {
                        var tilePos = new Vector3Int(minX + x, ty, z);
                        BrushCell cell = m_Cells[wy + x];
                        cell.tile = tilemap.GetTile(tilePos);
                        cell.matrix = tilemap.GetTransformMatrix(tilePos);
                        cell.color = tilemap.GetColor(tilePos);
                    }
                }
            }
        }

        public override void MoveStart(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            if (brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            if (!m_HasSavedState)
            {
                m_SavedSize = m_Size;
                m_SavedPivot = m_Pivot;
                m_SavedCells = m_Cells;
                m_HasSavedState = true;
            }

            int sizeX = Math.Max(0, position.size.x);
            int sizeY = Math.Max(0, position.size.y);
            UpdateSizeAndPivot(new Vector3Int(sizeX, sizeY, 1), Vector3Int.zero);

            int minX = position.xMin;
            int minY = position.yMin;
            int minZ = position.zMin;
            int maxZ = position.zMax;
            for (int z = minZ; z < maxZ; z++)
            {
                for (int y = 0; y < sizeY; y++)
                {
                    int wy = y * sizeX;
                    int ty = minY + y;
                    for (int x = 0; x < sizeX; x++)
                    {
                        var tilePos = new Vector3Int(minX + x, ty, z);
                        BrushCell cell = m_Cells[wy + x];
                        cell.tile = tilemap.GetTile(tilePos);
                        cell.matrix = tilemap.GetTransformMatrix(tilePos);
                        cell.color = tilemap.GetColor(tilePos);
                        tilemap.SetTile(tilePos, null);
                    }
                }
            }
        }

        public override void MoveEnd(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            Paint(gridLayout, brushTarget, position.min);
            Reset();

            if (m_HasSavedState)
            {
                m_Size = m_SavedSize;
                m_Pivot = m_SavedPivot;
                m_Cells = m_SavedCells;
                m_SavedCells = null;
                m_HasSavedState = false;
            }
        }

        public override void Flip(FlipAxis flip, GridLayout.CellLayout layout)
        {
            if (m_Cells == null || m_Cells.Length == 0 || m_Size.x <= 0 || m_Size.y <= 0 || m_Size.z <= 0)
                return;

            int sx = m_Size.x;
            int sy = m_Size.y;
            int sz = m_Size.z;
            int sxy = sx * sy;
            int count = m_Cells.Length;

            BrushCell[] dst = m_ScratchCells;
            if (dst == null || dst.Length != count)
                dst = new BrushCell[count];

            bool isHex = layout == GridLayout.CellLayout.Hexagon;

            if (flip == FlipAxis.X)
            {
                for (int z = 0; z < sz; z++)
                {
                    int zOff = z * sxy;
                    for (int y = 0; y < sy; y++)
                    {
                        int rowOff = zOff + y * sx;
                        for (int x = 0; x < sx; x++)
                        {
                            BrushCell cell = m_Cells[rowOff + x];
                            cell.matrix = FlipCellMatrix(cell.matrix, true, isHex);
                            dst[rowOff + (sx - x - 1)] = cell;
                        }
                    }
                }
                m_Pivot = new Vector3Int(sx - m_Pivot.x - 1, m_Pivot.y, m_Pivot.z);
            }
            else
            {
                for (int z = 0; z < sz; z++)
                {
                    int zOff = z * sxy;
                    for (int y = 0; y < sy; y++)
                    {
                        int srcRow = zOff + y * sx;
                        int dstRow = zOff + (sy - y - 1) * sx;
                        for (int x = 0; x < sx; x++)
                        {
                            BrushCell cell = m_Cells[srcRow + x];
                            cell.matrix = FlipCellMatrix(cell.matrix, false, isHex);
                            dst[dstRow + x] = cell;
                        }
                    }
                }
                m_Pivot = new Vector3Int(m_Pivot.x, sy - m_Pivot.y - 1, m_Pivot.z);
            }

            m_ScratchCells = m_Cells;
            m_Cells = dst;
        }

        private static Matrix4x4 FlipCellMatrix(Matrix4x4 oldMatrix, bool flipX, bool isHexagon)
        {
            if (isHexagon)
            {
                float det = oldMatrix.m00 * (oldMatrix.m11 * oldMatrix.m22 - oldMatrix.m12 * oldMatrix.m21)
                          - oldMatrix.m01 * (oldMatrix.m10 * oldMatrix.m22 - oldMatrix.m12 * oldMatrix.m20)
                          + oldMatrix.m02 * (oldMatrix.m10 * oldMatrix.m21 - oldMatrix.m11 * oldMatrix.m20);

                // Extract scale magnitude & reflection signs along X/Y
                Vector3 translation = new Vector3(oldMatrix.m03, oldMatrix.m13, oldMatrix.m23);
                Vector3 lossy = oldMatrix.lossyScale;
                Matrix4x4 pureRotMatrix = oldMatrix;
                if (det < 0f)
                {
                    pureRotMatrix = oldMatrix * s_FlipXScale;
                }
                Vector3 euler = pureRotMatrix.rotation.eulerAngles;
                if (Mathf.Approximately(euler.x, 0f) && Mathf.Approximately(euler.y, 0f))
                {
                    float newZ = (360f - euler.z) % 360f;
                    if (newZ < 0f) newZ += 360f;
                    Vector3 newScale = new Vector3(
                        flipX ? -lossy.x : lossy.x,
                        flipX ? lossy.y : -lossy.y,
                        lossy.z);
                    return Matrix4x4.TRS(translation, Quaternion.Euler(0f, 0f, newZ), newScale);
                }

                return oldMatrix * (flipX ? s_FlipXScale : s_FlipYScale);
            }

            // Fast path for axis-aligned (diagonal + translation) matrices where m22 > 0:
            // rotation is guaranteed to be identity (0,0,0,1) or 180° Z (0,0,1,0), both having q.x+q.y+q.z+q.w == 1.
            if (oldMatrix.m01 == 0f && oldMatrix.m10 == 0f &&
                oldMatrix.m02 == 0f && oldMatrix.m20 == 0f &&
                oldMatrix.m12 == 0f && oldMatrix.m21 == 0f &&
                oldMatrix.m22 > 0f)
            {
                return oldMatrix * (flipX ? s_FlipXScale : s_FlipYScale);
            }

            Quaternion q = oldMatrix.rotation;
            if (Mathf.Approximately(q.x + q.y + q.z + q.w, 1.0f))
                return oldMatrix * (flipX ? s_FlipXScale : s_FlipYScale);

            return oldMatrix * (flipX ? s_FlipXRot180 : s_FlipYRot180);
        }

        public override void Rotate(RotationDirection direction, GridLayout.CellLayout layout)
        {
            if (m_Cells == null || m_Cells.Length == 0 || m_Size.x <= 0 || m_Size.y <= 0 || m_Size.z <= 0)
                return;

            if (layout == GridLayout.CellLayout.Hexagon)
            {
                RotateHexagon(direction);
                return;
            }

            int oldX = m_Size.x;
            int oldY = m_Size.y;
            int oldZ = m_Size.z;
            int oldXY = oldX * oldY;
            int newX = oldY;
            int newY = oldX;
            int newXY = newX * newY;
            int count = m_Cells.Length;

            BrushCell[] dst = m_ScratchCells;
            if (dst == null || dst.Length != count)
                dst = new BrushCell[count];

            bool cw = direction == RotationDirection.Clockwise;
            for (int z = 0; z < oldZ; z++)
            {
                int srcZ = z * oldXY;
                int dstZ = z * newXY;
                for (int y = 0; y < oldY; y++)
                {
                    int srcRow = srcZ + y * oldX;
                    for (int x = 0; x < oldX; x++)
                    {
                        BrushCell cell = m_Cells[srcRow + x];
                        int nx = cw ? y : (oldY - y - 1);
                        int ny = cw ? (oldX - x - 1) : x;
                        cell.matrix = RotateCellMatrix(cell.matrix, cw, false);
                        dst[dstZ + ny * newX + nx] = cell;
                    }
                }
            }

            int px = m_Pivot.x;
            int py = m_Pivot.y;
            m_Pivot = new Vector3Int(
                cw ? py : (oldY - py - 1),
                cw ? (oldX - px - 1) : px,
                m_Pivot.z);
            m_Size = new Vector3Int(newX, newY, oldZ);

            m_ScratchCells = m_Cells;
            m_Cells = dst;
        }

        private void RotateHexagon(RotationDirection direction)
        {
            int oldX = m_Size.x;
            int oldY = m_Size.y;
            int oldZ = m_Size.z;
            int oldXY = oldX * oldY;
            bool cw = direction == RotationDirection.Clockwise;

            OffsetToCube(m_Pivot.x, m_Pivot.y, out int pivotCx, out int pivotCy, out int pivotCz);

            // First pass: find minimum rotated cube Z across pivot (0,0,0) and all non-null-tile cells.
            // Shifting in cube space by (0, +minZ, -minZ) guarantees every cz' >= 0 without distorting
            // odd-r row parity when converting back to offset coordinates.
            int minCubeZ = 0;
            for (int z = 0; z < oldZ; z++)
            {
                int srcZ = z * oldXY;
                for (int y = 0; y < oldY; y++)
                {
                    int srcRow = srcZ + y * oldX;
                    for (int x = 0; x < oldX; x++)
                    {
                        BrushCell cell = m_Cells[srcRow + x];
                        if (cell == null || cell.tile == null)
                            continue;

                        RotateHexCube(x, y, pivotCx, pivotCy, pivotCz, cw, out _, out int rz);
                        if (rz < minCubeZ) minCubeZ = rz;
                    }
                }
            }

            // Second pass: convert cube-shifted coordinates to odd-r offset and compute tight X/Y bounds.
            CubeToOffset(0, -minCubeZ, out int pivotOx, out int pivotOy);
            int minOx = pivotOx, maxOx = pivotOx;
            int minOy = pivotOy, maxOy = pivotOy;

            for (int z = 0; z < oldZ; z++)
            {
                int srcZ = z * oldXY;
                for (int y = 0; y < oldY; y++)
                {
                    int srcRow = srcZ + y * oldX;
                    for (int x = 0; x < oldX; x++)
                    {
                        BrushCell cell = m_Cells[srcRow + x];
                        if (cell == null || cell.tile == null)
                            continue;

                        RotateHexCube(x, y, pivotCx, pivotCy, pivotCz, cw, out int rx, out int rz);
                        CubeToOffset(rx, rz - minCubeZ, out int ox, out int oy);
                        if (ox < minOx) minOx = ox;
                        if (ox > maxOx) maxOx = ox;
                        if (oy < minOy) minOy = oy;
                        if (oy > maxOy) maxOy = oy;
                    }
                }
            }

            int newX = maxOx - minOx + 1;
            int newY = maxOy - minOy + 1;
            int newXY = newX * newY;
            int newCount = newXY * oldZ;

            var newCells = new BrushCell[newCount];
            for (int i = 0; i < newCount; i++)
                newCells[i] = new BrushCell();

            for (int z = 0; z < oldZ; z++)
            {
                int srcZ = z * oldXY;
                int dstZ = z * newXY;
                for (int y = 0; y < oldY; y++)
                {
                    int srcRow = srcZ + y * oldX;
                    for (int x = 0; x < oldX; x++)
                    {
                        BrushCell cell = m_Cells[srcRow + x];
                        if (cell == null || cell.tile == null)
                            continue;

                        RotateHexCube(x, y, pivotCx, pivotCy, pivotCz, cw, out int rx, out int rz);
                        CubeToOffset(rx, rz - minCubeZ, out int ox, out int oy);
                        cell.matrix = RotateCellMatrix(cell.matrix, cw, true);
                        int dx = ox - minOx;
                        int dy = oy - minOy;
                        newCells[dstZ + dy * newX + dx] = cell;
                    }
                }
            }

            m_Size = new Vector3Int(newX, newY, oldZ);
            m_Pivot = new Vector3Int(pivotOx - minOx, pivotOy - minOy, m_Pivot.z);
            m_Cells = newCells;
            m_ScratchCells = null;
        }

        private static void OffsetToCube(int x, int y, out int cx, out int cy, out int cz)
        {
            cx = x - (y - (y & 1)) / 2;
            cz = y;
            cy = -cx - cz;
        }

        private static void CubeToOffset(int cx, int cz, out int ox, out int oy)
        {
            ox = cx + (cz - (cz & 1)) / 2;
            oy = cz;
        }

        private static void RotateHexCube(
            int x, int y,
            int pivotCx, int pivotCy, int pivotCz,
            bool cw,
            out int rx, out int rz)
        {
            OffsetToCube(x, y, out int cx, out int cy, out int cz);
            int dx = cx - pivotCx;
            int dy = cy - pivotCy;
            int dz = cz - pivotCz;

            if (cw)
            {
                rx = -dy;
                rz = -dx;
            }
            else
            {
                rx = -dz;
                rz = -dy;
            }
        }

        private static Matrix4x4 RotateCellMatrix(Matrix4x4 oldMatrix, bool cw, bool isHex)
        {
            // Odd reflection parity in XY flips rotation handedness:
            // det2D of upper-left 2x2 is negative iff (lossyScale.x < 0) ^ (lossyScale.y < 0).
            float det2 = oldMatrix.m00 * oldMatrix.m11 - oldMatrix.m01 * oldMatrix.m10;
            bool oddReflection = det2 < 0f;
            bool effectiveCw = oddReflection ? !cw : cw;

            if (isHex)
                return oldMatrix * (effectiveCw ? s_RotCW60 : s_RotCCW60);
            return oldMatrix * (effectiveCw ? s_RotCW90 : s_RotCCW90);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 0;
                hash = hash * 33 + m_Size.GetHashCode();
                hash = hash * 33 + m_Pivot.GetHashCode();
                if (m_Cells != null)
                {
                    for (int i = 0; i < m_Cells.Length; i++)
                    {
                        BrushCell cell = m_Cells[i];
                        hash = hash * 33 + (cell != null ? cell.GetHashCode() : 0);
                    }
                }
                return hash;
            }
        }

        [Serializable]
        public class BrushCell
        {
            [SerializeField]
            private TileBase m_Tile;

            [SerializeField]
            private Matrix4x4 m_Matrix = Matrix4x4.identity;

            [SerializeField]
            private Color m_Color = Color.white;

            public TileBase tile
            {
                get => m_Tile;
                set => m_Tile = value;
            }

            public Matrix4x4 matrix
            {
                get => m_Matrix;
                set => m_Matrix = value;
            }

            public Color color
            {
                get => m_Color;
                set => m_Color = value;
            }

            public BrushCell()
            {
                m_Tile = null;
                m_Matrix = Matrix4x4.identity;
                m_Color = Color.white;
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = m_Tile != null ? m_Tile.GetInstanceID() : 0;
                    hash = hash * 33 + m_Matrix.GetHashCode();
                    hash = hash * 33 + m_Matrix.rotation.GetHashCode();
                    hash = hash * 33 + m_Color.GetHashCode();
                    return hash;
                }
            }
        }
    }
}
#endif
