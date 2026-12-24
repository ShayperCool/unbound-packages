// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    public partial class ForwardRendererData : global::UnityEngine.Rendering.Universal.ScriptableRendererData
    {
        public global::UnityEngine.Rendering.Universal.PostProcessData postProcessData;
        public global::UnityEngine.Rendering.Universal.ForwardRendererData.ShaderResources shaders;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.LayerMask m_OpaqueLayerMask;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.LayerMask m_TransparentLayerMask;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.StencilStateData m_DefaultStencilState;
        [global::UnityEngine.SerializeField]
        private bool m_ShadowTransparentReceive;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.RenderingMode m_RenderingMode;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.DepthPrimingMode m_DepthPrimingMode;
        [global::UnityEngine.SerializeField]
        private bool m_AccurateGbufferNormals;
        [global::UnityEngine.SerializeField]
        private bool m_ClusteredRendering;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.TileSize m_TileSize;
        public bool accurateGbufferNormals { get; set; }
        public global::UnityEngine.Rendering.Universal.StencilStateData defaultStencilState { get; set; }
        public global::UnityEngine.LayerMask opaqueLayerMask { get; set; }
        public global::UnityEngine.Rendering.Universal.RenderingMode renderingMode { get; set; }
        public bool shadowTransparentReceive { get; set; }
        public global::UnityEngine.LayerMask transparentLayerMask { get; set; }
        public ForwardRendererData() {  }
        protected override global::UnityEngine.Rendering.Universal.ScriptableRenderer Create() { return default; }

        [global::System.Serializable]
        public sealed partial class ShaderResources
        {
            public global::UnityEngine.Shader blitPS;
            public global::UnityEngine.Shader cameraMotionVector;
            public global::UnityEngine.Shader copyDepthPS;
            public global::UnityEngine.Shader fallbackErrorPS;
            public global::UnityEngine.Shader fallbackLoadingPS;
            public global::UnityEngine.Shader materialErrorPS;
            public global::UnityEngine.Shader objectMotionVector;
            public global::UnityEngine.Shader samplingPS;
            public global::UnityEngine.Shader screenSpaceShadowPS;
            public global::UnityEngine.Shader stencilDeferredPS;
            [global::UnityEngine.SerializeField]
            internal global::UnityEngine.Shader coreBlitPS;
            [global::UnityEngine.SerializeField]
            internal global::UnityEngine.Shader coreBlitColorAndDepthPS;
            public ShaderResources() {  }
        }
    }

}
