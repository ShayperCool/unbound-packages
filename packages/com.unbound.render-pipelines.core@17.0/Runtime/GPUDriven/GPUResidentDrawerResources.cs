// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline]
    internal partial class GPUResidentDrawerResources : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        internal enum Version { Initial = 0, Latest = 1 }
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.GPUResidentDrawerResources.Version m_Version;
        public int version => (int)m_Version;
        public bool isAvailableInPlayerBuild => true;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.ComputeShader m_InstanceDataBufferCopyKernels;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.ComputeShader m_InstanceDataBufferUploadKernels;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.ComputeShader m_TransformUpdaterKernels;
        public global::UnityEngine.ComputeShader m_WindDataUpdaterKernels;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.ComputeShader m_OccluderDepthPyramidKernels;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.ComputeShader m_InstanceOcclusionCullingKernels;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.ComputeShader m_OcclusionCullingDebugKernels;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_DebugOcclusionTestPS;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_DebugOccluderPS;
    }
}
