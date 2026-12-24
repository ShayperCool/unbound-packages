#ifndef UNBOUND_URP_SURFACE_INPUT_INCLUDED
#define UNBOUND_URP_SURFACE_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"

TEXTURE2D(_BaseMap);         SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap);         SAMPLER(sampler_BumpMap);
TEXTURE2D(_EmissionMap);     SAMPLER(sampler_EmissionMap);

half4 SampleAlbedoAlpha(float2 uv, TEXTURE2D(albedoAlphaMap), SAMPLER(sampler_albedoAlphaMap))
{
    return (half4)SAMPLE_TEXTURE2D_BIAS(albedoAlphaMap, sampler_albedoAlphaMap, uv, _GlobalMipBias.x);
}

half3 SampleNormal(float2 uv, TEXTURE2D(bumpMap), SAMPLER(sampler_bumpMap), half scale = 1.0h)
{
    #ifdef _NORMALMAP
        half4 n = SAMPLE_TEXTURE2D_BIAS(bumpMap, sampler_bumpMap, uv, _GlobalMipBias.x);
        return UnpackNormalScale(n, scale);
    #else
        return half3(0.0h, 0.0h, 1.0h);
    #endif
}

half3 SampleEmission(float2 uv, half3 emissionColor, TEXTURE2D(emissionMap), SAMPLER(sampler_emissionMap))
{
    #ifdef _EMISSION
        return SAMPLE_TEXTURE2D_BIAS(emissionMap, sampler_emissionMap, uv, _GlobalMipBias.x).rgb * emissionColor;
    #else
        return half3(0.0h, 0.0h, 0.0h);
    #endif
}

half Alpha(half albedoAlpha, half4 color, half cutoff)
{
    half alpha = albedoAlpha * color.a;
    AlphaDiscard(alpha, cutoff);
    return alpha;
}

#endif
