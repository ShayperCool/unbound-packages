using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

namespace UnityEngine.ProBuilder
{
    [AddComponentMenu("//ProBuilder MeshFilter")]
    [RequireComponent(typeof(MeshRenderer))]
    [DisallowMultipleComponent]
    [ExecuteInEditMode]
    [ExcludeFromPreset]
    [ExcludeFromObjectFactory]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.probuilder@latest")]
    [Icon("Packages/com.unity.probuilder/Editor Default Resources/Icons/EditableMesh/EditableMesh.png")]
    public sealed class ProBuilderMesh : MonoBehaviour, ISerializationCallbackReceiver
    {
        public const uint maxVertexCount = 65535;
        internal const int k_MeshFormatVersion = 2;

        [SerializeField]
        private int m_MeshFormatVersion = k_MeshFormatVersion;

        [SerializeField, FormerlySerializedAs("_quads")]
        private Face[] m_Faces;

        [SerializeField, FormerlySerializedAs("_sharedIndices"), FormerlySerializedAs("m_SharedVertexes")]
        private SharedVertex[] m_SharedVertices;

        [SerializeField, FormerlySerializedAs("_sharedIndicesUV")]
        private SharedVertex[] m_SharedTextures;

        [SerializeField, FormerlySerializedAs("_vertices")]
        private Vector3[] m_Positions;

        [SerializeField, FormerlySerializedAs("_uv")]
        private Vector2[] m_Textures0;

        [SerializeField, FormerlySerializedAs("_uv3")]
        private List<Vector4> m_Textures2;

        [SerializeField, FormerlySerializedAs("_uv4")]
        private List<Vector4> m_Textures3;

        [SerializeField, FormerlySerializedAs("_tangents")]
        private Vector4[] m_Tangents;

        [SerializeField, FormerlySerializedAs("_colors")]
        private Color[] m_Colors;

        [SerializeField, FormerlySerializedAs("unwrapParameters")]
        private UnwrapParameters m_UnwrapParameters;

        [SerializeField, FormerlySerializedAs("dontDestroyMeshOnDelete")]
        private bool m_PreserveMeshAssetOnDestroy;

        [SerializeField]
        internal string assetGuid;

        [SerializeField]
        private Mesh m_Mesh;

        [SerializeField]
        private ushort m_VersionIndex;

        [SerializeField]
        private bool m_IsSelectable = true;

        [SerializeField]
        private int[] m_SelectedFaces = Array.Empty<int>();

        [SerializeField]
        private Edge[] m_SelectedEdges = Array.Empty<Edge>();

        [SerializeField]
        private int[] m_SelectedVertices = Array.Empty<int>();

        // Non-serialized runtime caches
        [NonSerialized] private Vector3[] m_Normals;
        [NonSerialized] private Dictionary<int, int> m_SharedVertexLookup;
        [NonSerialized] private Dictionary<int, int> m_SharedTextureLookup;
        [NonSerialized] private MeshFilter m_MeshFilter;
        [NonSerialized] private MeshRenderer m_MeshRenderer;
        [NonSerialized] private bool m_UserCollisions;

        [NonSerialized] private ReadOnlyCollection<Vector3> m_PositionsView;
        [NonSerialized] private ReadOnlyCollection<Face> m_FacesView;
        [NonSerialized] private ReadOnlyCollection<SharedVertex> m_SharedVerticesView;
        [NonSerialized] private ReadOnlyCollection<Vector2> m_TexturesView;
        [NonSerialized] private ReadOnlyCollection<Color> m_ColorsView;
        [NonSerialized] private ReadOnlyCollection<Vector3> m_NormalsView;
        [NonSerialized] private ReadOnlyCollection<Vector4> m_TangentsView;
        [NonSerialized] private ReadOnlyCollection<int> m_SelectedFacesView;
        [NonSerialized] private ReadOnlyCollection<Edge> m_SelectedEdgesView;
        [NonSerialized] private ReadOnlyCollection<int> m_SelectedVerticesView;

        public static event Action<ProBuilderMesh> elementSelectionChanged;
        public static event Action<ProBuilderMesh> meshWillBeDestroyed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetStaticEvents()
        {
            // Keep static state clean on domain reload / Fast Enter Play Mode
        }

        // Internal fast accessors (zero allocations)
        internal Face[] facesInternal
        {
            get => m_Faces ?? Array.Empty<Face>();
            set { m_Faces = value ?? Array.Empty<Face>(); m_FacesView = null; }
        }

        internal Vector3[] positionsInternal
        {
            get => m_Positions ?? Array.Empty<Vector3>();
            set { m_Positions = value ?? Array.Empty<Vector3>(); m_PositionsView = null; }
        }

        internal SharedVertex[] sharedVerticesInternal
        {
            get => m_SharedVertices ?? Array.Empty<SharedVertex>();
            set
            {
                m_SharedVertices = value ?? Array.Empty<SharedVertex>();
                m_SharedVerticesView = null;
                m_SharedVertexLookup = null;
            }
        }

        internal SharedVertex[] sharedTexturesInternal
        {
            get => m_SharedTextures ?? Array.Empty<SharedVertex>();
            set
            {
                m_SharedTextures = value ?? Array.Empty<SharedVertex>();
                m_SharedTextureLookup = null;
            }
        }

        internal Vector2[] texturesInternal
        {
            get => m_Textures0;
            set { m_Textures0 = value; m_TexturesView = null; }
        }

        internal Color[] colorsInternal
        {
            get => m_Colors;
            set { m_Colors = value; m_ColorsView = null; }
        }

        internal Vector3[] normalsInternal
        {
            get => m_Normals;
            set { m_Normals = value; m_NormalsView = null; }
        }

