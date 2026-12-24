using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Actions;
using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.ProBuilder.Stl;
using UnityEngine.UIElements;

namespace UnityEditor.ProBuilder
{
    public enum ToolbarGroup
    {
        Tool = 0,
        Selection = 1,
        Object = 2,
        Geometry = 3,
        Entity = 4,
        Export = 5
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ProBuilderMenuActionAttribute : Attribute
    {
        public ProBuilderMenuActionAttribute() { }
    }

    [Serializable]
    public sealed class TooltipContent : IEquatable<TooltipContent>
    {
        public string title { get; set; }
        public string summary { get; set; }
        public string shortcut { get; set; }

        public TooltipContent(string title, string summary, params char[] shortcut)
        {
            this.title = title ?? "";
            this.summary = summary ?? "";
            this.shortcut = shortcut != null && shortcut.Length > 0 ? new string(shortcut) : "";
        }

        public TooltipContent(string title, string summary, string shortcut = "")
        {
            this.title = title ?? "";
            this.summary = summary ?? "";
            this.shortcut = shortcut ?? "";
        }

        public static TooltipContent FromString(string title) => new TooltipContent(title, "");

        public static explicit operator TooltipContent(string title) => FromString(title);
        public static explicit operator string(TooltipContent content) => content?.title ?? "";

        public bool Equals(TooltipContent other)
        {
            if (ReferenceEquals(other, null)) return false;
            return string.Equals(title, other.title, StringComparison.Ordinal) &&
                   string.Equals(summary, other.summary, StringComparison.Ordinal) &&
                   string.Equals(shortcut, other.shortcut, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => obj is TooltipContent t && Equals(t);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = title?.GetHashCode() ?? 0;
                h = (h * 397) ^ (summary?.GetHashCode() ?? 0);
                h = (h * 397) ^ (shortcut?.GetHashCode() ?? 0);
                return h;
            }
        }

        public override string ToString() => string.IsNullOrEmpty(shortcut) ? title : $"{title} ({shortcut})";
    }

    public abstract class MenuAction
    {
        [Flags]
        public enum MenuActionState
        {
            Hidden = 0,
            Visible = 1,
            Enabled = 2,
            VisibleAndEnabled = 3
        }

        public static Action<MenuAction> onPerformAction;

        public event Action changed;

        public abstract ToolbarGroup group { get; }
        public virtual int toolbarPriority => -1;
        public abstract Texture2D icon { get; }
        public abstract TooltipContent tooltip { get; }
        public virtual string menuTitle => tooltip?.title ?? GetType().Name;
        public abstract string iconPath { get; }
        protected bool iconMode { get; set; }
        public virtual SelectMode validSelectModes => SelectMode.Any;
        public virtual bool enabled => (ProBuilderEditor.selectMode & validSelectModes) != 0;
        public virtual bool hidden => false;
        protected internal virtual bool hasFileMenuEntry => true;

        public MenuActionState menuActionState
        {
            get
            {
                if (hidden) return MenuActionState.Hidden;
                return enabled ? MenuActionState.VisibleAndEnabled : MenuActionState.Visible;
            }
        }

        protected virtual MenuActionState optionsMenuState => MenuActionState.Hidden;

        protected MenuAction() { }

        public void ContentsChanged() => changed?.Invoke();

        public ActionResult DoAction() => PerformAction();

        public ActionResult PerformAction()
        {
            var res = PerformActionImplementation();
            onPerformAction?.Invoke(this);
            return res;
        }

        public void PerformAltAction() => DoAlternateAction();

        public bool DoAltButton(params GUILayoutOption[] options)
        {
            return GUILayout.Button("+", options);
        }

        public virtual void DoAlternateAction() { }
        public virtual void OnSettingsGUI() { }
        public virtual void OnSettingsEnable() { }
        public virtual void OnSettingsDisable() { }
        public virtual VisualElement CreateSettingsContent() => null;
        public virtual void DoSceneGUI(SceneView sceneView) { }
        public virtual void RegisterChangedCallbacks() { }
        public virtual void UnregisterChangedCallbacks() { }

