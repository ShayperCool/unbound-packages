using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    [PostProcess(typeof(MotionBlurRenderer), "Unity/Motion Blur", false)]
    public sealed class MotionBlur : PostProcessEffectSettings
    {
        [Range(0f, 360f)]
        [Tooltip("The angle of rotary shutter. Larger values give longer exposure.")]
        public FloatParameter shutterAngle = new FloatParameter { value = 270f };

        [Range(4, 32)]
        [Tooltip("The amount of sample points. This affects quality and performance.")]
        public IntParameter sampleCount = new IntParameter { value = 10 };

        public override bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            return enabled.value
                && shutterAngle.value > 0f
                && SystemInfo.supportsMotionVectors
                && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf)
                && (context == null || !context.stereoActive);
        }
    }

    sealed class MotionBlurRenderer : PostProcessEffectRenderer<MotionBlur>
    {
        public override DepthTextureMode GetCameraFlags()
        {
            return DepthTextureMode.Depth | DepthTextureMode.MotionVectors;
        }

        public override void Render(PostProcessRenderContext context)
        {
            var cmd = context.command;
            cmd.BeginSample("MotionBlur");

            var sheet = context.propertySheets.Get(context.resources.shaders.motionBlur);
            sheet.properties.SetFloat(ShaderIDs.VelocityScale, settings.shutterAngle.value / 360f);
            sheet.properties.SetFloat(ShaderIDs.LoopCount, Mathf.Clamp(settings.sampleCount.value / 2, 2, 16));
            cmd.BlitFullscreenTriangle(context.source, context.destination, sheet, 0);

            cmd.EndSample("MotionBlur");
        }
    }
}
