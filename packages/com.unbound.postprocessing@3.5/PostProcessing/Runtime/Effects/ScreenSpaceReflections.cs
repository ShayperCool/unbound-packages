using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public enum ScreenSpaceReflectionPreset
    {
        Lower = 0,
        Low = 1,
        Medium = 2,
        High = 3,
        Higher = 4,
        Ultra = 5,
        Overkill = 6,
        Custom = 7
    }

    public enum ScreenSpaceReflectionResolution
    {
        Downsampled = 0,
        FullSize = 1,
        Supersampled = 2
    }

    [Serializable]
    public sealed class ScreenSpaceReflectionPresetParameter : ParameterOverride<ScreenSpaceReflectionPreset>
    {
    }

    [Serializable]
    public sealed class ScreenSpaceReflectionResolutionParameter : ParameterOverride<ScreenSpaceReflectionResolution>
    {
    }

    [Serializable]
    [PostProcess(typeof(ScreenSpaceReflectionsRenderer), "Unity/Screen-space reflections", true)]
    public sealed class ScreenSpaceReflections : PostProcessEffectSettings
    {
        [Tooltip("Choose a quality preset, or use \"Custom\" to create your own custom preset. Don't use a preset higher than \"Medium\" if you desire good performance on consoles.")]
        public ScreenSpaceReflectionPresetParameter preset = new ScreenSpaceReflectionPresetParameter { value = ScreenSpaceReflectionPreset.Medium };

        [Range(0, 256)]
        [Tooltip("Maximum number of steps in the raymarching pass. Higher values mean more reflections.")]
        public IntParameter maximumIterationCount = new IntParameter { value = 16 };

        [Tooltip("Changes the size of the SSR buffer. Downsample it to maximize performances or supersample it for higher quality results with reduced performance.")]
        public ScreenSpaceReflectionResolutionParameter resolution = new ScreenSpaceReflectionResolutionParameter { value = ScreenSpaceReflectionResolution.Downsampled };

        [Range(1f, 64f)]
        [Tooltip("Ray thickness. Lower values are more expensive but allow the effect to detect smaller details.")]
        public FloatParameter thickness = new FloatParameter { value = 8f };

        [Tooltip("Maximum distance to traverse after which it will stop drawing reflections.")]
        public FloatParameter maximumMarchDistance = new FloatParameter { value = 100f };

        [Range(0f, 1f)]
        [Tooltip("Fades reflections close to the near planes.")]
        public FloatParameter distanceFade = new FloatParameter { value = 0.5f };

        [Range(0f, 1f)]
        [Tooltip("Fades reflections close to the screen edges.")]
        public FloatParameter vignette = new FloatParameter { value = 0.5f };

        public override bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            return enabled.value
                && context != null
                && context.camera != null
                && context.camera.actualRenderingPath == RenderingPath.DeferredShading
                && SystemInfo.supportsMotionVectors
                && SystemInfo.supportsComputeShaders
                && SystemInfo.copyTextureSupport > CopyTextureSupport.None
                && context.resources != null
                && context.resources.shaders != null
                && context.resources.shaders.screenSpaceReflections != null;
        }
    }

    sealed class ScreenSpaceReflectionsRenderer : PostProcessEffectRenderer<ScreenSpaceReflections>
    {
        public override DepthTextureMode GetCameraFlags()
        {
            return DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
        }

        public override void Render(PostProcessRenderContext context)
        {
            var cmd = context.command;
            cmd.BeginSample("Screen-space Reflections");
            var sheet = context.propertySheets.Get(context.resources.shaders.screenSpaceReflections);
            sheet.properties.SetVector(ShaderIDs.Params, new Vector4(
                settings.vignette.value,
                settings.distanceFade.value,
                settings.maximumMarchDistance.value,
                settings.maximumIterationCount.value
            ));
            sheet.properties.SetVector(ShaderIDs.Params2, new Vector4(
                (float)context.width / Mathf.Max(1f, (float)context.height),
                1f,
                settings.thickness.value,
                0f
            ));
            cmd.BlitFullscreenTriangle(context.source, context.destination, sheet, 0);
            cmd.EndSample("Screen-space Reflections");
        }
    }
}
