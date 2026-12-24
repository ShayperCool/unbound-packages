using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public enum EyeAdaptation
    {
        Progressive = 0,
        Fixed = 1
    }

    [Serializable]
    public sealed class EyeAdaptationParameter : ParameterOverride<EyeAdaptation>
    {
    }

    [Serializable]
    [PostProcess(typeof(AutoExposureRenderer), "Unity/Auto Exposure", true)]
    public sealed class AutoExposure : PostProcessEffectSettings
    {
        [MinMax(1f, 99f)]
        [DisplayName("Filtering (%)")]
        [Tooltip("Filters the bright and dark parts of the histogram when computing the average luminance. This is to avoid very dark pixels and very bright pixels from contributing to the auto exposure. Unit is in percent.")]
        public Vector2Parameter filtering = new Vector2Parameter { value = new Vector2(50f, 95f) };

        [Range(-9f, 9f)]
        [DisplayName("Minimum (EV)")]
        [Tooltip("Minimum average luminance to consider for auto exposure. Unit is EV.")]
        public FloatParameter minLuminance = new FloatParameter { value = 0f };

        [Range(-9f, 9f)]
        [DisplayName("Maximum (EV)")]
        [Tooltip("Maximum average luminance to consider for auto exposure. Unit is EV.")]
        public FloatParameter maxLuminance = new FloatParameter { value = 0f };

        [Min(0f)]
        [DisplayName("Exposure Compensation")]
        [Tooltip("Use this to scale the global exposure of the scene.")]
        public FloatParameter keyValue = new FloatParameter { value = 1f };

        [DisplayName("Type")]
        [Tooltip("Use \"Progressive\" if you want auto exposure to be animated. Use \"Fixed\" otherwise.")]
        public EyeAdaptationParameter eyeAdaptation = new EyeAdaptationParameter { value = EyeAdaptation.Progressive };

        [Min(0f)]
        [Tooltip("Adaptation speed from a dark to a light environment.")]
        public FloatParameter speedUp = new FloatParameter { value = 2f };

        [Min(0f)]
        [Tooltip("Adaptation speed from a light to a dark environment.")]
        public FloatParameter speedDown = new FloatParameter { value = 1f };

        public override bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            return enabled.value
                && SystemInfo.supportsComputeShaders
                && !RuntimeUtilities.isAndroidOpenGL
                && !RuntimeUtilities.isWebNonWebGPU
                && context != null
                && context.resources != null
                && context.resources.computeShaders != null
                && context.resources.computeShaders.autoExposure != null
                && context.resources.computeShaders.exposureHistogram != null;
        }
    }

    sealed class AutoExposureRenderer : PostProcessEffectRenderer<AutoExposure>
    {
        const int k_NumEyes = 2;
        const int k_NumAutoExposureTextures = 2;

        readonly RenderTexture[][] m_AutoExposurePool = new RenderTexture[k_NumEyes][];
        int[] m_AutoExposurePingPong = new int[k_NumEyes];
        RenderTexture m_CurrentAutoExposure;

        public AutoExposureRenderer()
        {
            for (int eye = 0; eye < k_NumEyes; eye++)
            {
                m_AutoExposurePool[eye] = new RenderTexture[k_NumAutoExposureTextures];
                m_AutoExposurePingPong[eye] = 0;
            }
        }

        void CheckTexture(int eye, int id)
        {
            if (m_AutoExposurePool[eye][id] == null || !m_AutoExposurePool[eye][id].IsCreated())
            {
                var fmt = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf)
                    ? RenderTextureFormat.RHalf
                    : RenderTextureFormat.RFloat;
                m_AutoExposurePool[eye][id] = new RenderTexture(1, 1, 0, fmt, RenderTextureReadWrite.Linear)
                {
                    enableRandomWrite = true,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                m_AutoExposurePool[eye][id].Create();
            }
        }

        public override void Render(PostProcessRenderContext context)
        {
            var cmd = context.command;
            cmd.BeginSample("AutoExposureLookup");

            if (context.logHistogram != null)
                context.logHistogram.Generate(context);

            CheckTexture(context.xrActiveEye, 0);
            CheckTexture(context.xrActiveEye, 1);

            float lowPercent = Mathf.Clamp(settings.filtering.value.x, 1f, 99f);
            float highPercent = Mathf.Clamp(settings.filtering.value.y, lowPercent + 0.01f, 99f);
            float minLum = Mathf.Clamp(settings.minLuminance.value, LogHistogram.rangeMin, LogHistogram.rangeMax);
            float maxLum = Mathf.Clamp(settings.maxLuminance.value, minLum, LogHistogram.rangeMax);

            var compute = context.resources.computeShaders.autoExposure;
            int pp = m_AutoExposurePingPong[context.xrActiveEye];
            var src = m_AutoExposurePool[context.xrActiveEye][pp % 2];
            var dst = m_AutoExposurePool[context.xrActiveEye][(pp + 1) % 2];

            bool firstFrame = m_ResetHistory || !Application.isPlaying;
            string kernelName = (firstFrame || settings.eyeAdaptation.value == EyeAdaptation.Fixed)
                ? "KAutoExposureAvgLuminance_fixed"
                : "KAutoExposureAvgLuminance_progressive";

            int kernel = compute.FindKernel(kernelName);
            if (context.logHistogram != null && context.logHistogram.data != null)
                cmd.SetComputeBufferParam(compute, kernel, "_HistogramBuffer", context.logHistogram.data);
            cmd.SetComputeVectorParam(compute, "_Params1", new Vector4(lowPercent * 0.01f, highPercent * 0.01f, RuntimeUtilities.Exp2(minLum), RuntimeUtilities.Exp2(maxLum)));
            cmd.SetComputeVectorParam(compute, "_Params2", new Vector4(settings.speedDown.value, settings.speedUp.value, settings.keyValue.value, Time.deltaTime));
            cmd.SetComputeVectorParam(compute, "_ScaleOffsetRes", context.logHistogram != null ? context.logHistogram.GetHistogramScaleOffsetRes(context) : Vector4.one);
            cmd.SetComputeTextureParam(compute, kernel, "_Source", src);
            cmd.SetComputeTextureParam(compute, kernel, "_Destination", dst);
            cmd.DispatchCompute(compute, kernel, 1, 1, 1);

            m_AutoExposurePingPong[context.xrActiveEye] = (pp + 1) % 2;
            m_CurrentAutoExposure = dst;
            context.autoExposureTexture = m_CurrentAutoExposure;
            m_ResetHistory = false;

            cmd.EndSample("AutoExposureLookup");
        }

        public override void Release()
        {
            for (int eye = 0; eye < k_NumEyes; eye++)
            {
                for (int i = 0; i < k_NumAutoExposureTextures; i++)
                {
                    RuntimeUtilities.Destroy(m_AutoExposurePool[eye][i]);
                    m_AutoExposurePool[eye][i] = null;
                }
            }
            m_CurrentAutoExposure = null;
        }
    }
}
