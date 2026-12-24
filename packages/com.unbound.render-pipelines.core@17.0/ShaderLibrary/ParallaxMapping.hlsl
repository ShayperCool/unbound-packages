// Clean-room single-step parallax offset mapping for ShaderLibrary/ParallaxMapping.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_PARALLAXMAPPING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_PARALLAXMAPPING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float2 ParallaxOffset1Step(float height, float amplitude, float3 viewDirTS)
{
    float h = height * amplitude - amplitude * 0.5;
    float3 v = SafeNormalize(viewDirTS);
    v.z += 0.42;
    return h * (v.xy / max(v.z, 1e-4));
}

float2 ParallaxMapping(TEXTURE2D_PARAM(heightMap, sampler_heightMap), float3 viewDirTS, float scale, float2 uv)
{
    float h = SAMPLE_TEXTURE2D(heightMap, sampler_heightMap, uv).g;
    return ParallaxOffset1Step(h, scale, viewDirTS);
}

#endif