        internal Vector4[] tangentsInternal
        {
            get => m_Tangents;
            set { m_Tangents = value; m_TangentsView = null; }
        }

        internal List<Vector4> textures2Internal
        {
            get => m_Textures2;
            set => m_Textures2 = value;
        }

        internal List<Vector4> textures3Internal
        {
            get => m_Textures3;
            set => m_Textures3 = value;
        }

        internal Mesh mesh
        {
            get
            {
                if (m_Mesh == null && filter != null)
                    m_Mesh = filter.sharedMesh;
                return m_Mesh;
            }
            set
            {
                m_Mesh = value;
                if (filter != null)
                    filter.sharedMesh = value;
            }
        }

        internal ushort versionIndex => m_VersionIndex;

        internal MeshFilter filter
        {
            get
            {
                if (m_MeshFilter == null)
                {
                    m_MeshFilter = GetComponent<MeshFilter>();
                    if (m_MeshFilter == null)
                        m_MeshFilter = gameObject.AddComponent<MeshFilter>();
                }
                return m_MeshFilter;
            }
        }

        internal MeshRenderer renderer
        {
            get
            {
                if (m_MeshRenderer == null)
                    m_MeshRenderer = GetComponent<MeshRenderer>();
                return m_MeshRenderer;
            }
        }

        internal Dictionary<int, int> sharedVertexLookup
        {
            get
            {
                if (m_SharedVertexLookup == null)
                {
                    m_SharedVertexLookup = new Dictionary<int, int>(m_Positions != null ? m_Positions.Length : 0);
                    SharedVertex.GetSharedVertexLookup(m_SharedVertices, m_SharedVertexLookup);
                }
                return m_SharedVertexLookup;
            }
        }

        internal Dictionary<int, int> sharedTextureLookup
        {
            get
            {
                if (m_SharedTextureLookup == null)
                {
                    m_SharedTextureLookup = new Dictionary<int, int>();
                    SharedVertex.GetSharedVertexLookup(m_SharedTextures, m_SharedTextureLookup);
                }
                return m_SharedTextureLookup;
            }
        }

        // Public properties
        public bool userCollisions { get => m_UserCollisions; set => m_UserCollisions = value; }

        public UnwrapParameters unwrapParameters
        {
            get
            {
                if (m_UnwrapParameters == null)
                    m_UnwrapParameters = new UnwrapParameters();
                return m_UnwrapParameters;
            }
            set => m_UnwrapParameters = value;
        }

        public bool preserveMeshAssetOnDestroy
        {
            get => m_PreserveMeshAssetOnDestroy;
            set => m_PreserveMeshAssetOnDestroy = value;
        }

        public bool selectable
        {
            get => m_IsSelectable;
            set => m_IsSelectable = value;
        }

        public IList<Face> faces
        {
            get
            {
                if (m_FacesView == null)
                    m_FacesView = new ReadOnlyCollection<Face>(m_Faces ?? Array.Empty<Face>());
                return m_FacesView;
            }
            set
            {
                if (value == null)
                    throw new ArgumentNullException(nameof(value));
                if (value is Face[] arr)
                    m_Faces = arr;
                else
                {
                    m_Faces = new Face[value.Count];
                    for (int i = 0; i < value.Count; i++) m_Faces[i] = value[i];
                }
                m_FacesView = null;
            }
        }

        public IList<Vector3> positions
        {
            get
            {
                if (m_PositionsView == null)
                    m_PositionsView = new ReadOnlyCollection<Vector3>(m_Positions ?? Array.Empty<Vector3>());
                return m_PositionsView;
            }
            set
            {
                if (value == null)
                    throw new ArgumentNullException(nameof(value));
                if (value is Vector3[] arr)
                    m_Positions = arr;
                else
                {
                    m_Positions = new Vector3[value.Count];
                    for (int i = 0; i < value.Count; i++) m_Positions[i] = value[i];
                }
                m_PositionsView = null;
            }
        }

        public IList<SharedVertex> sharedVertices
        {
            get
            {
                if (m_SharedVerticesView == null)
                    m_SharedVerticesView = new ReadOnlyCollection<SharedVertex>(m_SharedVertices ?? Array.Empty<SharedVertex>());
                return m_SharedVerticesView;
            }
            set
            {
                if (value == null)
                    throw new ArgumentNullException(nameof(value));
                if (value is SharedVertex[] arr)
                    m_SharedVertices = arr;
                else
                {
                    m_SharedVertices = new SharedVertex[value.Count];
                    for (int i = 0; i < value.Count; i++) m_SharedVertices[i] = value[i];
                }
                m_SharedVerticesView = null;
                m_SharedVertexLookup = null;
            }
        }

        public IList<Color> colors
        {
            get
            {
                if (m_Colors == null) return null;
                if (m_ColorsView == null)
                    m_ColorsView = new ReadOnlyCollection<Color>(m_Colors);
                return m_ColorsView;
            }
            set
            {
                if (value == null)
                {
                    m_Colors = null;
                }
                else
                {
                    if (value.Count != vertexCount && value.Count != 0)
                        throw new ArgumentOutOfRangeException(nameof(value), "Colors length must match vertexCount.");
                    if (value is Color[] arr) m_Colors = arr;
                    else
                    {
                        m_Colors = new Color[value.Count];
                        for (int i = 0; i < value.Count; i++) m_Colors[i] = value[i];
                    }
                }
                m_ColorsView = null;
            }
        }

        public IList<Vector3> normals
        {
            get
            {
                if (m_Normals == null) return null;
                if (m_NormalsView == null)
                    m_NormalsView = new ReadOnlyCollection<Vector3>(m_Normals);
                return m_NormalsView;
            }
        }

