using System;
using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    public partial class UniversalRendererData : ScriptableRendererData, ISerializationCallbackReceiver
    {
        public PostProcessData postProcessData;

        [SerializeField] private int m_AssetVersion = 2;
        [SerializeField] private LayerMask m_OpaqueLayerMask = -1;
        [SerializeField] private LayerMask m_TransparentLayerMask = -1;
        [SerializeField] private StencilStateData m_DefaultStencilState = new StencilStateData();
        [SerializeField] private bool m_ShadowTransparentReceive = true;
        [SerializeField] private RenderingMode m_RenderingMode = RenderingMode.Forward;
        [SerializeField] private DepthPrimingMode m_DepthPrimingMode = DepthPrimingMode.Disabled;
        [SerializeField] private CopyDepthMode m_CopyDepthMode = CopyDepthMode.AfterTransparents;
        [SerializeField] private DepthFormat m_DepthAttachmentFormat = DepthFormat.Default;
        [SerializeField] private DepthFormat m_DepthTextureFormat = DepthFormat.Default;
        [SerializeField] private bool m_AccurateGbufferNormals = false;
        [SerializeField] private IntermediateTextureMode m_IntermediateTextureMode = IntermediateTextureMode.Auto;

        public LayerMask opaqueLayerMask { get => m_OpaqueLayerMask; set { SetDirty(); m_OpaqueLayerMask = value; } }
        public LayerMask transparentLayerMask { get => m_TransparentLayerMask; set { SetDirty(); m_TransparentLayerMask = value; } }
        public StencilStateData defaultStencilState { get => m_DefaultStencilState; set { SetDirty(); m_DefaultStencilState = value; } }
        public bool shadowTransparentReceive { get => m_ShadowTransparentReceive; set { SetDirty(); m_ShadowTransparentReceive = value; } }
        public RenderingMode renderingMode { get => m_RenderingMode; set { SetDirty(); m_RenderingMode = value; } }
        public DepthPrimingMode depthPrimingMode { get => m_DepthPrimingMode; set { SetDirty(); m_DepthPrimingMode = value; } }
        public CopyDepthMode copyDepthMode { get => m_CopyDepthMode; set { SetDirty(); m_CopyDepthMode = value; } }
        public DepthFormat depthAttachmentFormat { get => m_DepthAttachmentFormat; set { SetDirty(); m_DepthAttachmentFormat = value; } }
        public DepthFormat depthTextureFormat { get => m_DepthTextureFormat; set { SetDirty(); m_DepthTextureFormat = value; } }
        public bool accurateGbufferNormals { get => m_AccurateGbufferNormals; set { SetDirty(); m_AccurateGbufferNormals = value; } }
        public IntermediateTextureMode intermediateTextureMode { get => m_IntermediateTextureMode; set { SetDirty(); m_IntermediateTextureMode = value; } }

        public UniversalRendererData() { }

        protected override ScriptableRenderer Create()
        {
            return new UniversalRenderer(this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void ISerializationCallbackReceiver.OnAfterDeserialize() { }

        [Serializable]
        internal partial class CreateUniversalRendererAsset { }
    }
}
