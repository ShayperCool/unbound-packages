// MIT License - Clean-room Unbound Universal RP LOD cross-fade dithering.
#ifndef UNBOUND_URP_LOD_CROSS_FADE_INCLUDED
#define UNBOUND_URP_LOD_CROSS_FADE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float GetBayer4x4Threshold(uint2 pixelCoord)
{
    static const float kBayerMatrix[16] =
    {
         1.0 / 17.0,  9.0 / 17.0,  3.0 / 17.0, 11.0 / 17.0,
        13.0 / 17.0,  5.0 / 17.0, 15.0 / 17.0,  7.0 / 17.0,
         4.0 / 17.0, 12.0 / 17.0,  2.0 / 17.0, 10.0 / 17.0,
        16.0 / 17.0,  8.0 / 17.0, 14.0 / 17.0,  6.0 / 17.0
    };
    uint idx = (pixelCoord.y & 3u) * 4u + (pixelCoord.x & 3u);
    return kBayerMatrix[idx];
}

void LODDitheringTransition(uint2 fadeMaskSeed, float ditherFactor)
{
    float threshold = GetBayer4x4Threshold(fadeMaskSeed);
    float signedThreshold = (ditherFactor < 0.0) ? -threshold : threshold;
    clip(ditherFactor - signedThreshold);
}

void LODFadeCrossFade(float4 positionCS)
{
#if defined(LOD_FADE_CROSSFADE)
    LODDitheringTransition((uint2)positionCS.xy, unity_LODFade.x);
#endif
}

#endif
