using System;

namespace UnityEngine.Rendering.PostProcessing
{
    public enum KernelSize
    {
        Small = 0,
        Medium = 1,
        Large = 2,
        VeryLarge = 3
    }

    [Serializable]
    public sealed class KernelSizeParameter : ParameterOverride<KernelSize>
    {
    }

    [Serializable]
    [PostProcess(typeof(DepthOfFieldRenderer), "Unity/Depth of Field", false)]
    public sealed class DepthOfField : PostProcessEffectSettings
    {
        [Min(0.1f)]
        [Tooltip("Distance to the point of focus.")]
        public FloatParameter focusDistance = new FloatParameter { value = 10f };

        [Range(0.05f, 32f)]
        [Tooltip("Ratio of aperture (known as f-stop or f-number). The smaller the value is, the shallower the depth of field is.")]
        public FloatParameter aperture = new FloatParameter { value = 5.6f };

        [Range(1f, 300f)]
        [Tooltip("Distance between the lens and the film. The larger the value is, the shallower the depth of field is.")]
        public FloatParameter focalLength = new FloatParameter { value = 50f };

        [DisplayName("Max Blur Size")]
        [Tooltip("Convolution kernel size of the bokeh filter, which determines the maximum radius of bokeh. It also affects performances (the larger the kernel is, the longer the GPU time is required).")]
        public KernelSizeParameter kernelSize = new KernelSizeParameter { value = KernelSize.Medium };

        public override bool IsEnabledAndSupported(PostProcessRenderContext context)
        {
            return enabled.value && SystemInfo.graphicsShaderLevel >= 35;
        }
    }

    sealed class DepthOfFieldRenderer : PostProcessEffectRenderer<DepthOfField>
    {
        const float k_FilmHeight = 0.024f;

        public override DepthTextureMode GetCameraFlags()
        {
            return DepthTextureMode.Depth;
        }

        float CalculateMaxCoCRadius(int screenHeight)
        {
            float radiusInPixels = (float)settings.kernelSize.value * 4f + 6f;
            return Mathf.Min(0.05f, radiusInPixels / Mathf.Max(1, screenHeight));
        }

        public override void Render(PostProcessRenderContext context)
        {
            var cmd = context.command;
            cmd.BeginSample("DepthOfField");

            var sheet = context.propertySheets.Get(context.resources.shaders.depthOfField);
            sheet.properties.Clear();

            float scaledFilmHeight = (context.physicalCamera && context.camera != null) ? context.camera.sensorSize.y * 0.001f : k_FilmHeight;
            float f = settings.focalLength.value / 1000f;
            float s1 = Mathf.Max(settings.focusDistance.value, f);
            float aspect = (float)context.screenWidth / Mathf.Max(1f, (float)context.screenHeight);
            float coeff = f * f / (Mathf.Max(settings.aperture.value, 1e-4f) * Mathf.Max(s1 - f, 1e-4f) * scaledFilmHeight * 2f);
            float maxCoC = CalculateMaxCoCRadius(context.screenHeight);

            sheet.properties.SetFloat(ShaderIDs.Distance, s1);
            sheet.properties.SetFloat(ShaderIDs.LensCoeff, coeff);
            sheet.properties.SetFloat(ShaderIDs.MaxCoC, maxCoC);
            sheet.properties.SetFloat(ShaderIDs.RcpMaxCoC, 1f / maxCoC);
            sheet.properties.SetFloat(ShaderIDs.RcpAspect, 1f / aspect);

            var cocFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf)
                ? RenderTextureFormat.RHalf
                : RenderTextureFormat.ARGBHalf;

            context.GetScreenSpaceTemporaryRT(cmd, ShaderIDs.CoCTex, 0, cocFormat, RenderTextureReadWrite.Linear);
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, ShaderIDs.CoCTex, sheet, 0);

            int halfW = Mathf.Max(1, context.width / 2);
            int halfH = Mathf.Max(1, context.height / 2);
            var dofFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                ? RenderTextureFormat.ARGBHalf
                : context.sourceFormat;
            context.GetScreenSpaceTemporaryRT(cmd, ShaderIDs.DepthOfFieldTex, 0, dofFormat, RenderTextureReadWrite.Default, FilterMode.Bilinear, halfW, halfH);
            context.GetScreenSpaceTemporaryRT(cmd, ShaderIDs.DepthOfFieldTemp, 0, dofFormat, RenderTextureReadWrite.Default, FilterMode.Bilinear, halfW, halfH);

            cmd.SetGlobalTexture(ShaderIDs.CoCTex, ShaderIDs.CoCTex);
            cmd.BlitFullscreenTriangle(context.source, ShaderIDs.DepthOfFieldTex, sheet, 1);
            cmd.BlitFullscreenTriangle(ShaderIDs.DepthOfFieldTex, ShaderIDs.DepthOfFieldTemp, sheet, 2);
            cmd.BlitFullscreenTriangle(ShaderIDs.DepthOfFieldTemp, ShaderIDs.DepthOfFieldTex, sheet, 3);

            cmd.SetGlobalTexture(ShaderIDs.DepthOfFieldTex, ShaderIDs.DepthOfFieldTex);
            if (context.IsDebugOverlayEnabled(DebugOverlay.DepthOfField))
                context.PushDebugOverlay(cmd, context.source, sheet, 4);
            cmd.BlitFullscreenTriangle(context.source, context.destination, sheet, 4);

            cmd.ReleaseTemporaryRT(ShaderIDs.DepthOfFieldTemp);
            cmd.ReleaseTemporaryRT(ShaderIDs.DepthOfFieldTex);
            cmd.ReleaseTemporaryRT(ShaderIDs.CoCTex);
            cmd.EndSample("DepthOfField");
        }
    }
}
