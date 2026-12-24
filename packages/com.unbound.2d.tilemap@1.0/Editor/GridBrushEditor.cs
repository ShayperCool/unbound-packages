#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace UnityEditor.Tilemaps
{
    [CustomEditor(typeof(GridBrush))]
    [MovedFrom(true, "UnityEditor", "UnityEditor")]
    public class GridBrushEditor : GridBrushEditorBase
    {
        public enum ModifyCells
        {
            InsertRow = 0,
            InsertColumn = 1,
            InsertRowBefore = 2,
            InsertColumnBefore = 3,
            DeleteRow = 4,
            DeleteColumn = 5,
            DeleteRowBefore = 6,
            DeleteColumnBefore = 7
        }

        private const string k_DefaultTooltip = "Use this brush to paint and erase Tiles from a Tilemap.";
        private const string k_DefaultIconPath = "Packages/com.unity.2d.tilemap/Editor/Icons/Tilemap.DefaultBrush.png";
        private const string k_EnableFloodFillPreviewPref = "GridBrush.EnableFloodFillPreview";
        private const string k_FloodFillPreviewFillMaxXPref = "GridBrush.FloodFillPreviewFillMaxX";
        private const string k_FloodFillPreviewFillMaxYPref = "GridBrush.FloodFillPreviewFillMaxY";
        private const string k_FloodFillPreviewEraseMaxXPref = "GridBrush.FloodFillPreviewEraseMaxX";
        private const string k_FloodFillPreviewEraseMaxYPref = "GridBrush.FloodFillPreviewEraseMaxY";

        private static Texture2D s_Icon;
        private static bool s_IconAttempted;
        private static Tile s_EmptyPreviewTile;

        private GameObject m_LastBrushTarget;
        private readonly List<BoundsInt> m_LastBoundsList = new List<BoundsInt>();
        private bool m_LastFloodFilled;
        private GridBrush m_CachedBrush;
        private readonly List<GameObject> m_ValidTargetsBuffer = new List<GameObject>();

        public GridBrush brush
        {
            get
            {
                if (!ReferenceEquals(m_CachedBrush, target))
                    m_CachedBrush = target as GridBrush;
                return m_CachedBrush;
            }
        }

        public override bool canChangeZPosition
        {
            get
            {
                GridBrush b = brush;
                return b != null && b.canChangeZPosition;
            }
            set
            {
                GridBrush b = brush;
                if (b != null)
                    b.canChangeZPosition = value;
            }
        }

        public override bool shouldSaveBrushForSelection
        {
            get
            {
                GridBrush b = brush;
                if (b == null)
                    return false;
                GridBrush.BrushCell[] cells = b.cells;
                if (cells == null)
                    return false;
                for (int i = 0; i < cells.Length; i++)
                {
                    GridBrush.BrushCell c = cells[i];
                    if (c != null && c.tile != null)
                        return true;
                }
                return false;
            }
        }

        public override string tooltip => k_DefaultTooltip;

        public override Texture2D icon
        {
            get
            {
                if (!s_IconAttempted)
                {
                    s_IconAttempted = true;
                    s_Icon = AssetDatabase.LoadAssetAtPath<Texture2D>(k_DefaultIconPath);
                }
                return s_Icon;
            }
        }

        public override GameObject[] validTargets
        {
            get
            {
                StageHandle stageHandle = StageUtility.GetCurrentStageHandle();
                Tilemap[] tilemaps = stageHandle.FindComponentsOfType<Tilemap>();
                m_ValidTargetsBuffer.Clear();
                if (tilemaps != null)
                {
                    for (int i = 0; i < tilemaps.Length; i++)
                    {
                        Tilemap tm = tilemaps[i];
                        if (tm == null)
                            continue;
                        GameObject go = tm.gameObject;
                        if (go == null)
                            continue;
                        if (!go.scene.isLoaded || !go.activeInHierarchy)
                            continue;
                        if ((go.hideFlags & HideFlags.NotEditable) != 0)
                            continue;
                        m_ValidTargetsBuffer.Add(go);
                    }
                }
                return m_ValidTargetsBuffer.ToArray();
            }
        }

        public GridBrushEditor()
        {
        }

        protected virtual void OnEnable()
        {
            Undo.undoRedoPerformed += ClearPreview;
        }

        protected virtual void OnDisable()
        {
            Undo.undoRedoPerformed -= ClearPreview;
            ClearPreview();
            m_CachedBrush = null;
        }

        public override void OnMouseLeave()
        {
            ClearPreview();
        }

        public override void OnToolDeactivated(GridBrushBase.Tool tool)
        {
            ClearPreview();
        }

        public override void RegisterUndo(GameObject brushTarget, GridBrushBase.Tool tool)
        {
            if (brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            Undo.RegisterCompleteObjectUndo(new Object[] { tilemap, tilemap.gameObject }, tool.ToString());
        }

        private void RecordPreviewTarget(GameObject brushTarget, BoundsInt bounds, bool isFloodFill)
        {
            if (!ReferenceEquals(m_LastBrushTarget, brushTarget) && (m_LastBoundsList.Count > 0 || m_LastFloodFilled))
                ClearPreview();

            m_LastBrushTarget = brushTarget;
            if (isFloodFill)
                m_LastFloodFilled = true;
            else
                m_LastBoundsList.Add(bounds);
        }

        public virtual void PaintPreview(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            GridBrush b = brush;
            if (b == null || brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            Vector3Int min = position - b.pivot;
            Vector3Int bSize = b.size;
            BoundsInt bounds = new BoundsInt(min, bSize);
            GridBrush.BrushCell[] cells = b.cells;
            if (cells == null || cells.Length == 0 || bSize.x <= 0 || bSize.y <= 0 || bSize.z <= 0)
                return;

            RecordPreviewTarget(brushTarget, bounds, false);

            int sxy = bSize.x * bSize.y;
            for (int z = 0; z < bSize.z; z++)
            {
                int zOff = z * sxy;
                int pz = min.z + z;
                for (int y = 0; y < bSize.y; y++)
                {
                    int rowOff = zOff + y * bSize.x;
                    int py = min.y + y;
                    for (int x = 0; x < bSize.x; x++)
                    {
                        GridBrush.BrushCell cell = cells[rowOff + x];
                        if (cell == null || cell.tile == null)
                            continue;

                        var loc = new Vector3Int(min.x + x, py, pz);
                        tilemap.SetEditorPreviewTile(loc, cell.tile);
                        tilemap.SetEditorPreviewTransformMatrix(loc, cell.matrix);
                        tilemap.SetEditorPreviewColor(loc, cell.color);
                    }
                }
            }
        }

        public virtual void ErasePreview(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            GridBrush b = brush;
            if (b == null || brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            Vector3Int min = position - b.pivot;
            Vector3Int bSize = b.size;
            BoundsInt bounds = new BoundsInt(min, bSize);

            RecordPreviewTarget(brushTarget, bounds, false);

            if (s_EmptyPreviewTile == null)
            {
                s_EmptyPreviewTile = ScriptableObject.CreateInstance<Tile>();
                s_EmptyPreviewTile.hideFlags = HideFlags.HideAndDontSave;
            }

            for (int z = bounds.zMin; z < bounds.zMax; z++)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                {
                    for (int x = bounds.xMin; x < bounds.xMax; x++)
                    {
                        tilemap.SetEditorPreviewTile(new Vector3Int(x, y, z), s_EmptyPreviewTile);
                    }
                }
            }
        }

        public virtual void BoxFillPreview(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            GridBrush b = brush;
            if (b == null || brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            GridBrush.BrushCell[] cells = b.cells;
            Vector3Int bSize = b.size;
            if (cells == null || cells.Length == 0 || bSize.x <= 0 || bSize.y <= 0 || bSize.z <= 0)
                return;

            RecordPreviewTarget(brushTarget, position, false);

            int minX = position.xMin;
            int minY = position.yMin;
            int minZ = position.zMin;
            int dx = position.xMax - minX;
            int dy = position.yMax - minY;
            int dz = position.zMax - minZ;
            int sxy = bSize.x * bSize.y;

            for (int z = 0; z < dz; z++)
            {
                int wz = (z % bSize.z) * sxy;
                int pz = minZ + z;
                for (int y = 0; y < dy; y++)
                {
                    int wy = wz + (y % bSize.y) * bSize.x;
                    int py = minY + y;
                    for (int x = 0; x < dx; x++)
                    {
                        GridBrush.BrushCell cell = cells[wy + (x % bSize.x)];
                        if (cell == null || cell.tile == null)
                            continue;

                        var loc = new Vector3Int(minX + x, py, pz);
                        tilemap.SetEditorPreviewTile(loc, cell.tile);
                        tilemap.SetEditorPreviewTransformMatrix(loc, cell.matrix);
                        tilemap.SetEditorPreviewColor(loc, cell.color);
                    }
                }
            }
        }

        public virtual void FloodFillPreview(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            if (!EditorPrefs.GetBool(k_EnableFloodFillPreviewPref, true))
                return;

            GridBrush b = brush;
            if (b == null || b.cellCount == 0 || brushTarget == null)
                return;

            Tilemap tilemap = brushTarget.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            RecordPreviewTarget(brushTarget, new BoundsInt(position, Vector3Int.one), true);

            TileBase fillTile = b.cells[0]?.tile;
            if (fillTile != null)
            {
                int maxX = EditorPrefs.GetInt(k_FloodFillPreviewFillMaxXPref, 0);
                int maxY = EditorPrefs.GetInt(k_FloodFillPreviewFillMaxYPref, 0);
                if (maxX > 0 && maxY > 0)
                    tilemap.EditorPreviewBoxFill(position, fillTile, position.x - maxX, position.y - maxY, position.x + maxX, position.y + maxY);
                else
                    tilemap.EditorPreviewFloodFill(position, fillTile);
            }
            else
            {
                int maxX = EditorPrefs.GetInt(k_FloodFillPreviewEraseMaxXPref, 0);
                int maxY = EditorPrefs.GetInt(k_FloodFillPreviewEraseMaxYPref, 0);
                if (maxX > 0 && maxY > 0)
                    tilemap.EditorPreviewBoxFill(position, null, position.x - maxX, position.y - maxY, position.x + maxX, position.y + maxY);
                else
                    tilemap.EditorPreviewFloodFill(position, null);
            }
        }

        public virtual void ClearPreview()
        {
            if (m_LastBrushTarget != null)
            {
                Tilemap tilemap = m_LastBrushTarget.GetComponent<Tilemap>();
                if (tilemap != null)
                {
                    if (m_LastFloodFilled)
                    {
                        tilemap.ClearAllEditorPreviewTiles();
                    }
                    else
                    {
                        for (int i = 0; i < m_LastBoundsList.Count; i++)
                        {
                            BoundsInt bounds = m_LastBoundsList[i];
                            for (int z = bounds.zMin; z < bounds.zMax; z++)
                            {
                                for (int y = bounds.yMin; y < bounds.yMax; y++)
                                {
                                    for (int x = bounds.xMin; x < bounds.xMax; x++)
                                    {
                                        tilemap.SetEditorPreviewTile(new Vector3Int(x, y, z), null);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            m_LastBrushTarget = null;
            m_LastBoundsList.Clear();
            m_LastFloodFilled = false;
        }

        public override void OnPaintSceneGUI(
            GridLayout gridLayout,
            GameObject brushTarget,
            BoundsInt position,
            GridBrushBase.Tool tool,
            bool executing)
        {
            if (Event.current != null && Event.current.type == EventType.Layout)
            {
                ClearPreview();
                if (brushTarget != null)
                {
                    switch (tool)
                    {
                        case GridBrushBase.Tool.Paint:
                            PaintPreview(gridLayout, brushTarget, position.min);
                            break;
                        case GridBrushBase.Tool.Erase:
                            ErasePreview(gridLayout, brushTarget, position.min);
                            break;
                        case GridBrushBase.Tool.Box:
                            BoxFillPreview(gridLayout, brushTarget, position);
                            break;
                        case GridBrushBase.Tool.FloodFill:
                            FloodFillPreview(gridLayout, brushTarget, position.min);
                            break;
                    }
                }
            }

            base.OnPaintSceneGUI(gridLayout, brushTarget, position, tool, executing);
        }

        public override void OnSelectionSceneGUI(GridLayout gridLayout, GameObject brushTarget)
        {
            if (gridLayout == null || !GridSelection.active)
                return;

            GridEditorUtility.DrawGridMarquee(gridLayout, GridSelection.position, new Color(1f, 0.65f, 0f, 1f));
        }

        public override void OnSelectionInspectorGUI()
        {
            if (!GridSelection.active || GridSelection.target == null)
                return;

            Tilemap tilemap = GridSelection.target.GetComponent<Tilemap>();
            if (tilemap == null)
                return;

            BoundsInt bounds = GridSelection.position;
            EditorGUILayout.LabelField("Tilemap Selection", bounds.ToString());
        }

        public override Texture2D RenderStaticPreview(string assetPath, Object[] subAssets, int width, int height)
        {
            GridBrush b = brush;
            if (b == null || width <= 0 || height <= 0)
                return null;

            PreviewRenderUtility previewUtility = null;
            GameObject rootGo = null;
            try
            {
                previewUtility = new PreviewRenderUtility();
                rootGo = new GameObject("GridBrushStaticPreview");
                rootGo.hideFlags = HideFlags.HideAndDontSave;
                Grid grid = rootGo.AddComponent<Grid>();
                grid.cellLayout = b.lastPickedCellLayout;
                grid.cellSize = b.lastPickedCellSize;
                grid.cellGap = b.lastPickedCellGap;
                grid.cellSwizzle = b.lastPickedCellSwizzle;

                Tilemap tilemap = rootGo.AddComponent<Tilemap>();
                rootGo.AddComponent<TilemapRenderer>();
                b.Paint(grid, rootGo, Vector3Int.zero);

                previewUtility.AddSingleGO(rootGo);
                previewUtility.BeginStaticPreview(new Rect(0f, 0f, width, height));
                previewUtility.Render(true, true);
                return previewUtility.EndStaticPreview();
            }
            catch
            {
                return null;
            }
            finally
            {
                if (rootGo != null)
                    Object.DestroyImmediate(rootGo);
                if (previewUtility != null)
                    previewUtility.Cleanup();
            }
        }
    }
}
#endif
