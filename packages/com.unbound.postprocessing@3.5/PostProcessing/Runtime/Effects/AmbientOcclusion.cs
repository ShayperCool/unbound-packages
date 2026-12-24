using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public enum AmbientOcclusionMode
    {
        ScalableAmbientObscurance = 0,
        MultiScaleVolumetricObscurance = 1
    }

    public enum AmbientOcclusionQuality
    {
        Lowest = 0,
        Low = 1,
        Medium = 2,
        High = 3,
        Ultra = 4
    }

    [Serializable]
    public sealed class AmbientOcclusionModeParameter : ParameterOverride<AmbientOcclusionMode>
    {
    }

    [Serializable]
    public sealed class AmbientOcclusionQualityParameter : ParameterOverride<AmbientOcclusionQuality>
    {
    }

    [Serializable]
    [PostProcess(typeof(AmbientOcclusionRenderer), "Unity/Ambient Occlusion", true)]
    public sealed class AmbientOcclusion : PostProcessEffectSettings
    {
        [Tooltip("The ambient occlusion method to use. \"Multi Scale Volumetric Obscurance\" is higher quality and faster on desktop & console platforms but requires compute shader support.")]
        public AmbientOcclusionModeParameter mode = new AmbientOcclusionModeParameter { value = AmbientOcclusionMode.MultiScaleVolumetricObscurance };

        [Range(0f, 4f)]
        [Tooltip("The degree of darkness added by ambient occlusion. Higher values produce darker areas.")]
        public FloatParameter intensity = new FloatParameter { value = 0f };

        [ColorUsage(false)]
        [Tooltip("The custom color to use for the ambient occlusion. The default is black.")]
        public ColorParameter color = new ColorParameter { value = Color.black };

        [Tooltip("Check this box to mark this Volume as to only affect ambient lighting. This mode is only available with the Deferred rendering path and HDR rendering. Objects rendered with the Forward rendering path won't get any ambient occlusion.")]
        public BoolParameter ambientOnly = new BoolParameter { value = true };

        [Range(-8f, 0f)]
        public FloatParameter noiseFilterTolerance = new FloatParameter { value = 0f };

        [Range(-8f, -1f)]
        public FloatParameter blurTolerance = new FloatParameter { value = -4.6f };

        [Range(-12f, -1f)]
        public FloatParameter upsampleTolerance = new FloatParameter { value = -12f };

        [Range(1f, 10f)]
        [Tooltip("This modifies the thickness of occluders. It increases the size of dark areas and also introduces a dark halo around objects.")]
        public FloatParameter thicknessModifier = new FloatParameter { value = 1f };

        [Range(0f, 0.001f)]
        [Tooltip("Add a bias distance to sampled depth in AO to reduce self-shadowing aliasing artifacts. ")]
        public FloatParameter zBias = new FloatParameter { value = 0.0001f };

        [Range(0f, 1f)]
        [Tooltip("Modifies the influence of direct lighting on ambient occlusion.")]
        public FloatParameter directLightingStrength = new FloatParameter { value = 0f };

        [Tooltip("The radius of sample points. This affects the size of darkened areas.")]
        public FloatParameter radius = new FloatParameter { value = 0.25f };

        [Tooltip("The number of sample points. This affects both quality and performance. For \"Lowest\", \"Low\", and \"Medium\", passes are downsampled. For \"High\" and \"Ultra\", they are not and therefore you should only \"High\" and \"Ultra\" on high-end hardware.")]
        public AmbientOcclusionQualityParameter quality = new AmbientOcclusionQualityParameter { value = AmbientOcclusionQuality.Medium };

        public override bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            bool state = enabled.value && intensity.value > 0f;
            if (!state)
                return false;

            if (mode.value == AmbientOcclusionMode.ScalableAmbientObscurance)
            {
                return !RuntimeUtilities.scriptableRenderPipelineActive
                    && context != null && context.resources != null && context.resources.shaders != null
                    && context.resources.shaders.scalableAO != null;
            }

            if (mode.value == AmbientOcclusionMode.MultiScaleVolumetricObscurance)
            {
                return SystemInfo.supportsComputeShaders
                    && context != null && context.resources != null
                    && context.resources.shaders != null && context.resources.shaders.multiScaleAO != null
                    && context.resources.computeShaders != null && context.resources.computeShaders.multiScaleAORender != null;
            }

            return false;
        }
    }

    interface IAmbientOcclusionMethod
    {
        DepthTextureMode GetCameraFlags();
        void RenderAfterOpaque(PostProcessRenderContext context);
        void RenderAmbientOnly(PostProcessRenderContext context);
        void CompositeAmbientOnly(PostProcessRenderContext context);
        void Release();
    }

    sealed class AmbientOcclusionRenderer : PostProcessEffectRenderer<AmbientOcclusion>
    {
        IAmbientOcclusionMethod[] m_Methods;

        public override void Init()
        {
            if (m_Methods == null)
            {
                m_Methods = new IAmbientOcclusionMethod[]
                {
                    new ScalableAO(settings),
                    new MultiScaleVO(settings)
                };
            }
        }

        public bool IsAmbientOnly(PostProcessRenderContext context)
        {
            var camera = context.camera;
            return settings.ambientOnly.value
                && camera != null
                && camera.actualRenderingPath == RenderingPath.DeferredShading
                && camera.allowHDR;
        }

        public IAmbientOcclusionMethod Get()
        {
            if (m_Methods == null)
                Init();
            return m_Methods[(int)settings.mode.value];
        }

        public MultiScaleVO GetMultiScaleVO()
        {
            if (m_Methods == null)
                Init();
            return (MultiScaleVO)m_Methods[(int)AmbientOcclusionMode.MultiScaleVolumetricObscurance];
        }

        public override DepthTextureMode GetCameraFlags()
        {
            return Get().GetCameraFlags();
        }

        public override void Release()
        {
            if (m_Methods != null)
            {
                for (int i = 0; i < m_Methods.Length; i++)
                    m_Methods[i]?.Release();
            }
        }

        public override void Render(PostProcessRenderContext context)
        {
            var method = Get();
            if (IsAmbientOnly(context))
            {
                method.RenderAmbientOnly(context);
                method.CompositeAmbientOnly(context);
            }
            else
            {
                method.RenderAfterOpaque(context);
            }
        }
    }
}
