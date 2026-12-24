// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline]
    internal partial class ProbeVolumeBakingResources : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private int m_Version;
        public int version => m_Version;
        public bool isAvailableInPlayerBuild => false;
        public global::UnityEngine.ComputeShader dilationShader;
        public global::UnityEngine.ComputeShader subdivideSceneCS;
        public global::UnityEngine.Shader voxelizeSceneShader;
        public global::UnityEngine.ComputeShader traceVirtualOffsetCS;
        public global::UnityEngine.Rendering.RayTracingShader traceVirtualOffsetRT;
        public global::UnityEngine.ComputeShader skyOcclusionCS;
        public global::UnityEngine.Rendering.RayTracingShader skyOcclusionRT;
        public global::UnityEngine.ComputeShader renderingLayerCS;
        public global::UnityEngine.Rendering.RayTracingShader renderingLayerRT;
    }
}
