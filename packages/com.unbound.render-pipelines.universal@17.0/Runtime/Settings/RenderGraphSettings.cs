// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class RenderGraphSettings : global::UnityEngine.Rendering.IRenderPipelineGraphicsSettings
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.RenderGraphSettings.Version m_Version;
        [global::UnityEngine.SerializeField]
        private bool m_EnableRenderCompatibilityMode;
        bool UnityEngine.Rendering.IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild { get => true; }
        public bool enableRenderCompatibilityMode { get => m_EnableRenderCompatibilityMode; set => m_EnableRenderCompatibilityMode = value; }
        public int version { get => (int)m_Version; }
        public RenderGraphSettings() {  }

        internal enum Version
        {
            Initial = 0,
        }
    }

}