        public IList<Vector4> tangents
        {
            get
            {
                if (m_Tangents == null) return null;
                if (m_TangentsView == null)
                    m_TangentsView = new ReadOnlyCollection<Vector4>(m_Tangents);
                return m_TangentsView;
            }
            set
            {
                if (value == null)
                {
                    m_Tangents = null;
                }
                else
                {
                    if (value is Vector4[] arr) m_Tangents = arr;
                    else
                    {
                        m_Tangents = new Vector4[value.Count];
                        for (int i = 0; i < value.Count; i++) m_Tangents[i] = value[i];
                    }
                }
                m_TangentsView = null;
            }
        }

        public IList<Vector2> textures
        {
            get
            {
                if (m_Textures0 == null) return null;
                if (m_TexturesView == null)
                    m_TexturesView = new ReadOnlyCollection<Vector2>(m_Textures0);
                return m_TexturesView;
            }
            set
            {
                if (value == null)
                {
                    m_Textures0 = null;
                }
                else
                {
                    if (value is Vector2[] arr) m_Textures0 = arr;
                    else
                    {
                        m_Textures0 = new Vector2[value.Count];
                        for (int i = 0; i < value.Count; i++) m_Textures0[i] = value[i];
                    }
                }
                m_TexturesView = null;
            }
        }

        public int vertexCount => m_Positions != null ? m_Positions.Length : 0;
        public int faceCount => m_Faces != null ? m_Faces.Length : 0;

        public int edgeCount
        {
            get
            {
                if (m_Faces == null) return 0;
                int count = 0;
                for (int i = 0; i < m_Faces.Length; i++)
                {
                    var f = m_Faces[i];
                    if (f != null) count += f.edgesInternal.Length;
                }
                return count;
            }
        }

        public int indexCount
        {
            get
            {
                if (m_Faces == null) return 0;
                int count = 0;
                for (int i = 0; i < m_Faces.Length; i++)
                {
                    var f = m_Faces[i];
                    if (f != null && f.indexesInternal != null)
                        count += f.indexesInternal.Length;
                }
                return count;
            }
        }

        public int triangleCount
        {
            get
            {
                if (m_Faces == null) return 0;
                int count = 0;
                for (int i = 0; i < m_Faces.Length; i++)
                {
                    var f = m_Faces[i];
                    if (f != null && f.indexesInternal != null)
                        count += f.indexesInternal.Length / 3;
                }
                return count;
            }
        }

        public MeshSyncState meshSyncState
        {
            get
            {
                if (m_MeshFilter == null) m_MeshFilter = GetComponent<MeshFilter>();
                if (m_MeshFilter == null || m_MeshFilter.sharedMesh == null)
                    return MeshSyncState.Null;
                if (m_Mesh != null && !ReferenceEquals(m_MeshFilter.sharedMesh, m_Mesh))
                    return MeshSyncState.InstanceIDMismatch;
                if (m_MeshFilter.sharedMesh.vertexCount != vertexCount)
                    return MeshSyncState.NeedsRebuild;
                return MeshSyncState.InSync;
            }
        }

        public int selectedFaceCount => m_SelectedFaces != null ? m_SelectedFaces.Length : 0;
        public int selectedVertexCount => m_SelectedVertices != null ? m_SelectedVertices.Length : 0;
        public int selectedEdgeCount => m_SelectedEdges != null ? m_SelectedEdges.Length : 0;

        public ReadOnlyCollection<int> selectedFaceIndexes
        {
            get
            {
                if (m_SelectedFacesView == null)
                    m_SelectedFacesView = new ReadOnlyCollection<int>(m_SelectedFaces ?? Array.Empty<int>());
                return m_SelectedFacesView;
            }
        }

        public ReadOnlyCollection<Edge> selectedEdges
        {
            get
            {
                if (m_SelectedEdgesView == null)
                    m_SelectedEdgesView = new ReadOnlyCollection<Edge>(m_SelectedEdges ?? Array.Empty<Edge>());
                return m_SelectedEdgesView;
            }
        }

        public ReadOnlyCollection<int> selectedVertices
        {
            get
            {
                if (m_SelectedVerticesView == null)
                    m_SelectedVerticesView = new ReadOnlyCollection<int>(m_SelectedVertices ?? Array.Empty<int>());
                return m_SelectedVerticesView;
            }
        }

        // Lifecycle
        private void Awake()
        {
            m_MeshFilter = GetComponent<MeshFilter>();
            if (m_MeshFilter == null)
                m_MeshFilter = gameObject.AddComponent<MeshFilter>();
            m_MeshRenderer = GetComponent<MeshRenderer>();

            UpgradeLegacyFormatIfNeeded();

            if (vertexCount > 0 && faceCount > 0 && (m_MeshFilter.sharedMesh == null || m_MeshFilter.sharedMesh.vertexCount != vertexCount))
            {
                ToMesh();
                Refresh();
            }
        }

        private void UpgradeLegacyFormatIfNeeded()
        {
            if (m_MeshFormatVersion >= k_MeshFormatVersion)
                return;

            // Legacy v0: migrate per-face serialized Face.material references into MeshRenderer.sharedMaterials + Face.submeshIndex
            if (m_MeshFormatVersion < 1 && m_Faces != null && m_Faces.Length > 0)
            {
                var mr = renderer;
                var materials = mr != null && mr.sharedMaterials != null
                    ? new List<Material>(mr.sharedMaterials)
                    : new List<Material>();
                bool updatedMaterials = false;

                for (int i = 0; i < m_Faces.Length; i++)
                {
                    var f = m_Faces[i];
                    if (f == null) continue;
#pragma warning disable CS0618
                    var legacyMat = f.material;
                    if (legacyMat != null)
                    {
                        int matIdx = materials.IndexOf(legacyMat);
                        if (matIdx < 0)
                        {
                            matIdx = materials.Count;
                            materials.Add(legacyMat);
                            updatedMaterials = true;
                        }
                        f.submeshIndex = matIdx;
                        f.material = null;
                    }
#pragma warning restore CS0618
                }

                if (updatedMaterials && mr != null)
                    mr.sharedMaterials = materials.ToArray();
            }

            // Legacy v0/v1: normalize legacy zero-scale AutoUnwrapSettings
            if (m_MeshFormatVersion < 2 && m_Faces != null)
            {
                for (int i = 0; i < m_Faces.Length; i++)
                {
                    var f = m_Faces[i];
                    if (f == null) continue;
                    var uv = f.uv;
                    if (Mathf.Approximately(uv.scale.x, 0f) && Mathf.Approximately(uv.scale.y, 0f))
                    {
                        uv.scale = Vector2.one;
                        f.uv = uv;
                    }
                }
            }

            m_MeshFormatVersion = k_MeshFormatVersion;
        }

