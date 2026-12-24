// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class UniversalRenderPipelineRuntimeXRResources : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_xrOcclusionMeshPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_xrMirrorViewPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_xrMotionVector;
        bool UnityEngine.Rendering.IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild { get => default; }
        public int version { get => default; }
        public global::UnityEngine.Shader xrMirrorViewPS { get; set; }
        public global::UnityEngine.Shader xrMotionVector { get; set; }
        public global::UnityEngine.Shader xrOcclusionMeshPS { get; set; }
        public UniversalRenderPipelineRuntimeXRResources() {  }
    }

}
