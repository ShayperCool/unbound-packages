using UnityEngine;

namespace UnityEngine.Rendering.Universal
{
    internal partial class ScreenSpaceAmbientOcclusionSettings
    {
        internal ScreenSpaceAmbientOcclusionSettings()
        {
            AOMethod = AOMethodOptions.BlueNoise;
            Downsample = false;
            AfterOpaque = false;
            Source = DepthSource.DepthNormals;
            NormalSamples = NormalQuality.Medium;
            Intensity = 3.0f;
            DirectLightingStrength = 0.25f;
            Radius = 0.035f;
            Samples = AOSampleOption.Medium;
            BlurQuality = BlurQualityOptions.High;
            Falloff = 100.0f;
            SampleCount = -1;
        }
    }

    public partial class ScreenSpaceAmbientOcclusion : ScriptableRendererFeature
    {
        [SerializeField]
        private ScreenSpaceAmbientOcclusionSettings m_Settings = new ScreenSpaceAmbientOcclusionSettings();

        private ScreenSpaceAmbientOcclusionPass m_SSAOPass;

        internal ref ScreenSpaceAmbientOcclusionSettings settings => ref m_Settings;
        internal ScreenSpaceAmbientOcclusionPass ssaoPass => m_SSAOPass;

        public ScreenSpaceAmbientOcclusion() { }

        public override void Create()
        {
            if (m_Settings == null)
                m_Settings = new ScreenSpaceAmbientOcclusionSettings();
            if (m_SSAOPass == null)
                m_SSAOPass = new ScreenSpaceAmbientOcclusionPass();
            m_SSAOPass.Setup(m_Settings);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (m_Settings == null || m_Settings.Intensity <= 0.001f)
                return;
            if (m_SSAOPass == null)
                Create();
            m_SSAOPass.Setup(m_Settings);
            if (renderer is UniversalRenderer ur)
                ur.RegisterActiveSSAO(m_SSAOPass);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && m_SSAOPass != null)
            {
                m_SSAOPass.Dispose();
                m_SSAOPass = null;
            }
        }
    }
}
