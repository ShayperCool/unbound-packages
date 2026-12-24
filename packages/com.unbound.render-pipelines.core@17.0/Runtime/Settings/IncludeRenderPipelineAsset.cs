// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline]
    public partial class IncludeAdditionalRPAssets : global::UnityEngine.Rendering.IRenderPipelineGraphicsSettings
    {
        internal enum Version { Initial = 0, Latest = 1 }
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.IncludeAdditionalRPAssets.Version m_version = Version.Latest;
        [global::UnityEngine.SerializeField]
        private bool m_IncludeReferencedInScenes;
        [global::UnityEngine.SerializeField]
        private bool m_IncludeAssetsByLabel;
        [global::UnityEngine.SerializeField]
        private string m_LabelToInclude;
        public IncludeAdditionalRPAssets() { }
        int UnityEngine.Rendering.IRenderPipelineGraphicsSettings.version => (int)m_version;
        public bool includeAssetsByLabel { get => m_IncludeAssetsByLabel; set => m_IncludeAssetsByLabel = value; }
        public bool includeReferencedInScenes { get => m_IncludeReferencedInScenes; set => m_IncludeReferencedInScenes = value; }
        public string labelToInclude { get => m_LabelToInclude; set => m_LabelToInclude = value; }
    }
}
