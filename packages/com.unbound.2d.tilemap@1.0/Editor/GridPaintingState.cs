#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor.EditorTools;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UnityEditor.Tilemaps
{
    public class GridPaintingState : ScriptableSingleton<GridPaintingState>
    {
        public static event Action<GameObject> scenePaintTargetChanged;
        public static event Action<GameObject> scenePaintTargetEdited;
        public static event Action<GridBrushBase> brushChanged;
        public static event Action brushPickChanged;
        public static event Action brushPickStoreChanged;
        public static event Action brushToolsChanged;
        public static event Action beforePaletteChanged;
        public static event Action<GameObject> paletteChanged;
        public static event Action palettesChanged;
        public static event Action validTargetsChanged;
        public static event Action editModeChanged;

        [SerializeField]
        private GameObject m_EditModeScenePaintTarget;

        [SerializeField]
        private GameObject m_ScenePaintTarget;

        [SerializeField]
        private bool m_ExitingEditMode;

        [SerializeField]
        private EditorTool[] m_BrushTools;

        [SerializeField]
        private GridBrushBase m_Brush;

        [SerializeField]
        private GridBrushPickStore m_BrushPickStore;

        [SerializeField]
        private PaintableGrid m_ActiveGrid;

        [SerializeField]
        private PaintableGrid m_LastActiveGrid;

        [SerializeField]
        private GameObject m_Palette;

        [SerializeField]
        private BoundsInt m_ActivePick;

        [SerializeField]
        private Vector3Int m_ActivePivot;

        [SerializeField]
        private GameObject m_ActivePickPalette;

        [SerializeField]
        private bool m_DrawGridGizmo = true;

        [SerializeField]
        private bool m_DrawGizmos;

        [SerializeField]
        private bool m_IsEditing;

        [NonSerialized]
        private Editor m_CachedEditor;

        [NonSerialized]
        private GameObject[] m_CachedValidTargets;

        [NonSerialized]
        private bool m_FlushPaintTargetCache = true;

        [NonSerialized]
        private readonly HashSet<object> m_InterestedPainters = new HashSet<object>();

        [NonSerialized]
        private PaintableSceneViewGrid m_SceneViewGrid;

        private const string k_TargetSortOrderPref = "GridPaintTargetSortOrder";

        public GridPaintingState()
        {
        }

        private void OnEnable()
        {
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
        }

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
            if (m_CachedEditor != null)
            {
                Object.DestroyImmediate(m_CachedEditor);
                m_CachedEditor = null;
            }
        }

        private void OnHierarchyChanged()
        {
            m_FlushPaintTargetCache = true;
        }

        public static GameObject scenePaintTarget
        {
            get => instance.m_ScenePaintTarget;
            set
            {
                GridPaintingState inst = instance;
                if (inst.m_ScenePaintTarget == value)
                    return;

                inst.m_ScenePaintTarget = value;
                scenePaintTargetChanged?.Invoke(value);
            }
        }

        public static GridBrushBase gridBrush
        {
            get
            {
                GridPaintingState inst = instance;
                if (inst.m_Brush == null)
                {
                    IList<GridBrushBase> allBrushes = GridPaletteBrushes.brushes;
                    if (allBrushes != null && allBrushes.Count > 0)
                        inst.m_Brush = allBrushes[0];
                }
                if (inst.m_Brush != null && inst.m_BrushPickStore == null)
                    inst.EnsureBrushPickStore();
                return inst.m_Brush;
            }
            set
            {
                GridPaintingState inst = instance;
                if (inst.m_Brush == value)
                    return;

                inst.m_Brush = value;
                if (inst.m_CachedEditor != null)
                {
                    Object.DestroyImmediate(inst.m_CachedEditor);
                    inst.m_CachedEditor = null;
                }
                inst.m_FlushPaintTargetCache = true;
                inst.RefreshBrushTools();
                if (value != null)
                {
                    if (inst.m_BrushPickStore == null)
                        inst.EnsureBrushPickStore();
                    inst.ValidateScenePaintTarget();
                }
                brushChanged?.Invoke(value);
            }
        }

        public static IList<GridBrushBase> brushes => GridPaletteBrushes.brushes;

        public static GameObject palette
        {
            get => instance.m_Palette;
            set
            {
                if (value == null)
                    throw new ArgumentException("Palette cannot be null.", nameof(value));

                IList<GameObject> knownPalettes = palettes;
                bool found = false;
                if (knownPalettes != null)
                {
                    for (int i = 0; i < knownPalettes.Count; i++)
                    {
                        if (knownPalettes[i] == value)
                        {
                            found = true;
                            break;
                        }
                    }
                }
                if (!found)
                    throw new ArgumentException("Palette must be a valid palette asset in GridPaintingState.palettes.", nameof(value));

                GridPaintingState inst = instance;
                if (inst.m_Palette == value)
                    return;

                beforePaletteChanged?.Invoke();
                inst.m_Palette = value;
                paletteChanged?.Invoke(value);
            }
        }

        public static IList<GameObject> palettes => GridPalettes.palettes;

        public static GameObject[] validTargets
        {
            get
            {
                GridPaintingState inst = instance;
                if (inst.m_FlushPaintTargetCache)
                {
                    inst.m_FlushPaintTargetCache = false;
                    GridBrushEditorBase editor = activeBrushEditor;
                    GameObject[] raw = editor != null ? editor.validTargets : null;
                    if (raw != null && raw.Length > 1)
                    {
                        IComparer<GameObject> comparer = ResolveActiveTargetSorter();
                        if (comparer != null)
                            Array.Sort(raw, comparer);
                    }
                    inst.m_CachedValidTargets = raw;
                    validTargetsChanged?.Invoke();
                }
                return inst.m_CachedValidTargets;
            }
        }

        private static IComparer<GameObject> ResolveActiveTargetSorter()
        {
            string sortName = EditorPrefs.GetString(k_TargetSortOrderPref, string.Empty);
            if (string.IsNullOrEmpty(sortName) || string.Equals(sortName, "None", StringComparison.OrdinalIgnoreCase))
                return null;

            var methods = TypeCache.GetMethodsWithAttribute<GridPaintSortingAttribute>();
            for (int i = 0; i < methods.Count; i++)
            {
                MethodInfo mi = methods[i];
                if (mi == null || !mi.IsStatic || mi.GetParameters().Length != 0)
                    continue;
                if (!typeof(IComparer<GameObject>).IsAssignableFrom(mi.ReturnType))
                    continue;
                if (string.Equals(mi.Name, sortName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(mi.DeclaringType?.FullName + "." + mi.Name, sortName, StringComparison.OrdinalIgnoreCase))
                {
                    return mi.Invoke(null, null) as IComparer<GameObject>;
                }
            }

            var types = TypeCache.GetTypesWithAttribute<GridPaintSortingAttribute>();
            for (int i = 0; i < types.Count; i++)
            {
                Type t = types[i];
                if (t == null || t.IsAbstract || !typeof(IComparer<GameObject>).IsAssignableFrom(t))
                    continue;
                if (string.Equals(t.Name, sortName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(t.FullName, sortName, StringComparison.OrdinalIgnoreCase))
                {
                    return Activator.CreateInstance(t) as IComparer<GameObject>;
                }
            }

            return null;
        }

        private void ValidateScenePaintTarget()
        {
            GameObject[] targets = validTargets;
            if (targets == null)
                return;

            if (m_ScenePaintTarget != null)
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    if (targets[i] == m_ScenePaintTarget)
                        return;
                }
            }

            GameObject nextTarget = targets.Length > 0 ? targets[0] : null;
            if (m_ScenePaintTarget != nextTarget)
            {
                m_ScenePaintTarget = nextTarget;
                scenePaintTargetChanged?.Invoke(nextTarget);
            }
        }

        public static GridBrushEditorBase activeBrushEditor
        {
            get
            {
                GridPaintingState inst = instance;
                GridBrushBase currentBrush = gridBrush;
                if (currentBrush == null)
                    return null;

                if (inst.m_CachedEditor == null || inst.m_CachedEditor.target != currentBrush)
                {
                    Editor.CreateCachedEditor(currentBrush, null, ref inst.m_CachedEditor);
                }
                return inst.m_CachedEditor as GridBrushEditorBase;
            }
        }

        public static GridBrushPickStore brushPickStore
        {
            get
            {
                GridPaintingState inst = instance;
                if (gridBrush == null)
                    return null;
                inst.EnsureBrushPickStore();
                return inst.m_BrushPickStore;
            }
        }

        public static bool isEditing => instance.m_IsEditing;

        public static Vector2 lastSceneViewMousePosition
        {
            get
            {
                PaintableSceneViewGrid grid = instance.m_SceneViewGrid;
                return grid != null ? grid.mousePosition : Vector2.zero;
            }
        }

        public static Vector3Int lastSceneViewGridPosition
        {
            get
            {
                PaintableSceneViewGrid grid = instance.m_SceneViewGrid;
                return grid != null ? grid.mouseGridPosition : Vector3Int.zero;
            }
        }

        public static bool IsPartOfActivePalette(GameObject target)
        {
            if (target == null)
                return false;

            GridPaintingState inst = instance;
            GameObject activePalette = inst.m_Palette;
            GridPaintPaletteClipboard clipboard = inst.m_ActiveGrid as GridPaintPaletteClipboard;
            GameObject clipboardInstance = clipboard != null ? clipboard.paletteInstance : null;

            if (activePalette == null && clipboardInstance == null)
                return false;

            Transform t = target.transform;
            while (t != null)
            {
                GameObject go = t.gameObject;
                if (go == activePalette || (clipboardInstance != null && go == clipboardInstance))
                    return true;
                t = t.parent;
            }
            return false;
        }

        public static void SetPickOnActiveGridBrush(bool user, int index)
        {
            GridBrushBase currentBrush = gridBrush;
            GridBrushPickStore store = brushPickStore;
            if (currentBrush == null || store == null)
                return;

            List<GridBrushBase> list = user ? store.userSavedBrushes : store.lastSavedBrushes;
            if (list == null || index < 0 || index >= list.Count)
                return;

            GridBrushBase pick = list[index];
            if (pick == null)
                return;

            Type pickType = pick.GetType();
            if (currentBrush.GetType() != pickType)
            {
                IList<GridBrushBase> allBrushes = brushes;
                GridBrushBase matchingBrush = null;
                if (allBrushes != null)
                {
                    for (int i = 0; i < allBrushes.Count; i++)
                    {
                        GridBrushBase candidate = allBrushes[i];
                        if (candidate != null && candidate.GetType() == pickType)
                        {
                            matchingBrush = candidate;
                            break;
                        }
                    }
                }
                if (matchingBrush == null)
                    return;

                gridBrush = matchingBrush;
                currentBrush = matchingBrush;
            }

            string prevName = currentBrush.name;
            HideFlags prevFlags = currentBrush.hideFlags;
            EditorUtility.CopySerialized(pick, currentBrush);
            currentBrush.name = prevName;
            currentBrush.hideFlags = prevFlags;
            brushPickChanged?.Invoke();
        }

        internal static EditorTool[] activeBrushTools
        {
            get
            {
                GridPaintingState inst = instance;
                if (inst.m_BrushTools == null || inst.m_BrushTools.Length == 0)
                    inst.RefreshBrushTools();
                return inst.m_BrushTools;
            }
        }

        internal static void RegisterPainterInterest(object painter)
        {
            if (painter == null)
                return;
            GridPaintingState inst = instance;
            bool wasEditing = inst.m_IsEditing;
            inst.m_InterestedPainters.Add(painter);
            inst.m_IsEditing = inst.m_InterestedPainters.Count > 0;
            if (wasEditing != inst.m_IsEditing)
                editModeChanged?.Invoke();
        }

        internal static void UnregisterPainterInterest(object painter)
        {
            if (painter == null)
                return;
            GridPaintingState inst = instance;
            bool wasEditing = inst.m_IsEditing;
            inst.m_InterestedPainters.Remove(painter);
            inst.m_IsEditing = inst.m_InterestedPainters.Count > 0;
            if (wasEditing != inst.m_IsEditing)
                editModeChanged?.Invoke();
        }

        internal static void FlushCache()
        {
            GridPaintingState inst = instance;
            inst.m_FlushPaintTargetCache = true;
            GridPalettes.CleanCache();
            palettesChanged?.Invoke();
        }

        internal static void InvokeBrushPickStoreChanged()
        {
            brushPickStoreChanged?.Invoke();
        }

        internal static void InvokeScenePaintTargetEdited(GameObject target)
        {
            scenePaintTargetEdited?.Invoke(target);
        }

        private void EnsureBrushPickStore()
        {
            if (m_BrushPickStore == null)
            {
                m_BrushPickStore = ScriptableObject.CreateInstance<GridBrushPickStore>();
                m_BrushPickStore.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        private void RefreshBrushTools()
        {
            if (m_Brush != null)
            {
                var attrs = m_Brush.GetType().GetCustomAttributes(typeof(BrushToolsAttribute), true);
                if (attrs != null && attrs.Length > 0)
                {
                    var attr = (BrushToolsAttribute)attrs[0];
                    if (attr.toolList != null && attr.toolList.Count > 0)
                    {
                        var tools = new List<EditorTool>(attr.toolList.Count);
                        for (int i = 0; i < attr.toolList.Count; i++)
                        {
                            EditorTool tool = TilemapEditorTool.GetOrCreateToolInstance(attr.toolList[i]);
                            if (tool != null)
                                tools.Add(tool);
                        }
                        m_BrushTools = tools.ToArray();
                        brushToolsChanged?.Invoke();
                        return;
                    }
                }
            }

            m_BrushTools = TilemapEditorToolPreferences.CreateDefaultTilemapEditorTools();
            brushToolsChanged?.Invoke();
        }
    }
}
#endif
