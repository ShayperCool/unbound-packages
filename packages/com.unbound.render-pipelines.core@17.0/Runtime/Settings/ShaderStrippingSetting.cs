// Clean-room ShaderStrippingSetting implementation.
namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline]
    public partial class ShaderStrippingSetting : global::UnityEngine.Rendering.IRenderPipelineGraphicsSettings
    {
        internal enum Version { Initial = 0, Latest = 1 }

        [global::UnityEngine.SerializeField]
        private Version m_Version = Version.Latest;
        [global::UnityEngine.SerializeField]
        private bool m_ExportShaderVariants = true;
        [global::UnityEngine.SerializeField]
        private ShaderVariantLogLevel m_ShaderVariantLogLevel = ShaderVariantLogLevel.Disabled;
        [global::UnityEngine.SerializeField]
        private bool m_StripRuntimeDebugShaders = true;

        public ShaderStrippingSetting() { }

        bool IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild => true;
        public int version => (int)m_Version;

        public bool exportShaderVariants
        {
            get => m_ExportShaderVariants;
            set => m_ExportShaderVariants = value;
        }

        public ShaderVariantLogLevel shaderVariantLogLevel
        {
            get => m_ShaderVariantLogLevel;
            set => m_ShaderVariantLogLevel = value;
        }

        public bool stripRuntimeDebugShaders
        {
            get => m_StripRuntimeDebugShaders;
            set => m_StripRuntimeDebugShaders = value;
        }
    }
}
