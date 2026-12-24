// Clean-room RenderGraphUtilsResources implementation.
namespace UnityEngine.Rendering.RenderGraphModule.Util
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline]
    internal partial class RenderGraphUtilsResources : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        internal enum Version { Initial = 0, Latest = 1 }

        [global::UnityEngine.SerializeField]
        private Version m_Version = Version.Latest;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Shader m_CoreCopyPS;

        public int version => (int)m_Version;
        public bool isAvailableInPlayerBuild => true;

        public global::UnityEngine.Shader coreCopyPS
        {
            get => m_CoreCopyPS;
            set => m_CoreCopyPS = value;
        }
    }
}