        private void Reset()
        {
            m_MeshFilter = GetComponent<MeshFilter>();
            if (m_MeshFilter == null)
                m_MeshFilter = gameObject.AddComponent<MeshFilter>();
            m_MeshRenderer = GetComponent<MeshRenderer>();
        }

        private void OnDestroy()
        {
            if (m_MeshFilter != null)
                m_MeshFilter.hideFlags = HideFlags.None;

            if (!m_PreserveMeshAssetOnDestroy)
            {
                bool isEditModeDelete = Application.isEditor && !Application.isPlaying && Time.frameCount > 0;
                if (isEditModeDelete && meshWillBeDestroyed != null)
                {
                    meshWillBeDestroyed(this);
                }
                else if (m_Mesh != null)
                {
                    if (Application.isPlaying)
                        Destroy(m_Mesh);
                    else
                        DestroyImmediate(m_Mesh);
                    m_Mesh = null;
                }
            }
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
            m_SharedVertexLookup = null;
            m_SharedTextureLookup = null;
            m_PositionsView = null;
            m_FacesView = null;
            m_SharedVerticesView = null;
            m_TexturesView = null;
            m_ColorsView = null;
            m_NormalsView = null;
            m_TangentsView = null;
            m_SelectedFacesView = null;
            m_SelectedEdgesView = null;
            m_SelectedVerticesView = null;

            if (m_UnwrapParameters == null)
                m_UnwrapParameters = new UnwrapParameters();

            if (m_Faces != null)
            {
                for (int i = 0; i < m_Faces.Length; i++)
                    m_Faces[i]?.InvalidateCache();
            }
        }

        // Factory methods
        public static ProBuilderMesh Create()
        {
            var go = new GameObject("New ProBuilder Object");
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            var pb = go.AddComponent<ProBuilderMesh>();
            pb.m_MeshFilter = mf;
            pb.m_MeshRenderer = mr;
            mr.sharedMaterial = BuiltinMaterials.defaultMaterial;
            pb.Clear();
            return pb;
        }

        public static ProBuilderMesh Create(IEnumerable<Vector3> positions, IEnumerable<Face> faces)
        {
            var pb = Create();
            pb.RebuildWithPositionsAndFaces(positions, faces);
            return pb;
        }

        public static ProBuilderMesh Create(
            IList<Vertex> vertices,
            IList<Face> faces,
            IList<SharedVertex> sharedVertices = null,
            IList<SharedVertex> sharedTextures = null,
            IList<Material> materials = null)
        {
            var pb = Create();
            pb.SetVertices(vertices);
            if (faces != null) pb.faces = faces;
            if (sharedVertices != null)
                pb.sharedVertices = sharedVertices;
            else if (pb.m_Positions != null)
                pb.sharedVerticesInternal = SharedVertex.GetSharedVerticesWithPositions(pb.m_Positions);

            if (sharedTextures != null)
            {
                var st = new SharedVertex[sharedTextures.Count];
                for (int i = 0; i < sharedTextures.Count; i++) st[i] = sharedTextures[i];
                pb.sharedTexturesInternal = st;
            }

            if (materials != null && materials.Count > 0 && pb.renderer != null)
            {
                var arr = new Material[materials.Count];
                for (int i = 0; i < materials.Count; i++) arr[i] = materials[i];
                pb.renderer.sharedMaterials = arr;
            }

            pb.ToMesh();
            pb.Refresh();
            return pb;
        }

        // Core operations
        public void Clear()
        {
            m_Faces = Array.Empty<Face>();
            m_Positions = Array.Empty<Vector3>();
            m_Textures0 = Array.Empty<Vector2>();
            m_Textures2 = null;
            m_Textures3 = null;
            m_Tangents = null;
            m_Normals = null;
            m_Colors = null;
            m_SharedVertices = Array.Empty<SharedVertex>();
            m_SharedTextures = Array.Empty<SharedVertex>();
            m_SelectedFaces = Array.Empty<int>();
            m_SelectedEdges = Array.Empty<Edge>();
            m_SelectedVertices = Array.Empty<int>();
            InvalidateAllCaches();
        }

        internal void InvalidateAllCaches()
        {
            m_SharedVertexLookup = null;
            m_SharedTextureLookup = null;
            m_PositionsView = null;
            m_FacesView = null;
            m_SharedVerticesView = null;
            m_TexturesView = null;
            m_ColorsView = null;
            m_NormalsView = null;
            m_TangentsView = null;
            m_SelectedFacesView = null;
            m_SelectedEdgesView = null;
            m_SelectedVerticesView = null;
        }

