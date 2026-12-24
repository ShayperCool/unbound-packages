// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    internal class PolybrushEditor : ConfigurableWindow
    {
        internal static PolybrushEditor instance { get; private set; }

        [SerializeField]
        private List<BrushMode> modes = new List<BrushMode>();

        [SerializeField]
        private BrushSettings brushSettingsAsset;

        private BrushTool m_ActiveTool = BrushTool.None;
        private BrushMode m_CurrentMode;
        private BrushTarget m_HoverTarget;
        private readonly Dictionary<GameObject, EditableObject> m_EditableCache = new Dictionary<GameObject, EditableObject>();
        private readonly List<GameObject> m_StaleCacheKeys = new List<GameObject>();
        private bool m_ApplyingBrush;
        private Vector2 m_ScrollPos;

        internal BrushTool activeTool => m_ActiveTool;
        internal BrushMode currentMode => m_CurrentMode;

        internal BrushSettings brushSettings
        {
            get
            {
                if (brushSettingsAsset == null)
                {
                    brushSettingsAsset = CreateInstance<BrushSettings>();
                    brushSettingsAsset.hideFlags = HideFlags.HideAndDontSave;
                    brushSettingsAsset.SetDefaultValues();
                }
                return brushSettingsAsset;
            }
        }

        internal static void MenuOpenWindow()
        {
            var window = GetWindow<PolybrushEditor>("Polybrush");
            window.minSize = new Vector2(280f, 360f);
            if (PrefUtility.floatingEditorWindow.value)
                window.OpenAsFloatingWindow();
            else
                window.OpenAsDockableWindow();
        }

        void OnEnable()
        {
            instance = this;
            EnsureModesInitialized();
            SceneView.duringSceneGui += OnSceneGUI;
            Undo.undoRedoPerformed += OnUndoRedo;
            HierarchyChanged.onHierarchyChanged += OnHierarchyChanged;
        }

        void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            Undo.undoRedoPerformed -= OnUndoRedo;
            HierarchyChanged.onHierarchyChanged -= OnHierarchyChanged;

            ExitHoverTarget();
            ClearEditableCache();
            PolySceneUtility.ReleasePooledBuffers();

            if (instance == this)
                instance = null;
        }

        void OnDestroy()
        {
            if (modes != null)
            {
                for (int i = 0; i < modes.Count; i++)
                {
                    if (modes[i] != null)
                        DestroyImmediate(modes[i]);
                }
                modes.Clear();
            }

            if (brushSettingsAsset != null && !EditorUtility.IsPersistent(brushSettingsAsset))
            {
                DestroyImmediate(brushSettingsAsset);
                brushSettingsAsset = null;
            }
        }

        void EnsureModesInitialized()
        {
            if (modes == null)
                modes = new List<BrushMode>();

            modes.RemoveAll(m => m == null);

            if (modes.Count == 0)
            {
                modes.Add(CreateInstance<BrushModeRaiseLower>());
                modes.Add(CreateInstance<BrushModeSmooth>());
                modes.Add(CreateInstance<BrushModePaint>());
                modes.Add(CreateInstance<BrushModeTexture>());
                modes.Add(CreateInstance<BrushModePrefab>());
            }
        }

        internal void SetTool(BrushTool tool)
        {
            if (m_ActiveTool == tool)
                return;

            ExitHoverTarget();
            m_ActiveTool = tool;
            m_CurrentMode = FindMode(tool);
            SceneView.RepaintAll();
            Repaint();
        }

        internal void CycleBrushTool(int delta)
        {
            int count = 6;
            int next = ((int)m_ActiveTool + delta) % count;
            if (next < 0) next += count;
            SetTool((BrushTool)next);
        }

        BrushMode FindMode(BrushTool tool)
        {
            if (modes == null)
                return null;
            for (int i = 0; i < modes.Count; i++)
            {
                if (modes[i] != null && modes[i].Tool == tool)
                    return modes[i];
            }
            return null;
        }

        void OnGUI()
        {
            EnsureModesInitialized();

            DrawToolbar();

            m_ScrollPos = EditorGUILayout.BeginScrollView(m_ScrollPos);

            EditorGUILayout.LabelField("Brush Settings", PolyGUI.headerStyle);
            var bs = brushSettings;
            bs.radius = PolyGUILayout.Slider(new GUIContent("Outer Radius"), bs.radius, bs.brushRadiusMin, bs.brushRadiusMax);
            bs.falloff = PolyGUILayout.Slider(new GUIContent("Inner Radius / Falloff"), bs.falloff, 0f, 1f);
            bs.strength = PolyGUILayout.Slider(new GUIContent("Strength"), bs.strength, 0f, 1f);
            bs.curve = EditorGUILayout.CurveField("Falloff Curve", bs.curve);

            EditorGUILayout.Space(6f);

            if (m_CurrentMode != null)
            {
                m_CurrentMode.DrawGUI(bs);
            }
            else
            {
                EditorGUILayout.HelpBox("Select a brush mode from the toolbar above to begin sculpting or painting.", MessageType.Info);
            }

            EditorGUILayout.EndScrollView();
        }

        void DrawToolbar()
        {
            var items = new[]
            {
                MakeToolbarContent("Toolbar/Sculpt", "Sculpt", "Raise and lower mesh vertices"),
                MakeToolbarContent("Toolbar/Smooth", "Smooth", "Smooth mesh vertex positions"),
                MakeToolbarContent("Toolbar/PaintVertexColors", "Color", "Paint mesh vertex colors"),
                MakeToolbarContent("Toolbar/PaintTextures", "Texture", "Paint shader texture blend weights"),
                MakeToolbarContent("Toolbar/PaintPrefabs", "Prefabs", "Scatter prefabs onto meshes")
            };

            int currentIndex = (int)m_ActiveTool - 1;
            int clicked = PolyGUILayout.Toolbar(currentIndex, items, 28f);
            if (clicked != currentIndex)
            {
                BrushTool selectedTool = (BrushTool)(clicked + 1);
                SetTool(selectedTool);
            }
        }

        static GUIContent MakeToolbarContent(string iconPath, string fallbackText, string tooltip)
        {
            Texture2D icon = IconUtility.GetIcon(iconPath);
            return icon != null ? new GUIContent(icon, tooltip) : new GUIContent(fallbackText, tooltip);
        }

        void OnSceneGUI(SceneView sceneView)
        {
            if (m_ActiveTool == BrushTool.None || m_CurrentMode == null)
                return;

            Event e = Event.current;
            if (e == null || e.alt)
                return;

            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.Layout)
                HandleUtility.AddDefaultControl(controlId);

            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag || e.type == EventType.MouseDown)
            {
                Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                UpdateRaycastTarget(ray);
            }

            if (m_HoverTarget != null && m_HoverTarget.valid)
            {
                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    m_ApplyingBrush = true;
                    m_CurrentMode.OnBrushBeginApply(m_HoverTarget, brushSettings);
                    m_CurrentMode.OnBrushApply(m_HoverTarget, brushSettings);
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && e.button == 0 && m_ApplyingBrush)
                {
                    m_CurrentMode.OnBrushApply(m_HoverTarget, brushSettings);
                    e.Use();
                }
                else if (e.type == EventType.MouseUp && e.button == 0 && m_ApplyingBrush)
                {
                    m_ApplyingBrush = false;
                    m_CurrentMode.OnBrushFinishApply(m_HoverTarget, brushSettings);
                    e.Use();
                }
                else if (e.type == EventType.MouseMove)
                {
                    m_CurrentMode.OnBrushMove(m_HoverTarget, brushSettings);
                }

                if (e.type == EventType.Repaint)
                    m_CurrentMode.DrawGizmos(m_HoverTarget, brushSettings);
            }
        }

        void UpdateRaycastTarget(Ray worldRay)
        {
            EditableObject bestEditable = null;
            PolyRaycastHit bestHit = null;
            Culling culling = PrefUtility.brushCulling.value;

            if (PrefUtility.ignoreUnselected.value)
            {
                GameObject[] selected = Selection.gameObjects;
                for (int i = 0; i < selected.Length; i++)
                    ConsiderRaycastCandidate(selected[i], worldRay, culling, ref bestEditable, ref bestHit);
            }
            else
            {
                Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                        continue;
                    if (!r.bounds.IntersectRay(worldRay))
                        continue;

                    ConsiderRaycastCandidate(r.gameObject, worldRay, culling, ref bestEditable, ref bestHit, skipBoundsCheck: true);
                }
            }

            if (bestEditable == null)
            {
                ExitHoverTarget();
                return;
            }

            if (m_HoverTarget == null || m_HoverTarget.editableObject != bestEditable)
            {
                ExitHoverTarget();
                m_HoverTarget = new BrushTarget(bestEditable);
                m_CurrentMode?.OnBrushEnter(bestEditable, brushSettings);
            }

            m_HoverTarget.ClearRaycastHits();
            m_HoverTarget.AddRaycastHit(bestHit);
        }

        void ConsiderRaycastCandidate(
            GameObject go,
            Ray worldRay,
            Culling culling,
            ref EditableObject bestEditable,
            ref PolyRaycastHit bestHit,
            bool skipBoundsCheck = false)
        {
            if (go == null || !go.activeInHierarchy)
                return;

            if (!skipBoundsCheck)
            {
                Renderer r = go.GetComponent<Renderer>();
                if (r != null && !r.bounds.IntersectRay(worldRay))
                    return;
            }

            if (go.GetMesh() == null)
                return;

            EditableObject editable = GetOrCreateEditable(go);
            if (!editable.IsValid())
                return;

            if (PolySceneUtility.MeshRaycast(worldRay, editable, culling, out PolyRaycastHit hit))
            {
                if (bestHit == null || hit.distance < bestHit.distance)
                {
                    bestHit = hit;
                    bestEditable = editable;
                }
            }
        }

        EditableObject GetOrCreateEditable(GameObject go)
        {
            if (m_EditableCache.TryGetValue(go, out EditableObject existing) && existing != null)
                return existing;

            var created = new EditableObject(go);
            m_EditableCache[go] = created;
            return created;
        }

        void ExitHoverTarget()
        {
            if (m_HoverTarget != null)
            {
                if (m_ApplyingBrush)
                {
                    m_ApplyingBrush = false;
                    m_CurrentMode?.OnBrushFinishApply(m_HoverTarget, brushSettings);
                }

                m_CurrentMode?.OnBrushExit(m_HoverTarget.editableObject);
                m_HoverTarget = null;
            }
            m_ApplyingBrush = false;
        }

        void OnUndoRedo()
        {
            foreach (var kv in m_EditableCache)
            {
                if (m_CurrentMode != null)
                    m_CurrentMode.UndoRedoPerformed(kv.Value);
                else
                    kv.Value?.RebindAfterUndoRedo();
            }
            SceneView.RepaintAll();
        }

        void OnHierarchyChanged()
        {
            m_StaleCacheKeys.Clear();
            foreach (var kv in m_EditableCache)
            {
                if (kv.Key == null)
                {
                    kv.Value?.Cleanup();
                    m_StaleCacheKeys.Add(kv.Key);
                }
            }
            for (int i = 0; i < m_StaleCacheKeys.Count; i++)
                m_EditableCache.Remove(m_StaleCacheKeys[i]);
            m_StaleCacheKeys.Clear();
        }

        void ClearEditableCache()
        {
            foreach (var kv in m_EditableCache)
                kv.Value?.Cleanup();
            m_EditableCache.Clear();
        }
    }
}
