using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    public sealed class LightMeterMonitor : Monitor
    {
        public int width = 512;
        public int height = 256;
        public bool showCurves = true;

        internal override bool ShaderResourcesAvailable(PostProcessRenderContext context)
        {
            return context.resources != null && context.resources.shaders != null && context.resources.shaders.lightMeter != null;
        }

        internal override void Render(PostProcessRenderContext context)
        {
            CheckOutput(width, height);

            var logHistogram = context.logHistogram;
            if (logHistogram == null || logHistogram.data == null)
                return;

            var sheet = context.propertySheets.Get(context.resources.shaders.lightMeter);
            sheet.ClearKeywords();
            sheet.properties.SetBuffer(ShaderIDs.HistogramBuffer, logHistogram.data);
            var scaleOffsetRes = logHistogram.GetHistogramScaleOffsetRes(context);
            scaleOffsetRes.z = 1f / width;
            scaleOffsetRes.w = 1f / height;
            sheet.properties.SetVector(ShaderIDs.ScaleOffsetRes, scaleOffsetRes);

            if (context.logLut != null && showCurves)
            {
                sheet.EnableKeyword("COLOR_GRADING_HDR");
                sheet.properties.SetTexture(ShaderIDs.Lut3D, context.logLut);
            }

            var autoExposure = context.autoExposure;
            if (autoExposure != null)
            {
                float minLum = autoExposure.minLuminance.value;
                float maxLum = autoExposure.maxLuminance.value;
                sheet.EnableKeyword("AUTO_EXPOSURE");
                sheet.properties.SetVector(ShaderIDs.Params, new Vector4(minLum, maxLum, autoExposure.keyValue.value, 0f));
            }

            var cmd = context.command;
            cmd.BeginSample("LightMeter");
            cmd.BlitFullscreenTriangle(BuiltinRenderTextureType.None, output, sheet, 0);
            cmd.EndSample("LightMeter");
        }
    }
}