        public void RebuildWithPositionsAndFaces(IEnumerable<Vector3> vertices, IEnumerable<Face> faces)
        {
            if (vertices == null) throw new ArgumentNullException(nameof(vertices));
            if (faces == null) throw new ArgumentNullException(nameof(faces));

            Clear();
            m_Positions = vertices is Vector3[] pa ? (Vector3[])pa.Clone() : new List<Vector3>(vertices).ToArray();
            m_Faces = faces is Face[] fa ? (Face[])fa.Clone() : new List<Face>(faces).ToArray();
            m_SharedVertices = SharedVertex.GetSharedVerticesWithPositions(m_Positions);
            InvalidateAllCaches();
            ToMesh();
            Refresh();
        }

        public void CopyFrom(ProBuilderMesh other)
        {
            if (other == null)
                throw new ArgumentNullException(nameof(other));

            Clear();
            m_Positions = other.m_Positions != null ? (Vector3[])other.m_Positions.Clone() : Array.Empty<Vector3>();

            int fCount = other.m_Faces != null ? other.m_Faces.Length : 0;
            m_Faces = new Face[fCount];
            for (int i = 0; i < fCount; i++)
                m_Faces[i] = new Face(other.m_Faces[i]);

            int svCount = other.m_SharedVertices != null ? other.m_SharedVertices.Length : 0;
            m_SharedVertices = new SharedVertex[svCount];
            for (int i = 0; i < svCount; i++)
                m_SharedVertices[i] = new SharedVertex(other.m_SharedVertices[i]);

            int stCount = other.m_SharedTextures != null ? other.m_SharedTextures.Length : 0;
            m_SharedTextures = new SharedVertex[stCount];
            for (int i = 0; i < stCount; i++)
                m_SharedTextures[i] = new SharedVertex(other.m_SharedTextures[i]);

            m_Textures0 = other.m_Textures0 != null ? (Vector2[])other.m_Textures0.Clone() : null;
            m_Textures2 = other.m_Textures2 != null ? new List<Vector4>(other.m_Textures2) : null;
            m_Textures3 = other.m_Textures3 != null ? new List<Vector4>(other.m_Textures3) : null;
            m_Tangents = other.m_Tangents != null ? (Vector4[])other.m_Tangents.Clone() : null;
            m_Normals = other.m_Normals != null ? (Vector3[])other.m_Normals.Clone() : null;
            m_Colors = other.m_Colors != null ? (Color[])other.m_Colors.Clone() : null;
            m_UnwrapParameters = other.m_UnwrapParameters != null ? new UnwrapParameters(other.m_UnwrapParameters) : new UnwrapParameters();
            m_PreserveMeshAssetOnDestroy = other.m_PreserveMeshAssetOnDestroy;
            m_IsSelectable = other.m_IsSelectable;

            if (other.renderer != null && renderer != null && other.renderer.sharedMaterials != null)
                renderer.sharedMaterials = (Material[])other.renderer.sharedMaterials.Clone();

            InvalidateAllCaches();
        }

        public void MakeUnique()
        {
            var src = mesh;
            var copy = src != null ? MeshUtility.DeepCopy(src) : new Mesh();
            copy.name = $"pb_Mesh{GetInstanceID()}";
            mesh = copy;
        }

        public void ToMesh(MeshTopology preferredTopology = MeshTopology.Triangles)
        {
            UpgradeLegacyFormatIfNeeded();

            if (m_Mesh == null)
            {
                m_Mesh = new Mesh { name = $"pb_Mesh{GetInstanceID()}" };
            }
            if (filter.sharedMesh != m_Mesh)
                filter.sharedMesh = m_Mesh;

            MeshUtility.Compile(this, m_Mesh, preferredTopology);
            unchecked { m_VersionIndex++; }
        }

        public void Refresh(RefreshMask mask = RefreshMask.All)
        {
            UpgradeLegacyFormatIfNeeded();

            if (m_Mesh == null)
            {
                if (filter != null && filter.sharedMesh != null)
                    m_Mesh = filter.sharedMesh;
                else
                    ToMesh();
            }

            int vCount = vertexCount;
            if (vCount == 0 || m_Mesh == null)
                return;

            if (m_Mesh.vertexCount != vCount)
                ToMesh();

            bool doUV = (mask & RefreshMask.UV) != 0;
            bool doColors = (mask & RefreshMask.Colors) != 0;
            bool doNormals = (mask & RefreshMask.Normals) != 0;
            bool doTangents = (mask & RefreshMask.Tangents) != 0;
            bool doCollisions = (mask & RefreshMask.Collisions) != 0;
            bool doBounds = (mask & RefreshMask.Bounds) == RefreshMask.Bounds;

            if (doUV)
            {
                RefreshUV(m_Faces);
                if (m_Textures0 != null && m_Textures0.Length == vCount)
                    m_Mesh.uv = m_Textures0;
                if (m_Textures2 != null && m_Textures2.Count == vCount)
                    m_Mesh.SetUVs(2, m_Textures2);
                if (m_Textures3 != null && m_Textures3.Count == vCount)
                    m_Mesh.SetUVs(3, m_Textures3);
            }

            if (doColors)
            {
                if (m_Colors != null && m_Colors.Length == vCount)
                    m_Mesh.colors = m_Colors;
                else
                    m_Mesh.colors = null;
            }

            if (doNormals)
            {
                Normals.CalculateNormals(this);
                if (m_Normals != null && m_Normals.Length == vCount)
                    m_Mesh.normals = m_Normals;
            }

            if (doTangents)
            {
                if (m_Normals == null || m_Normals.Length != vCount)
                {
                    Normals.CalculateNormals(this);
                    if (m_Normals != null && m_Normals.Length == vCount)
                        m_Mesh.normals = m_Normals;
                }
                if (m_Textures0 == null || m_Textures0.Length != vCount)
                {
                    RefreshUV(m_Faces);
                    if (m_Textures0 != null && m_Textures0.Length == vCount)
                        m_Mesh.uv = m_Textures0;
                }
                Normals.CalculateTangents(this);
                if (m_Tangents != null && m_Tangents.Length == vCount)
                    m_Mesh.tangents = m_Tangents;
            }

            if (doBounds || doNormals)
                m_Mesh.RecalculateBounds();

            if (doCollisions)
            {
                var col = GetComponent<MeshCollider>();
                if (col != null)
                {
                    col.sharedMesh = null;
                    col.sharedMesh = m_Mesh;
                }
            }
        }

