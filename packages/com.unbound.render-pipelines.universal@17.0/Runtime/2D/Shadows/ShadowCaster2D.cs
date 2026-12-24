using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    [DisallowMultipleComponent]
    public partial class ShadowCaster2D : ShadowCasterGroup2D, ISerializationCallbackReceiver
    {
        internal static readonly List<ShadowCaster2D> s_ActiveCasters = new List<ShadowCaster2D>(32);

        [SerializeField] private ComponentVersions m_ComponentVersion = ComponentVersions.Version_5;
        [SerializeField] private bool m_HasRenderer = false;
        [SerializeField] private bool m_UseRendererSilhouette = true;
        [SerializeField] private bool m_CastsShadows = true;
        [SerializeField] private bool m_SelfShadows = false;
        [SerializeField] private float m_AlphaCutoff = 0.0f;
        [SerializeField] private int[] m_ApplyToSortingLayers = null;
        [SerializeField] private Vector3[] m_ShapePath = null;
        [SerializeField] private int m_ShapePathHash = 0;
        [SerializeField] private int m_InstanceId = 0;
        [SerializeField] private Component m_ShadowShape2DComponent = null;
        [SerializeReference] private ShadowShape2DProvider m_ShadowShape2DProvider = null;
        [SerializeField] private ShadowCastingSources m_ShadowCastingSource = ShadowCastingSources.None;
        [SerializeField] internal ShadowMesh2D m_ShadowMesh = null;
        [SerializeField] private ShadowCastingOptions m_CastingOption = ShadowCastingOptions.CastShadow;
        [SerializeField] internal float m_PreviousTrimEdge = 0f;
        [SerializeField] internal int m_PreviousEdgeProcessing = 0;
        [SerializeField] internal int m_PreviousShadowCastingSource = 0;
        [SerializeField] internal Component m_PreviousShadowShape2DSource = null;

        public float alphaCutoff { get => m_AlphaCutoff; set => m_AlphaCutoff = Mathf.Clamp01(value); }
        public BoundingSphere boundingSphere => default;
        public ShadowCastingOptions castingOption { get => m_CastingOption; set => m_CastingOption = value; }
        public bool castsShadows { get => m_CastsShadows; set => m_CastsShadows = value; }
        public Mesh mesh => m_ShadowMesh != null ? m_ShadowMesh.m_Mesh : null;
        public bool selfShadows { get => m_SelfShadows; set => m_SelfShadows = value; }
        public Vector3[] shapePath => m_ShapePath;
        internal int[] applyToSortingLayers => m_ApplyToSortingLayers;
        public float trimEdge { get => m_PreviousTrimEdge; set => m_PreviousTrimEdge = value; }
        public bool useRendererSilhouette { get => m_UseRendererSilhouette; set => m_UseRendererSilhouette = value; }

        public ShadowCaster2D() { }
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }

        protected void OnEnable()
        {
            if (!s_ActiveCasters.Contains(this))
                s_ActiveCasters.Add(this);
        }

        protected void OnDisable()
        {
            s_ActiveCasters.Remove(this);
        }

        public void Update() { }

        internal enum ComponentVersions { Version_Unserialized = 0, Version_1 = 1, Version_2 = 2, Version_3 = 3, Version_4 = 4, Version_5 = 5 }
        public enum ShadowCastingOptions { SelfShadow = 0, CastShadow = 1, CastAndSelfShadow = 2, NoShadow = 3 }
        internal enum ShadowCastingSources { None = 0, ShapeEditor = 1, ShapeProvider = 2 }
    }
}