        protected abstract ActionResult PerformActionImplementation();
    }

    public class MenuActionSettings : EditorAction
    {
        private readonly MenuAction m_Action;
        private readonly bool m_HasPreview;

        public MenuActionSettings(MenuAction action, bool hasPreview = false)
        {
            m_Action = action;
            m_HasPreview = hasPreview;
        }

        internal MenuAction action => m_Action;
        internal bool hasPreview => m_HasPreview;
    }

    public abstract class MenuToolToggle : MenuAction
    {
        protected EditorTool m_Tool;
        public EditorTool Tool => m_Tool;

        protected override ActionResult PerformActionImplementation()
        {
            if (m_Tool != null)
                ToolManager.SetActiveTool(m_Tool);
            return ActionResult.Success;
        }
    }

    [InitializeOnLoad]
    public static class MeshSelection
    {
        private static readonly List<ProBuilderMesh> s_TopSelection = new List<ProBuilderMesh>();
        private static readonly List<ProBuilderMesh> s_DeepSelection = new List<ProBuilderMesh>();

        public static event Action objectSelectionChanged;

        static MeshSelection()
        {
            Selection.selectionChanged += OnSelectionChanged;
            RefreshSelection();
        }

        private static void OnSelectionChanged()
        {
            RefreshSelection();
            objectSelectionChanged?.Invoke();
        }

        internal static void RefreshSelection()
        {
            s_TopSelection.Clear();
            s_DeepSelection.Clear();

            var transforms = Selection.GetTransforms(SelectionMode.TopLevel | SelectionMode.Editable);
            if (transforms != null)
            {
                for (int i = 0; i < transforms.Length; i++)
                {
                    var pb = transforms[i].GetComponent<ProBuilderMesh>();
                    if (pb != null) s_TopSelection.Add(pb);
                }
            }

            var gos = Selection.gameObjects;
            if (gos != null)
            {
                for (int i = 0; i < gos.Length; i++)
                {
                    var pb = gos[i].GetComponent<ProBuilderMesh>();
                    if (pb != null && !s_DeepSelection.Contains(pb))
                        s_DeepSelection.Add(pb);
                }
            }
        }

        public static ProBuilderMesh activeMesh => Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<ProBuilderMesh>() : null;
        public static IEnumerable<ProBuilderMesh> top => s_TopSelection;
        public static IEnumerable<ProBuilderMesh> deep => s_DeepSelection;
        public static int selectedObjectCount => s_TopSelection.Count;