        public void RefreshUV(IEnumerable<Face> facesToRefresh)
        {
            if (facesToRefresh == null || m_Positions == null || m_Positions.Length == 0)
                return;

            if (m_Textures0 == null || m_Textures0.Length != m_Positions.Length)
            {
                m_Textures0 = new Vector2[m_Positions.Length];
                m_TexturesView = null;
            }

            foreach (var f in facesToRefresh)
            {
                if (f != null && !f.manualUV)
                    UvUnwrapping.Unwrap(this, f);
            }

            if (m_Mesh != null && m_Mesh.vertexCount == m_Textures0.Length)
                m_Mesh.uv = m_Textures0;
        }

        // Vertex / Channel accessors
        public bool HasArrays(MeshArrays channels)
        {
            int vc = vertexCount;
            if ((channels & MeshArrays.Position) != 0 && (m_Positions == null || m_Positions.Length != vc)) return false;
            if ((channels & MeshArrays.Texture0) != 0 && (m_Textures0 == null || m_Textures0.Length != vc)) return false;
            if ((channels & MeshArrays.Texture1) != 0 && (m_Mesh == null || !m_Mesh.HasVertexAttribute(VertexAttribute.TexCoord1) || m_Mesh.vertexCount != vc)) return false;
            if ((channels & MeshArrays.Texture2) != 0 && (m_Textures2 == null || m_Textures2.Count != vc)) return false;
            if ((channels & MeshArrays.Texture3) != 0 && (m_Textures3 == null || m_Textures3.Count != vc)) return false;
            if ((channels & MeshArrays.Color) != 0 && (m_Colors == null || m_Colors.Length != vc)) return false;
            if ((channels & MeshArrays.Normal) != 0 && (m_Normals == null || m_Normals.Length != vc)) return false;
            if ((channels & MeshArrays.Tangent) != 0 && (m_Tangents == null || m_Tangents.Length != vc)) return false;
            return true;
        }

        public Vertex[] GetVertices(IList<int> indexes = null)
        {
            int vc = vertexCount;
            int count = indexes != null ? indexes.Count : vc;
            var verts = new Vertex[count];

            bool hasPos = m_Positions != null && m_Positions.Length == vc;
            bool hasCol = m_Colors != null && m_Colors.Length == vc;
            bool hasNorm = m_Normals != null && m_Normals.Length == vc;
            bool hasTan = m_Tangents != null && m_Tangents.Length == vc;
            bool hasUv0 = m_Textures0 != null && m_Textures0.Length == vc;
            bool hasUv3 = m_Textures2 != null && m_Textures2.Count == vc;
            bool hasUv4 = m_Textures3 != null && m_Textures3.Count == vc;
            Vector2[] uv2 = m_Mesh != null ? m_Mesh.uv2 : null;
            bool hasUv2 = uv2 != null && uv2.Length == vc;

            for (int i = 0; i < count; i++)
            {
                int idx = indexes != null ? indexes[i] : i;
                var v = new Vertex();
                if (hasPos) v.position = m_Positions[idx];
                if (hasCol) v.color = m_Colors[idx];
                if (hasNorm) v.normal = m_Normals[idx];
                if (hasTan) v.tangent = m_Tangents[idx];
                if (hasUv0) v.uv0 = m_Textures0[idx];
                if (hasUv2) v.uv2 = uv2[idx];
                if (hasUv3) v.uv3 = m_Textures2[idx];
                if (hasUv4) v.uv4 = m_Textures3[idx];
                verts[i] = v;
            }
            return verts;
        }

        public void SetVertices(IList<Vertex> vertices, bool applyMesh = false)
        {
            if (vertices == null)
            {
                m_Positions = Array.Empty<Vector3>();
                m_Colors = null;
                m_Textures0 = null;
                m_Textures2 = null;
                m_Textures3 = null;
                m_Normals = null;
                m_Tangents = null;
                InvalidateAllCaches();
                return;
            }

            Vertex.GetArrays(vertices, out m_Positions, out m_Colors, out m_Textures0, out m_Normals, out m_Tangents, out var uv2, out m_Textures2, out m_Textures3);
            if (m_Positions == null) m_Positions = Array.Empty<Vector3>();
            InvalidateAllCaches();

            if (applyMesh && m_Mesh != null)
            {
                Vertex.SetMesh(m_Mesh, vertices);
                if (uv2 != null) m_Mesh.uv2 = uv2;
            }
        }

        public Color[] GetColors()
        {
            if (m_Colors == null || m_Colors.Length != vertexCount)
            {
                var res = new Color[vertexCount];
                for (int i = 0; i < res.Length; i++) res[i] = Color.white;
                return res;
            }
            return (Color[])m_Colors.Clone();
        }

        public Vector3[] GetNormals()
        {
            if (m_Normals == null || m_Normals.Length != vertexCount)
                Normals.CalculateNormals(this);
            return m_Normals != null ? (Vector3[])m_Normals.Clone() : Array.Empty<Vector3>();
        }

        public Vector4[] GetTangents()
        {
            if (m_Tangents == null || m_Tangents.Length != vertexCount)
                Normals.CalculateTangents(this);
            return m_Tangents != null ? (Vector4[])m_Tangents.Clone() : Array.Empty<Vector4>();
        }

