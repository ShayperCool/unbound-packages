// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class UniversalRenderPipelineRuntimeTextures : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private int m_Version;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Texture2D m_BlueNoise64LTex;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Texture2D m_BayerMatrixTex;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Texture2D m_DebugFontTex;
        bool UnityEngine.Rendering.IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild { get => default; }
        public global::UnityEngine.Texture2D bayerMatrixTex { get; set; }
        public global::UnityEngine.Texture2D blueNoise64LTex { get; set; }
        public global::UnityEngine.Texture2D debugFontTexture { get; set; }
        public int version { get => default; }
        public UniversalRenderPipelineRuntimeTextures() {  }
    }

}
