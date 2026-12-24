using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    [PostProcess(typeof(GrainRenderer), "Unity/Grain", true)]
    public sealed class Grain : PostProcessEffectSettings
    {
        [Tooltip("Enable the use of colored grain.")]
        public BoolParameter colored = new BoolParameter { value = true };

        [Range(0f, 1f)]
        [Tooltip("Grain strength. Higher values mean more visible grain.")]
        public FloatParameter intensity = new FloatParameter { value = 0f };

        [Range(0.3f, 3f)]
        [Tooltip("Grain particle size.")]
        public FloatParameter size = new FloatParameter { value = 1f };

        [Range(0f, 1f)]
        [DisplayName("Luminance Contribution")]
        [Tooltip("Controls the noise response curve based on scene luminance. Lower values mean less noise in dark areas.")]
        public FloatParameter lumContrib = new FloatParameter { value = 0.8f };

        public override bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            return enabled.value && intensity.value > 0f;
        }
    }

    sealed class GrainRenderer : PostProcessEffectRenderer<Grain>
    {
        RenderTexture m_GrainLookupRT;
        const int k_SampleXY = 128;
        int m_SampleIndex = 0;

        public override void Render(PostProcessRenderContext context)
        {
            float time = Time.realtimeSinceStartup;
            float rndOffsetX = HaltonSeq.Get(m_SampleIndex & 1023, 2);
            float rndOffsetY = HaltonSeq.Get(m_SampleIndex & 1023, 3);
            if (++m_SampleIndex >= 1024)
                m_SampleIndex = 0;

            if (m_GrainLookupRT == null || !m_GrainLookupRT.IsCreated())
            {
                RuntimeUtilities.Destroy(m_GrainLookupRT);
                m_GrainLookupRT = new RenderTexture(k_SampleXY, k_SampleXY, 0, RenderTextureFormat.ARGB32)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Repeat,
                    anisoLevel = 0,
                    name = "Grain Lookup Texture",
                    hideFlags = HideFlags.DontSave
                };
                m_GrainLookupRT.Create();
            }

            var sheet = context.propertySheets.Get(context.resources.shaders.grainBaker);
            sheet.properties.Clear();
            sheet.properties.SetFloat(ShaderIDs.Phase, time % 10f);
            sheet.properties.SetVector(ShaderIDs.GrainNoiseParameters, new Vector3(12.9898f, 78.233f, 43758.5453f));

            var cmd = context.command;
            cmd.BeginSample("GrainLookup");
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, m_GrainLookupRT, sheet, settings.colored.value ? 1 : 0);
            cmd.EndSample("GrainLookup");

            var uberSheet = context.uberSheet;
            uberSheet.EnableKeyword("GRAIN");
            uberSheet.properties.SetTexture(ShaderIDs.GrainTex, m_GrainLookupRT);
            uberSheet.properties.SetVector(ShaderIDs.Grain_Params1, new Vector2(settings.lumContrib.value, settings.intensity.value * 20f));
            uberSheet.properties.SetVector(ShaderIDs.Grain_Params2, new Vector4(
                (float)context.width / (float)m_GrainLookupRT.width / Mathf.Max(0.1f, settings.size.value),
                (float)context.height / (float)m_GrainLookupRT.height / Mathf.Max(0.1f, settings.size.value),
                rndOffsetX,
                rndOffsetY
            ));
        }

        public override void Release()
        {
            RuntimeUtilities.Destroy(m_GrainLookupRT);
            m_GrainLookupRT = null;
            m_SampleIndex = 0;
        }
    }
}