        public void GetUVs(int channel, List<Vector4> uvs)
        {
            if (uvs == null)
                throw new ArgumentNullException(nameof(uvs));
            uvs.Clear();

            switch (channel)
            {
                case 0:
                    if (m_Textures0 != null)
                    {
                        if (uvs.Capacity < m_Textures0.Length) uvs.Capacity = m_Textures0.Length;
                        for (int i = 0; i < m_Textures0.Length; i++)
                        {
                            var t = m_Textures0[i];
                            uvs.Add(new Vector4(t.x, t.y, 0f, 0f));
                        }
                    }
                    break;
                case 1:
                    if (m_Mesh != null)
                        m_Mesh.GetUVs(1, uvs);
                    break;
                case 2:
                    if (m_Textures2 != null)
                    {
                        if (uvs.Capacity < m_Textures2.Count) uvs.Capacity = m_Textures2.Count;
                        for (int i = 0; i < m_Textures2.Count; i++) uvs.Add(m_Textures2[i]);
                    }
                    break;
                case 3:
                    if (m_Textures3 != null)
                    {
                        if (uvs.Capacity < m_Textures3.Count) uvs.Capacity = m_Textures3.Count;
                        for (int i = 0; i < m_Textures3.Count; i++) uvs.Add(m_Textures3[i]);
                    }
                    break;
            }
        }

        public void SetUVs(int channel, List<Vector4> uvs)
        {
            switch (channel)
            {
                case 0:
                    if (uvs == null) m_Textures0 = null;
                    else
                    {
                        m_Textures0 = new Vector2[uvs.Count];
                        for (int i = 0; i < uvs.Count; i++)
                            m_Textures0[i] = new Vector2(uvs[i].x, uvs[i].y);
                    }
                    m_TexturesView = null;
                    if (m_Mesh != null && m_Textures0 != null && m_Mesh.vertexCount == m_Textures0.Length)
                        m_Mesh.uv = m_Textures0;
                    break;
                case 1:
                    if (m_Mesh != null && uvs != null)
                        m_Mesh.SetUVs(1, uvs);
                    break;
                case 2:
                    m_Textures2 = uvs != null ? new List<Vector4>(uvs) : null;
                    if (m_Mesh != null && m_Textures2 != null && m_Mesh.vertexCount == m_Textures2.Count)
                        m_Mesh.SetUVs(2, m_Textures2);
                    break;
                case 3:
                    m_Textures3 = uvs != null ? new List<Vector4>(uvs) : null;
                    if (m_Mesh != null && m_Textures3 != null && m_Mesh.vertexCount == m_Textures3.Count)
                        m_Mesh.SetUVs(3, m_Textures3);
                    break;
            }
        }

        public void SetFaceColor(Face face, Color color)
        {
            if (face == null) throw new ArgumentNullException(nameof(face));
            int vc = vertexCount;
            if (m_Colors == null || m_Colors.Length != vc)
            {
                m_Colors = new Color[vc];
                for (int i = 0; i < vc; i++) m_Colors[i] = Color.white;
                m_ColorsView = null;
            }
            var dist = face.distinctIndexesInternal;
            for (int i = 0; i < dist.Length; i++)
            {
                int idx = dist[i];
                if ((uint)idx < (uint)vc)
                    m_Colors[idx] = color;
            }
        }

        public void SetMaterial(IEnumerable<Face> faces, Material material)
        {
            if (faces == null) return;
            var mr = renderer;
            int submeshIdx = 0;
            if (mr != null)
            {
                var mats = mr.sharedMaterials;
                int existing = -1;
                if (mats != null)
                {
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == material) { existing = i; break; }
                    }
                }
                if (existing >= 0)
                {
                    submeshIdx = existing;
                }
                else
                {
                    int oldLen = mats != null ? mats.Length : 0;
                    var next = new Material[oldLen + 1];
                    if (oldLen > 0) Array.Copy(mats, next, oldLen);
                    next[oldLen] = material;
                    mr.sharedMaterials = next;
                    submeshIdx = oldLen;
                }
            }

