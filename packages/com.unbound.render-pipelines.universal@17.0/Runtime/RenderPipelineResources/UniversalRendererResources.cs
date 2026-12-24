// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class UniversalRendererResources : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private int m_Version;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_CopyDepthPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_CameraMotionVector;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_StencilDeferredPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_DBufferClear;
        bool UnityEngine.Rendering.IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild { get => default; }
        public global::UnityEngine.Shader cameraMotionVector { get; set; }
        public global::UnityEngine.Shader copyDepthPS { get; set; }
        public global::UnityEngine.Shader decalDBufferClear { get; set; }
        public global::UnityEngine.Shader stencilDeferredPS { get; set; }
        public int version { get => default; }
        public UniversalRendererResources() {  }
    }

}
