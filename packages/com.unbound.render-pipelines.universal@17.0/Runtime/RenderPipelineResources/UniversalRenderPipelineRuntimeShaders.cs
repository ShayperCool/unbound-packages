// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class UniversalRenderPipelineRuntimeShaders : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private int m_Version;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_FallbackErrorShader;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Shader m_BlitHDROverlay;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Shader m_CoreBlitPS;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Shader m_CoreBlitColorAndDepthPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_SamplingPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_TerrainDetailLit;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_TerrainDetailGrassBillboard;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_TerrainDetailGrass;
        bool UnityEngine.Rendering.IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild { get => default; }
        public global::UnityEngine.Shader blitHDROverlay { get; set; }
        public global::UnityEngine.Shader coreBlitColorAndDepthPS { get; set; }
        public global::UnityEngine.Shader coreBlitPS { get; set; }
        public global::UnityEngine.Shader fallbackErrorShader { get; set; }
        public global::UnityEngine.Shader samplingPS { get; set; }
        public global::UnityEngine.Shader terrainDetailGrassBillboardShader { get; set; }
        public global::UnityEngine.Shader terrainDetailGrassShader { get; set; }
        public global::UnityEngine.Shader terrainDetailLitShader { get; set; }
        public int version { get => default; }
        public UniversalRenderPipelineRuntimeShaders() {  }
    }

}
