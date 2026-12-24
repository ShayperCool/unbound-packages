using System;
using UnityEngine.Scripting;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    [Preserve]
    public sealed class SubpixelMorphologicalAntialiasing
    {
        public enum Quality
        {
            Low = 0,
            Medium = 1,
            High = 2
        }

        [Tooltip("Lower quality is faster at the expense of visual quality (Low = ~60%, Medium = ~80%).")]
        public Quality quality = Quality.High;

        public bool IsSupported()
        {
            return !RuntimeUtilities.isSinglePassStereoEnabled;
        }

        internal void Render(PostProcessRenderContext context)
        {
            var sheet = context.propertySheets.Get(context.resources.shaders.subpixelMorphologicalAntialiasing);
            sheet.properties.Clear();
            if (context.resources.smaaLuts != null)
            {
                if (context.resources.smaaLuts.area != null)
                    sheet.properties.SetTexture(ShaderIDs.AreaTex, context.resources.smaaLuts.area);
                if (context.resources.smaaLuts.search != null)
                    sheet.properties.SetTexture(ShaderIDs.SearchTex, context.resources.smaaLuts.search);
            }

            var cmd = context.command;
            cmd.BeginSample("SubpixelMorphologicalAntialiasing");

            cmd.GetTemporaryRT(ShaderIDs.SMAA_Flip, context.width, context.height, 0, FilterMode.Bilinear, context.sourceFormat, RenderTextureReadWrite.Linear);
            cmd.GetTemporaryRT(ShaderIDs.SMAA_Flop, context.width, context.height, 0, FilterMode.Bilinear, context.sourceFormat, RenderTextureReadWrite.Linear);

            // Edge detection -> Blending weight -> Neighborhood blending
            cmd.BlitFullscreenTriangle(context.source, ShaderIDs.SMAA_Flip, sheet, (int)quality, true);
            cmd.BlitFullscreenTriangle(ShaderIDs.SMAA_Flip, ShaderIDs.SMAA_Flop, sheet, 3 + (int)quality, true);
            cmd.SetGlobalTexture(ShaderIDs.BlendTex, ShaderIDs.SMAA_Flop);
            cmd.BlitFullscreenTriangle(context.source, context.destination, sheet, 6);

            cmd.ReleaseTemporaryRT(ShaderIDs.SMAA_Flip);
            cmd.ReleaseTemporaryRT(ShaderIDs.SMAA_Flop);
            cmd.EndSample("SubpixelMorphologicalAntialiasing");
        }
    }
}
