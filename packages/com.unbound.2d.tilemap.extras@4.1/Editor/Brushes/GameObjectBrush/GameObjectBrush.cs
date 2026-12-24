// Clean-room implementation for Unbound (MIT License).
// Copyright (c) Unbound Contributors

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEditor.Tilemaps
{
    [CustomGridBrush(true, false, false, "GameObject Brush")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.tilemap.extras@latest/index.html?subfolder=/manual/GameObjectBrush.html")]
    public class GameObjectBrush : GridBrushBase
    {
        [Serializable]
        internal class HiddenGridLayout
        {
            public Vector3 cellSize = Vector3.one;
            public Vector3 cellGap = Vector3.zero;
            public GridLayout.CellLayout cellLayout = GridLayout.CellLayout.Rectangle;
            public GridLayout.CellSwizzle cellSwizzle = GridLayout.CellSwizzle.XYZ;
        }

        [Serializable]
        public class BrushCell
        {
            [SerializeField]
            private GameObject m_GameObject;
            [SerializeField]
            private Vector3 m_Offset = Vector3.zero;
            [SerializeField]
            private Vector3 m_Scale = Vector3.one;
            [SerializeField]
            private Quaternion m_Orientation = Quaternion.identity;

            public GameObject gameObject
            {
                get => m_GameObject;
                set => m_GameObject = value;
            }

            public Vector3 offset
            {
                get => m_Offset;
                set => m_Offset = value;
            }

            public Vector3 scale
            {
                get => m_Scale;
                set => m_Scale = value;
            }

            public Quaternion orientation
            {
                get => m_Orientation;
                set => m_Orientation = value;
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = m_GameObject != null ? m_GameObject.GetInstanceID() : 0;
                    hash = (hash * 397) ^ m_Offset.GetHashCode();
                    hash = (hash * 397) ^ m_Scale.GetHashCode();
                    hash = (hash * 397) ^ m_Orientation.GetHashCode();
                    return hash;
                }
            }
        }

        [SerializeField]
        private BrushCell[] m_Cells;
        [SerializeField]
        private Vector3Int m_Size;
        [SerializeField]
        private Vector3Int m_Pivot;
        [SerializeField]
        [HideInInspector]
        private bool m_CanChangeZPosition;

        [SerializeField]
        [HideInInspector]
        internal HiddenGridLayout hiddenGridLayout = new HiddenGridLayout();

        [HideInInspector]
        public GameObject hiddenGrid;

        public Vector3 m_Anchor = new Vector3(0.5f, 0.5f, 0f);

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

        public int sizeCount => m_Size.x * m_Size.y * m_Size.z;

        public bool canChangeZPosition
        {
            get => m_CanChangeZPosition;
            set => m_CanChangeZPosition = value;
        }

        public GameObjectBrush()
        {
            Init(Vector3Int.one);
        }

        private void OnEnable()
        {
            if (m_Size.x <= 0 || m_Size.y <= 0 || m_Size.z <= 0 || m_Cells == null || m_Cells.Length != sizeCount)
            {
                Init(Vector3Int.one);
            }
            EnsureHiddenGrid();
        }

        private void OnDisable()
        {
            DestroyHiddenGrid();
        }

        private void OnDestroy()
        {
            DestroyHiddenGrid();
        }

        private void EnsureHiddenGrid()
        {
            if (hiddenGrid == null)
            {
                hiddenGrid = new GameObject("(Paint on SceneRoot)");
                hiddenGrid.hideFlags = HideFlags.HideAndDontSave;
                Grid grid = hiddenGrid.AddComponent<Grid>();
                if (hiddenGridLayout != null)
                {
                    grid.cellSize = hiddenGridLayout.cellSize;
                    grid.cellGap = hiddenGridLayout.cellGap;
                    grid.cellLayout = hiddenGridLayout.cellLayout;
                    grid.cellSwizzle = hiddenGridLayout.cellSwizzle;
                }
            }
        }

        private void DestroyHiddenGrid()
        {
            if (hiddenGrid != null)
            {
                DestroyImmediate(hiddenGrid);
                hiddenGrid = null;
            }
        }

        public void Init(Vector3Int size)
        {
            Init(size, Vector3Int.zero);
        }

        public void Init(Vector3Int size, Vector3Int pivot)
        {
            m_Size = size;
            m_Pivot = pivot;
            SizeUpdated();
        }

        public void UpdateSizeAndPivot(Vector3Int size, Vector3Int pivot)
        {
            m_Size = size;
            m_Pivot = pivot;
            SizeUpdated();
        }

        private void SizeUpdated()
        {
            int total = Math.Max(0, m_Size.x * m_Size.y * m_Size.z);
            m_Cells = new BrushCell[total];
            for (int i = 0; i < total; i++)
                m_Cells[i] = new BrushCell();
        }

        public int GetCellIndex(Vector3Int brushPosition)
        {
            return GetCellIndex(brushPosition.x, brushPosition.y, brushPosition.z);
        }

        public int GetCellIndex(int x, int y, int z)
        {
            return x + m_Size.x * y + m_Size.x * m_Size.y * z;
        }

        public int GetCellIndex(int x, int y, int z, int sizex, int sizey, int sizez)
        {
            return x + sizex * y + sizex * sizey * z;
        }

        public int GetCellIndexWrapAround(int x, int y, int z)
        {
            return (x % m_Size.x) + m_Size.x * (y % m_Size.y) + m_Size.x * m_Size.y * (z % m_Size.z);
        }

        private bool ValidateCellPosition(Vector3Int position, out int index)
        {
            if (m_Cells == null ||
                position.x < 0 || position.x >= m_Size.x ||
                position.y < 0 || position.y >= m_Size.y ||
                position.z < 0 || position.z >= m_Size.z)
            {
                index = -1;
                return false;
            }
            index = GetCellIndex(position);
            return index >= 0 && index < m_Cells.Length;
        }

        public void SetGameObject(Vector3Int position, GameObject go)
        {
            if (ValidateCellPosition(position, out int idx))
                m_Cells[idx].gameObject = go;
        }

        public void SetOffset(Vector3Int position, Vector3 offset)
        {
            if (ValidateCellPosition(position, out int idx))
                m_Cells[idx].offset = offset;
        }

        public void SetOrientation(Vector3Int position, Quaternion orientation)
        {
            if (ValidateCellPosition(position, out int idx))
                m_Cells[idx].orientation = orientation;
        }

        public void SetScale(Vector3Int position, Vector3 scale)
        {
            if (ValidateCellPosition(position, out int idx))
                m_Cells[idx].scale = scale;
        }

        public void Reset()
        {
            if (m_Cells != null)
            {
                for (int i = 0; i < m_Cells.Length; i++)
                {
                    BrushCell cell = m_Cells[i];
                    if (cell != null && cell.gameObject != null && !EditorUtility.IsPersistent(cell.gameObject))
                    {
                        DestroyImmediate(cell.gameObject);
                    }
                }
            }
            UpdateSizeAndPivot(Vector3Int.one, Vector3Int.zero);
        }

        public override void Paint(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            if (gridLayout == null)
                return;

            Transform parent = ResolveParent(brushTarget);
            Vector3Int min = position - m_Pivot;
            BoundsInt bounds = new BoundsInt(min, m_Size);
            BoxFill(gridLayout, parent != null ? parent.gameObject : null, bounds);
        }

        public override void BoxFill(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            if (gridLayout == null || m_Cells == null || m_Cells.Length == 0)
                return;

            Transform parent = ResolveParent(brushTarget);
            for (int z = position.zMin; z < position.zMax; z++)
            {
                for (int y = position.yMin; y < position.yMax; y++)
                {
                    for (int x = position.xMin; x < position.xMax; x++)
                    {
                        int idx = GetCellIndexWrapAround(x - position.xMin, y - position.yMin, z - position.zMin);
                        if (idx < 0 || idx >= m_Cells.Length)
                            continue;
                        BrushCell cell = m_Cells[idx];
                        if (cell == null || cell.gameObject == null)
                            continue;

                        SetSceneCell(gridLayout, parent, new Vector3Int(x, y, z), cell.gameObject, cell.offset, cell.scale, cell.orientation, m_Anchor);
                    }
                }
            }
        }

        public override void Erase(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            if (gridLayout == null)
                return;

            Transform parent = ResolveParent(brushTarget);
            Vector3Int min = position - m_Pivot;
            BoundsInt bounds = new BoundsInt(min, m_Size);
            BoxErase(gridLayout, parent != null ? parent.gameObject : null, bounds);
        }

        public override void BoxErase(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            if (gridLayout == null)
                return;

            Transform parent = ResolveParent(brushTarget);
            for (int z = position.zMin; z < position.zMax; z++)
            {
                for (int y = position.yMin; y < position.yMax; y++)
                {
                    for (int x = position.xMin; x < position.xMax; x++)
                    {
                        ClearSceneCell(gridLayout, parent, new Vector3Int(x, y, z));
                    }
                }
            }
        }

        public override void FloodFill(GridLayout gridLayout, GameObject brushTarget, Vector3Int position)
        {
            Debug.LogWarning("FloodFill is not supported on GameObjectBrush.");
        }

        public override void Rotate(RotationDirection direction, GridLayout.CellLayout layout)
        {
            if (m_Cells == null || m_Cells.Length == 0)
                return;

            Vector3Int oldSize = m_Size;
            Vector3Int newSize = new Vector3Int(oldSize.y, oldSize.x, oldSize.z);
            BrushCell[] newCells = new BrushCell[newSize.x * newSize.y * newSize.z];

            float angle = direction == RotationDirection.Clockwise ? -90f : 90f;
            Quaternion deltaRot = Quaternion.Euler(0f, 0f, angle);

            for (int z = 0; z < oldSize.z; z++)
            {
                for (int y = 0; y < oldSize.y; y++)
                {
                    for (int x = 0; x < oldSize.x; x++)
                    {
                        int oldIdx = GetCellIndex(x, y, z, oldSize.x, oldSize.y, oldSize.z);
                        int nx = direction == RotationDirection.Clockwise ? (oldSize.y - 1 - y) : y;
                        int ny = direction == RotationDirection.Clockwise ? x : (oldSize.x - 1 - x);
                        int newIdx = GetCellIndex(nx, ny, z, newSize.x, newSize.y, newSize.z);

                        BrushCell cell = m_Cells[oldIdx];
                        if (cell != null)
                            cell.orientation = deltaRot * cell.orientation;
                        newCells[newIdx] = cell;
                    }
                }
            }

            m_Size = newSize;
            m_Cells = newCells;
            m_Pivot = direction == RotationDirection.Clockwise
                ? new Vector3Int(oldSize.y - 1 - m_Pivot.y, m_Pivot.x, m_Pivot.z)
                : new Vector3Int(m_Pivot.y, oldSize.x - 1 - m_Pivot.x, m_Pivot.z);
        }

        public override void Flip(FlipAxis flip, GridLayout.CellLayout layout)
        {
            if (m_Cells == null || m_Cells.Length == 0)
                return;

            BrushCell[] newCells = new BrushCell[m_Cells.Length];
            for (int z = 0; z < m_Size.z; z++)
            {
                for (int y = 0; y < m_Size.y; y++)
                {
                    for (int x = 0; x < m_Size.x; x++)
                    {
                        int oldIdx = GetCellIndex(x, y, z);
                        int nx = flip == FlipAxis.X ? (m_Size.x - 1 - x) : x;
                        int ny = flip == FlipAxis.Y ? (m_Size.y - 1 - y) : y;
                        int newIdx = GetCellIndex(nx, ny, z);

                        BrushCell cell = m_Cells[oldIdx];
                        if (cell != null)
                        {
                            Vector3 sc = cell.scale;
                            if (flip == FlipAxis.X) sc.x = -sc.x;
                            else sc.y = -sc.y;
                            cell.scale = sc;
                        }
                        newCells[newIdx] = cell;
                    }
                }
            }

            m_Cells = newCells;
            if (flip == FlipAxis.X)
                m_Pivot.x = m_Size.x - 1 - m_Pivot.x;
            else
                m_Pivot.y = m_Size.y - 1 - m_Pivot.y;
        }

        public override void Pick(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, Vector3Int pivot)
        {
            Reset();
            UpdateSizeAndPivot(new Vector3Int(position.size.x, position.size.y, 1), new Vector3Int(pivot.x, pivot.y, 0));

            if (gridLayout == null)
                return;

            Transform parent = ResolveParent(brushTarget);
            for (int x = position.xMin; x < position.xMax; x++)
            {
                for (int y = position.yMin; y < position.yMax; y++)
                {
                    Vector3Int cellPos = new Vector3Int(x, y, position.zMin);
                    Vector3Int brushPos = new Vector3Int(x - position.xMin, y - position.yMin, 0);
                    PickCell(cellPos, brushPos, gridLayout, parent);
                }
            }
        }

        private void PickCell(Vector3Int position, Vector3Int brushPosition, GridLayout gridLayout, Transform parent)
        {
            GameObject go = GetObjectInCell(gridLayout, parent, position);
            if (go == null)
                return;

            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(go);
            if (source != null)
            {
                SetGameObject(brushPosition, source);
            }
            else
            {
                GameObject copy = Instantiate(go);
                copy.hideFlags = HideFlags.HideAndDontSave;
                copy.SetActive(false);
                SetGameObject(brushPosition, copy);
            }

            Vector3 cellWorld = gridLayout.LocalToWorld(gridLayout.CellToLocalInterpolated(position + m_Anchor));
            SetOffset(brushPosition, go.transform.position - cellWorld);
            SetScale(brushPosition, go.transform.localScale);
            SetOrientation(brushPosition, go.transform.localRotation);
        }

        public override void MoveStart(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            Reset();
            UpdateSizeAndPivot(new Vector3Int(position.size.x, position.size.y, 1), Vector3Int.zero);

            if (gridLayout == null)
                return;

            Transform parent = ResolveParent(brushTarget);
            for (int x = position.xMin; x < position.xMax; x++)
            {
                for (int y = position.yMin; y < position.yMax; y++)
                {
                    Vector3Int cellPos = new Vector3Int(x, y, position.zMin);
                    Vector3Int brushPos = new Vector3Int(x - position.xMin, y - position.yMin, 0);
                    PickCell(cellPos, brushPos, gridLayout, parent);
                    ClearSceneCell(gridLayout, parent, cellPos);
                }
            }
        }

        public override void MoveEnd(GridLayout gridLayout, GameObject brushTarget, BoundsInt position)
        {
            Paint(gridLayout, brushTarget, position.min);
            Reset();
        }

        private Transform ResolveParent(GameObject brushTarget)
        {
            if (brushTarget == null || brushTarget == hiddenGrid)
                return null;
            return brushTarget.transform;
        }

        private void SetSceneCell(GridLayout gridLayout, Transform parent, Vector3Int position, GameObject go, Vector3 offset, Vector3 scale, Quaternion orientation, Vector3 anchor)
        {
            if (go == null)
                return;

            GameObject existing = GetObjectInCell(gridLayout, parent, position);
            if (existing != null)
                return;

            GameObject instance;
            if (PrefabUtility.IsPartOfPrefabAsset(go))
            {
                instance = PrefabUtility.InstantiatePrefab(go) as GameObject;
            }
            else
            {
                instance = Instantiate(go);
                instance.name = go.name;
                instance.hideFlags = HideFlags.None;
                instance.SetActive(true);
            }

            if (instance == null)
                return;

            Undo.RegisterCreatedObjectUndo(instance, "Paint GameObject");
            if (parent != null)
                instance.transform.SetParent(parent, false);

            Vector3 worldPos = gridLayout.LocalToWorld(gridLayout.CellToLocalInterpolated(position + anchor)) + offset;
            instance.transform.position = worldPos;
            instance.transform.localRotation = orientation;
            instance.transform.localScale = scale;
        }

        private void ClearSceneCell(GridLayout gridLayout, Transform parent, Vector3Int position)
        {
            GameObject existing = GetObjectInCell(gridLayout, parent, position);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }
        }

        private static GameObject GetObjectInCell(GridLayout gridLayout, Transform parent, Vector3Int position)
        {
            if (parent != null)
            {
                int count = parent.childCount;
                for (int i = 0; i < count; i++)
                {
                    Transform child = parent.GetChild(i);
                    if (IsInCell(gridLayout, child.position, position))
                        return child.gameObject;
                }
            }
            else
            {
                Scene activeScene = SceneManager.GetActiveScene();
                if (activeScene.IsValid())
                {
                    GameObject[] roots = activeScene.GetRootGameObjects();
                    for (int i = 0; i < roots.Length; i++)
                    {
                        GameObject root = roots[i];
                        if (root != null && root.hideFlags == HideFlags.None && IsInCell(gridLayout, root.transform.position, position))
                            return root;
                    }
                }
            }
            return null;
        }

        private static bool IsInCell(GridLayout gridLayout, Vector3 worldPosition, Vector3Int cellPosition)
        {
            Vector3Int found = gridLayout.WorldToCell(worldPosition);
            return found == cellPosition;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                if (m_Cells != null)
                {
                    for (int i = 0; i < m_Cells.Length; i++)
                        hash = (hash * 31) ^ (m_Cells[i] != null ? m_Cells[i].GetHashCode() : 0);
                }
                return hash;
            }
        }
    }

    [CustomEditor(typeof(GameObjectBrush))]
    public class GameObjectBrushEditor : GridBrushEditorBase
    {
        private Texture2D m_Icon;

        public GameObjectBrush brush => target as GameObjectBrush;

        public override bool canChangeZPosition
        {
            get => brush != null && brush.canChangeZPosition;
            set
            {
                if (brush != null)
                    brush.canChangeZPosition = value;
            }
        }

        public override bool shouldSaveBrushForSelection => false;

        public override Texture2D icon
        {
            get
            {
                if (m_Icon == null)
                {
                    string file = EditorGUIUtility.isProSkin ? "d_GameObjectBrush.png" : "GameObjectBrush.png";
                    m_Icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unbound.2d.tilemap.extras/Editor/Brushes/GameObjectBrush/" + file);
                }
                return m_Icon;
            }
        }

        public override GameObject[] validTargets
        {
            get
            {
                List<GameObject> results = new List<GameObject>();
                Scene activeScene = SceneManager.GetActiveScene();
                if (activeScene.IsValid())
                {
                    GameObject[] roots = activeScene.GetRootGameObjects();
                    for (int i = 0; i < roots.Length; i++)
                    {
                        if (roots[i] != null && roots[i].hideFlags == HideFlags.None)
                            results.Add(roots[i]);
                    }
                }
                if (brush != null && brush.hiddenGrid != null)
                    results.Add(brush.hiddenGrid);
                return results.ToArray();
            }
        }

        public override void OnPaintInspectorGUI()
        {
            OnInspectorGUI();
        }

        public override void OnPaintSceneGUI(GridLayout gridLayout, GameObject brushTarget, BoundsInt position, GridBrushBase.Tool tool, bool executing)
        {
            base.OnPaintSceneGUI(gridLayout, brushTarget, position, tool, executing);
        }

        public override Texture2D RenderStaticPreview(string assetPath, UnityEngine.Object[] subAssets, int width, int height)
        {
            return icon != null ? icon : base.RenderStaticPreview(assetPath, subAssets, width, height);
        }
    }
}
