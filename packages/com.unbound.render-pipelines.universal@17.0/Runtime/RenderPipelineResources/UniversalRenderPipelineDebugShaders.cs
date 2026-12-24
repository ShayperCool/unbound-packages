// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class UniversalRenderPipelineDebugShaders : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_DebugReplacementPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_HdrDebugViewPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.ComputeShader m_ProbeVolumeSamplingDebugComputeShader;
        bool UnityEngine.Rendering.IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild { get => default; }
        public global::UnityEngine.Shader debugReplacementPS { get; set; }
        public global::UnityEngine.Shader hdrDebugViewPS { get; set; }
        public global::UnityEngine.ComputeShader probeVolumeSamplingDebugComputeShader { get; set; }
        public int version { get => default; }
        public UniversalRenderPipelineDebugShaders() {  }
    }

}
