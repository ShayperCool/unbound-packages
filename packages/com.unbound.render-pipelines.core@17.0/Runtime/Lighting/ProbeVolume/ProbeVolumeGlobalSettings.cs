// Clean-room ProbeVolumeGlobalSettings implementation.
namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline]
    internal partial class ProbeVolumeGlobalSettings : global::UnityEngine.Rendering.IRenderPipelineGraphicsSettings
    {
        [global::UnityEngine.SerializeField]
        private int m_Version = 1;
        [global::UnityEngine.SerializeField]
        private bool m_ProbeVolumeDisableStreamingAssets;

        public int version => m_Version;
        public bool isAvailableInPlayerBuild => true;

        internal bool probeVolumeDisableStreamingAssets
        {
            get => m_ProbeVolumeDisableStreamingAssets;
            set => m_ProbeVolumeDisableStreamingAssets = value;
        }
    }
}