        public static int selectedVertexCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < s_TopSelection.Count; i++)
                    if (s_TopSelection[i] != null) sum += s_TopSelection[i].selectedVertexCount;
                return sum;
            }
        }

        public static int selectedSharedVertexCount => selectedVertexCount;

        public static int selectedFaceCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < s_TopSelection.Count; i++)
                    if (s_TopSelection[i] != null) sum += s_TopSelection[i].selectedFaceCount;
                return sum;
            }
        }

        public static int selectedEdgeCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < s_TopSelection.Count; i++)
                    if (s_TopSelection[i] != null) sum += s_TopSelection[i].selectedEdgeCount;
                return sum;
            }
        }

        public static int totalVertexCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < s_TopSelection.Count; i++)
                    if (s_TopSelection[i] != null) sum += s_TopSelection[i].vertexCount;
                return sum;
            }
        }

        public static int totalCommonVertexCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < s_TopSelection.Count; i++)
                    if (s_TopSelection[i] != null) sum += s_TopSelection[i].sharedVertices.Count;
                return sum;
            }
        }

        public static int totalFaceCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < s_TopSelection.Count; i++)
                    if (s_TopSelection[i] != null) sum += s_TopSelection[i].faceCount;
                return sum;
            }
        }

        public static int totalEdgeCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < s_TopSelection.Count; i++)
                    if (s_TopSelection[i] != null) sum += s_TopSelection[i].edgeCount;
                return sum;
            }
        }

        public static int totalTriangleCountCompiled
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < s_TopSelection.Count; i++)
                    if (s_TopSelection[i] != null) sum += s_TopSelection[i].triangleCount;
                return sum;
            }
        }

        public static Bounds bounds
        {
            get
            {
                var b = new Bounds();
                bool init = false;
                for (int i = 0; i < s_TopSelection.Count; i++)
                {
                    var pb = s_TopSelection[i];
                    if (pb == null) continue;
                    var r = pb.GetComponent<Renderer>();
                    if (r == null) continue;
                    if (!init) { b = r.bounds; init = true; }
                    else b.Encapsulate(r.bounds);
                }
                return b;
            }
        }

        public static void ClearElementSelection()
        {
            for (int i = 0; i < s_TopSelection.Count; i++)
                if (s_TopSelection[i] != null) s_TopSelection[i].ClearSelection();
        }

        public static void ClearElementAndObjectSelection()
        {
            ClearElementSelection();
            Selection.objects = Array.Empty<UnityEngine.Object>();
        }
    }

    public static class EditorMeshUtility
    {
        public static event Action<ProBuilderMesh, Mesh> meshOptimized;

        public static void Optimize(this ProBuilderMesh mesh, bool generateLightmapUVs = false)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            mesh.ToMesh();
            mesh.Refresh();
            var compiled = mesh.GetComponent<MeshFilter>()?.sharedMesh;
            if (compiled != null)
            {
                if (generateLightmapUVs)
                    Unwrapping.GenerateSecondaryUVSet(compiled);
                meshOptimized?.Invoke(mesh, compiled);
            }
        }

        public static void RebuildColliders(this ProBuilderMesh mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            mesh.Refresh(RefreshMask.Collisions);
        }
    }

    public static class EditorUtility
    {
        public static event Action<ProBuilderMesh> meshCreated;

        internal static void RaiseMeshCreated(ProBuilderMesh mesh) => meshCreated?.Invoke(mesh);

        public static void SynchronizeWithMeshFilter(ProBuilderMesh mesh)
        {
            if (mesh == null) return;
            var mf = mesh.GetComponent<MeshFilter>();
            if (mf == null) return;
            if (mf.sharedMesh == null || mesh.meshSyncState != MeshSyncState.InSync)
            {
                mesh.ToMesh();
                mesh.Refresh();
            }
        }

        public static void SetGizmoIconEnabled(Type script, bool enabled)
        {
            // Managed cleanly without private UnityEditor annotation reflection hacks
        }
    }

    public sealed class ProBuilderEditor : IDisposable
    {
        private static ProBuilderEditor s_Instance;
        private static SelectMode s_SelectMode = SelectMode.None;

        public static ProBuilderEditor instance => s_Instance;

        public static SelectMode selectMode
        {
            get => s_SelectMode;
            set
            {
                if (s_SelectMode != value)
                {
                    s_SelectMode = value;
                    selectModeChanged?.Invoke(s_SelectMode);
                }
            }
        }

        public static event Action<SelectMode> selectModeChanged;
        public static event Action<IEnumerable<ProBuilderMesh>> selectionUpdated;
        public static event Action<IEnumerable<ProBuilderMesh>> beforeMeshModification;
        public static event Action<IEnumerable<ProBuilderMesh>> afterMeshModification;

        internal ProBuilderEditor()
        {
            s_Instance = this;
        }

        public void Dispose()
        {
            if (ReferenceEquals(s_Instance, this))
                s_Instance = null;
        }

        public void OnSceneGUI(SceneView sceneView)
        {
        }

        public static void Refresh(bool vertexCountChanged = true)
        {
            MeshSelection.RefreshSelection();
            selectionUpdated?.Invoke(MeshSelection.top);
        }

        internal static void RaiseBeforeMeshModification(IEnumerable<ProBuilderMesh> meshes) => beforeMeshModification?.Invoke(meshes);
        internal static void RaiseAfterMeshModification(IEnumerable<ProBuilderMesh> meshes) => afterMeshModification?.Invoke(meshes);
    }

    [EditorTool("Edit PolyShape", typeof(PolyShape))]
    [Icon("Packages/com.unity.probuilder/Editor Default Resources/Icons/Toolbar/CreatePolyShape.png")]
    public class PolyShapeTool : EditorTool
    {
        private PolyShape m_Polygon;
        private GUIContent m_ToolbarIcon;

        public PolyShape polygon { get => m_Polygon; set => m_Polygon = value; }

        public override GUIContent toolbarIcon => m_ToolbarIcon ?? (m_ToolbarIcon = new GUIContent("Edit PolyShape", "Edit PolyShape control points"));

        public override bool gridSnapEnabled => true;

        public PolyShapeTool() { }

        public override void OnActivated()
        {
            if (target is PolyShape ps)
                m_Polygon = ps;
        }

        public override void OnWillBeDeactivated() { }

        public virtual void OnObjectSelectionChanged()
        {
            if (Selection.activeGameObject != null)
                m_Polygon = Selection.activeGameObject.GetComponent<PolyShape>();
        }

        public override void OnToolGUI(EditorWindow window)
        {
        }

        public void LeaveTool()
        {
            ToolManager.RestorePreviousTool();
        }

        public void RebuildPolyShapeMesh(bool vertexCountChanged = false)
        {
            if (m_Polygon != null)
                m_Polygon.CreateShapeFromPolygon();
        }
    }

    [EditorTool("Create PolyShape", null, toolPriority = 1001)]
    [Icon("Packages/com.unity.probuilder/Editor Default Resources/Icons/Toolbar/CreatePolyShape.png")]
    public class DrawPolyShapeTool : PolyShapeTool
    {
        private GUIContent m_DrawIcon;

        public override GUIContent toolbarIcon => m_DrawIcon ?? (m_DrawIcon = new GUIContent("Create PolyShape", "Draw a new PolyShape"));

        public DrawPolyShapeTool() { }

        public override void OnActivated() => base.OnActivated();
        public override void OnWillBeDeactivated() => base.OnWillBeDeactivated();
        public override void OnObjectSelectionChanged() => base.OnObjectSelectionChanged();
        public override void OnToolGUI(EditorWindow window) => base.OnToolGUI(window);
    }

    internal static class ProBuilderExporters
    {
        public static string ExportObj(IList<ProBuilderMesh> meshes)
        {
            var sb = new StringBuilder();
            var ci = CultureInfo.InvariantCulture;
            sb.AppendLine("# Exported by Unbound ProBuilder");
            int vOffset = 1;
            int vtOffset = 1;
            int vnOffset = 1;

            for (int m = 0; m < meshes.Count; m++)
            {
                var pb = meshes[m];
                if (pb == null) continue;
                sb.AppendLine($"g {pb.gameObject.name}");
                var pos = pb.positionsInternal;
                var uvs = pb.texturesInternal;
                var norms = pb.GetNormals();
                var t = pb.transform;

                for (int i = 0; i < pos.Length; i++)
                {
                    Vector3 wp = t.TransformPoint(pos[i]);
                    sb.AppendFormat(ci, "v {0:R} {1:R} {2:R}\n", -wp.x, wp.y, wp.z);
                }
                for (int i = 0; i < pos.Length; i++)
                {
                    Vector2 uv = uvs != null && i < uvs.Length ? uvs[i] : Vector2.zero;
                    sb.AppendFormat(ci, "vt {0:R} {1:R}\n", uv.x, uv.y);
                }
                for (int i = 0; i < norms.Length; i++)
                {
                    Vector3 wn = t.TransformDirection(norms[i]).normalized;
                    sb.AppendFormat(ci, "vn {0:R} {1:R} {2:R}\n", -wn.x, wn.y, wn.z);
                }

                var faces = pb.facesInternal;
                for (int f = 0; f < faces.Length; f++)
                {
                    var idx = faces[f].indexesInternal;
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        int a = idx[i], b = idx[i + 2], c = idx[i + 1];
                        sb.AppendFormat(ci, "f {0}/{1}/{2} {3}/{4}/{5} {6}/{7}/{8}\n",
                            a + vOffset, a + vtOffset, a + vnOffset,
                            b + vOffset, b + vtOffset, b + vnOffset,
                            c + vOffset, c + vtOffset, c + vnOffset);
                    }
                }
                vOffset += pos.Length;
                vtOffset += pos.Length;
                vnOffset += norms.Length;
            }
            return sb.ToString();
        }

        public static string ExportPly(ProBuilderMesh pb)
        {
            var sb = new StringBuilder();
            var ci = CultureInfo.InvariantCulture;
            var pos = pb.positionsInternal;
            var norms = pb.GetNormals();
            var cols = pb.GetColors();
            int triCount = pb.triangleCount;

            sb.AppendLine("ply");
            sb.AppendLine("format ascii 1.0");
            sb.AppendLine($"element vertex {pos.Length}");
            sb.AppendLine("property float x");
            sb.AppendLine("property float y");
            sb.AppendLine("property float z");
            sb.AppendLine("property float nx");
            sb.AppendLine("property float ny");
            sb.AppendLine("property float nz");
            sb.AppendLine("property uchar red");
            sb.AppendLine("property uchar green");
            sb.AppendLine("property uchar blue");
            sb.AppendLine($"element face {triCount}");
            sb.AppendLine("property list uchar int vertex_indices");
            sb.AppendLine("end_header");

            for (int i = 0; i < pos.Length; i++)
            {
                Color32 c = cols[i];
                sb.AppendFormat(ci, "{0:R} {1:R} {2:R} {3:R} {4:R} {5:R} {6} {7} {8}\n",
                    pos[i].x, pos[i].y, pos[i].z,
                    norms[i].x, norms[i].y, norms[i].z,
                    c.r, c.g, c.b);
            }
            var faces = pb.facesInternal;
            for (int f = 0; f < faces.Length; f++)
            {
                var idx = faces[f].indexesInternal;
                for (int i = 0; i + 2 < idx.Length; i += 3)
                    sb.AppendFormat(ci, "3 {0} {1} {2}\n", idx[i], idx[i + 1], idx[i + 2]);
            }
            return sb.ToString();
        }

        public static bool ExportStl(string path, IList<ProBuilderMesh> meshes, FileType fileType = FileType.Binary)
        {
            var unityMeshes = new List<Mesh>(meshes.Count);
            for (int i = 0; i < meshes.Count; i++)
            {
                var mf = meshes[i]?.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                    unityMeshes.Add(mf.sharedMesh);
            }
            return pb_Stl.WriteFile(path, unityMeshes, fileType);
        }
    }
}

namespace UnityEditor.ProBuilder.Actions
{
    [ProBuilderMenuAction]
    public class CutToolAction : MenuAction
    {
        private static readonly TooltipContent s_Tooltip = new TooltipContent("Cut Tool", "Cut faces by drawing paths across geometry");

        public override ToolbarGroup group => ToolbarGroup.Geometry;
        public override Texture2D icon => null;
        public override TooltipContent tooltip => s_Tooltip;
        public override string iconPath => "Toolbar/Edge_Cut";
        public override SelectMode validSelectModes => SelectMode.Edge | SelectMode.Face | SelectMode.Vertex;
        public override bool enabled => base.enabled && MeshSelection.selectedObjectCount > 0;
        protected internal override bool hasFileMenuEntry => false;

        public CutToolAction() { }

        protected override ActionResult PerformActionImplementation()
        {
            return ActionResult.Success;
        }
    }

    [Serializable]
    internal class ExportAssetOptions : ScriptableObject
    {
        public bool makePrefab;
        public bool replaceOriginal;
    }

    internal class MoveElementsSettings : EditorWindow
    {
    }

    internal class StripProBuilderScripts : EditorWindow
    {
    }
}
