using System;

namespace UnityEngine.Rendering.PostProcessing
{
    [Serializable]
    sealed class Dithering
    {
        int m_NoiseTextureIndex = 0;

        internal void Render(PostProcessRenderContext context)
        {
            Render(context, context.uberSheet);
        }

        internal void Render(PostProcessRenderContext context, PropertySheet sheet)
        {
            if (sheet == null || context.resources == null || context.resources.blueNoise64 == null || context.resources.blueNoise64.Length == 0)
                return;

            var blueNoise = context.resources.blueNoise64;
            if (++m_NoiseTextureIndex >= blueNoise.Length)
                m_NoiseTextureIndex = 0;

            var noiseTex = blueNoise[m_NoiseTextureIndex];
            if (noiseTex == null)
                return;

            float rndOffsetX = ((m_NoiseTextureIndex * 0.61803398875f) % 1f);
            float rndOffsetY = ((m_NoiseTextureIndex * 0.38196601125f) % 1f);
            sheet.properties.SetTexture(ShaderIDs.DitheringTex, noiseTex);
            sheet.properties.SetVector(ShaderIDs.Dithering_Coords, new Vector4(
                (float)context.screenWidth / Mathf.Max(1, noiseTex.width),
                (float)context.screenHeight / Mathf.Max(1, noiseTex.height),
                rndOffsetX,
                rndOffsetY
            ));
        }
    }
}
