#ifndef UNBOUND_URP_AMBIENT_OCCLUSION_INCLUDED
#define UNBOUND_URP_AMBIENT_OCCLUSION_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct AmbientOcclusionFactor
{
    half indirectAmbientOcclusion;
    half directAmbientOcclusion;
};

half SampleAmbientOcclusion(float2 normalizedScreenSpaceUV)
{
    #if defined(_SCREEN_SPACE_OCCLUSION) && !defined(_SURFACE_TYPE_TRANSPARENT)
        return SAMPLE_TEXTURE2D(_ScreenSpaceOcclusionTexture, sampler_ScreenSpaceOcclusionTexture, normalizedScreenSpaceUV).r;
    #else
        return 1.0h;
    #endif
}

AmbientOcclusionFactor GetScreenSpaceAmbientOcclusion(float2 normalizedScreenSpaceUV)
{
    AmbientOcclusionFactor aoFactor;
    #if defined(_SCREEN_SPACE_OCCLUSION) && !defined(_SURFACE_TYPE_TRANSPARENT)
        half ssao = saturate(SampleAmbientOcclusion(normalizedScreenSpaceUV) + (1.0h - _AmbientOcclusionParam.x));
        aoFactor.indirectAmbientOcclusion = ssao;
        aoFactor.directAmbientOcclusion = lerp(1.0h, ssao, _AmbientOcclusionParam.w);
    #else
        aoFactor.indirectAmbientOcclusion = 1.0h;
        aoFactor.directAmbientOcclusion = 1.0h;
    #endif
    return aoFactor;
}

#endif