            foreach (var f in faces)
            {
                if (f != null)
                    f.submeshIndex = submeshIdx;
            }
        }

        // Coincident vertex lookups (zero-alloc on single-vertex overload!)
        public void GetCoincidentVertices(int vertex, List<int> coincident)
        {
            if (coincident == null)
                throw new ArgumentNullException(nameof(coincident));
            coincident.Clear();

            var lookup = sharedVertexLookup;
            if (m_SharedVertices != null && lookup.TryGetValue(vertex, out int groupIdx) && (uint)groupIdx < (uint)m_SharedVertices.Length)
            {
                var arr = m_SharedVertices[groupIdx].arrayInternal;
                if (arr != null)
                {
                    for (int i = 0; i < arr.Length; i++)
                        coincident.Add(arr[i]);
                    return;
                }
            }
            if ((uint)vertex < (uint)vertexCount)
                coincident.Add(vertex);
        }

        public List<int> GetCoincidentVertices(IEnumerable<int> vertices)
        {
            var res = new List<int>();
            GetCoincidentVertices(vertices, res);
            return res;
        }

        public void GetCoincidentVertices(IEnumerable<int> vertices, List<int> coincident)
        {
            if (coincident == null) throw new ArgumentNullException(nameof(coincident));
            coincident.Clear();
            if (vertices == null) return;

            var lookup = sharedVertexLookup;
            var addedGroups = new HashSet<int>();
            foreach (int v in vertices)
            {
                if (m_SharedVertices != null && lookup.TryGetValue(v, out int g) && (uint)g < (uint)m_SharedVertices.Length)
                {
                    if (addedGroups.Add(g))
                    {
                        var arr = m_SharedVertices[g].arrayInternal;
                        if (arr != null)
                        {
                            for (int i = 0; i < arr.Length; i++)
                                coincident.Add(arr[i]);
                        }
                    }
                }
                else if ((uint)v < (uint)vertexCount)
                {
                    coincident.Add(v);
                }
            }
        }

        public void GetCoincidentVertices(IEnumerable<Edge> edges, List<int> coincident)
        {
            if (coincident == null) throw new ArgumentNullException(nameof(coincident));
            coincident.Clear();
            if (edges == null) return;
            var lookup = sharedVertexLookup;
            var addedGroups = new HashSet<int>();
            foreach (var e in edges)
            {
                AddVertexGroup(e.a, lookup, addedGroups, coincident);
                AddVertexGroup(e.b, lookup, addedGroups, coincident);
            }
        }

        public void GetCoincidentVertices(IEnumerable<Face> faces, List<int> coincident)
        {
            if (coincident == null) throw new ArgumentNullException(nameof(coincident));
            coincident.Clear();
            if (faces == null) return;
            var lookup = sharedVertexLookup;
            var addedGroups = new HashSet<int>();
            foreach (var f in faces)
            {
                if (f == null) continue;
                var dist = f.distinctIndexesInternal;
                for (int i = 0; i < dist.Length; i++)
                    AddVertexGroup(dist[i], lookup, addedGroups, coincident);
            }
        }

        private void AddVertexGroup(int v, Dictionary<int, int> lookup, HashSet<int> addedGroups, List<int> coincident)
        {
            if (m_SharedVertices != null && lookup.TryGetValue(v, out int g) && (uint)g < (uint)m_SharedVertices.Length)
            {
                if (addedGroups.Add(g))
                {
                    var arr = m_SharedVertices[g].arrayInternal;
                    if (arr != null)
                        for (int i = 0; i < arr.Length; i++) coincident.Add(arr[i]);
                }
            }
            else if ((uint)v < (uint)vertexCount)
            {
                coincident.Add(v);
            }
        }

        public void SetVerticesCoincident(IEnumerable<int> vertices)
        {
            if (vertices == null) return;
            var lookup = sharedVertexLookup;
            SharedVertex.SetCoincident(ref lookup, vertices);
            sharedVerticesInternal = SharedVertex.ToSharedVertices(lookup);
        }

        // Selection API
        public Face[] GetSelectedFaces()
        {
            if (m_SelectedFaces == null || m_SelectedFaces.Length == 0 || m_Faces == null)
                return Array.Empty<Face>();
            var list = new List<Face>(m_SelectedFaces.Length);
            for (int i = 0; i < m_SelectedFaces.Length; i++)
            {
                int idx = m_SelectedFaces[i];
                if ((uint)idx < (uint)m_Faces.Length)
                    list.Add(m_Faces[idx]);
            }
            return list.ToArray();
        }

        public void SetSelectedFaces(IEnumerable<Face> selected)
        {
            if (selected == null || m_Faces == null)
            {
                ClearSelection();
                return;
            }
            var selectedSet = new HashSet<Face>();
            foreach (var f in selected)
            {
                if (f != null) selectedSet.Add(f);
            }
            var idxList = new List<int>(selectedSet.Count);
            var edgeList = new List<Edge>(selectedSet.Count * 4);
            var vertSet = new HashSet<int>();
            if (selectedSet.Count > 0)
            {
                for (int fIdx = 0; fIdx < m_Faces.Length; fIdx++)
                {
                    var f = m_Faces[fIdx];
                    if (f != null && selectedSet.Contains(f))
                    {
                        idxList.Add(fIdx);
                        edgeList.AddRange(f.edgesInternal);
                        var dist = f.distinctIndexesInternal;
                        for (int i = 0; i < dist.Length; i++) vertSet.Add(dist[i]);
                    }
                }
            }
            m_SelectedFaces = idxList.ToArray();
            m_SelectedEdges = edgeList.ToArray();
            m_SelectedVertices = new int[vertSet.Count];
            vertSet.CopyTo(m_SelectedVertices);
            m_SelectedFacesView = null;
            m_SelectedEdgesView = null;
            m_SelectedVerticesView = null;
            elementSelectionChanged?.Invoke(this);
        }

        public void SetSelectedEdges(IEnumerable<Edge> edges)
        {
            if (edges == null)
            {
                ClearSelection();
                return;
            }
            var list = new List<Edge>(edges);
            var vertSet = new HashSet<int>();
            for (int i = 0; i < list.Count; i++)
            {
                vertSet.Add(list[i].a);
                vertSet.Add(list[i].b);
            }
            m_SelectedFaces = Array.Empty<int>();
            m_SelectedEdges = list.ToArray();
            m_SelectedVertices = new int[vertSet.Count];
            vertSet.CopyTo(m_SelectedVertices);
            m_SelectedFacesView = null;
            m_SelectedEdgesView = null;
            m_SelectedVerticesView = null;
            elementSelectionChanged?.Invoke(this);
        }

        public void SetSelectedVertices(IEnumerable<int> vertices)
        {
            if (vertices == null)
            {
                ClearSelection();
                return;
            }
            var list = new List<int>(vertices);
            m_SelectedFaces = Array.Empty<int>();
            m_SelectedEdges = Array.Empty<Edge>();
            m_SelectedVertices = list.ToArray();
            m_SelectedFacesView = null;
            m_SelectedEdgesView = null;
            m_SelectedVerticesView = null;
            elementSelectionChanged?.Invoke(this);
        }

        public void ClearSelection()
        {
            m_SelectedFaces = Array.Empty<int>();
            m_SelectedEdges = Array.Empty<Edge>();
            m_SelectedVertices = Array.Empty<int>();
            m_SelectedFacesView = null;
            m_SelectedEdgesView = null;
            m_SelectedVerticesView = null;
            elementSelectionChanged?.Invoke(this);
        }
    }
}
