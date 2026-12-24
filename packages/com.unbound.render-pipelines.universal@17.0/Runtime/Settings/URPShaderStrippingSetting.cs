// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class URPShaderStrippingSetting : global::UnityEngine.Rendering.IRenderPipelineGraphicsSettings
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.URPShaderStrippingSetting.Version m_Version;
        [global::UnityEngine.SerializeField]
        private bool m_StripUnusedPostProcessingVariants;
        [global::UnityEngine.SerializeField]
        private bool m_StripUnusedVariants;
        [global::UnityEngine.SerializeField]
        private bool m_StripScreenCoordOverrideVariants;
        public bool stripScreenCoordOverrideVariants { get => m_StripScreenCoordOverrideVariants; set => m_StripScreenCoordOverrideVariants = value; }
        public bool stripUnusedPostProcessingVariants { get => m_StripUnusedPostProcessingVariants; set => m_StripUnusedPostProcessingVariants = value; }
        public bool stripUnusedVariants { get => m_StripUnusedVariants; set => m_StripUnusedVariants = value; }
        public int version { get => (int)m_Version; }
        public URPShaderStrippingSetting() {  }

        internal enum Version
        {
            Initial = 0,
        }
    }

}
