// Clean-room RenderGraphGlobalSettings implementation.
namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline]
    public partial class RenderGraphGlobalSettings : global::UnityEngine.Rendering.IRenderPipelineGraphicsSettings
    {
        internal enum Version { Initial = 0, Latest = 1 }

        [global::UnityEngine.SerializeField]
        private Version m_version = Version.Latest;
        [global::UnityEngine.SerializeField]
        private bool m_EnableCompilationCaching = true;
        [global::UnityEngine.SerializeField]
        private bool m_EnableValidityChecks = true;

        public RenderGraphGlobalSettings() { }

        bool IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild => true;
        int IRenderPipelineGraphicsSettings.version => (int)m_version;

        public bool enableCompilationCaching
        {
            get => m_EnableCompilationCaching;
            set => m_EnableCompilationCaching = value;
        }

        public bool enableValidityChecks
        {
            get => m_EnableValidityChecks;
            set => m_EnableValidityChecks = value;
        }
    }
}
