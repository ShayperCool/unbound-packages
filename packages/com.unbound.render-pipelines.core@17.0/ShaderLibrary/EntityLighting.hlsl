#ifndef UNBOUND_CORE_ENTITY_LIGHTING_INCLUDED
#define UNBOUND_CORE_ENTITY_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SphericalHarmonics.hlsl"

float3 SampleSH4(float4 shAr, float4 shAg, float4 shAb, float3 N)
{
    float3 res = max(float3(dot(shAr, float4(N, 1.0)), dot(shAg, float4(N, 1.0)), dot(shAb, float4(N, 1.0))), 0.0);
    #ifdef UNITY_COLORSPACE_GAMMA
        res = LinearToSRGB(res);
    #endif
    return res;
}

float3 DecodeHDREnvironment(float4 encodedIrradiance, float4 decodeInstructions)
{
    float alpha = max(decodeInstructions.w * (encodedIrradiance.a - 1.0) + 1.0, 0.0);
    return (decodeInstructions.x * PositivePow(alpha, decodeInstructions.y)) * encodedIrradiance.rgb;
}

float3 DecodeLightmapRGBM(float4 data, float4 decodeInstructions)
{
    return (decodeInstructions.x * PositivePow(data.a, decodeInstructions.y)) * data.rgb;
}

float3 DecodeLightmapDoubleLDR(float4 encodedColor, float4 decodeInstructions)
{
    return encodedColor.rgb * decodeInstructions.x;
}

float3 DecodeLightmap(float4 encodedIlluminance, float4 decodeInstructions)
{
    #if defined(UNITY_LIGHTMAP_RGBM_ENCODING)
        return DecodeLightmapRGBM(encodedIlluminance, decodeInstructions);
    #elif defined(UNITY_LIGHTMAP_DLDR_ENCODING)
        return DecodeLightmapDoubleLDR(encodedIlluminance, decodeInstructions);
    #else
        return encodedIlluminance.rgb;
    #endif
}

#ifndef TEXTURE2D_LIGHTMAP_PARAM
#if defined(UNITY_LIGHTMAP_TEXTURE_ARRAY)
    #define TEXTURE2D_LIGHTMAP_PARAM(tex, samp) TEXTURE2D_ARRAY_PARAM(tex, samp)
    #define TEXTURE2D_LIGHTMAP_ARGS(tex, samp)  TEXTURE2D_ARRAY_ARGS(tex, samp)
    #define TEXTURE2D_SHADOWMASK_PARAM(tex, samp) TEXTURE2D_ARRAY_PARAM(tex, samp)
    #define TEXTURE2D_SHADOWMASK_ARGS(tex, samp)  TEXTURE2D_ARRAY_ARGS(tex, samp)
    #define LIGHTMAP_EXTRA_ARGS float2 uv, float slice
    #define LIGHTMAP_EXTRA_ARGS_USE uv, slice
    #define LIGHTMAP_EXTRA_PARAMS float2 uv, float slice
#else
    #define TEXTURE2D_LIGHTMAP_PARAM(tex, samp) TEXTURE2D_PARAM(tex, samp)
    #define TEXTURE2D_LIGHTMAP_ARGS(tex, samp)  TEXTURE2D_ARGS(tex, samp)
    #define TEXTURE2D_SHADOWMASK_PARAM(tex, samp) TEXTURE2D_PARAM(tex, samp)
    #define TEXTURE2D_SHADOWMASK_ARGS(tex, samp)  TEXTURE2D_ARGS(tex, samp)
    #define LIGHTMAP_EXTRA_ARGS float2 uv
    #define LIGHTMAP_EXTRA_ARGS_USE uv
    #define LIGHTMAP_EXTRA_PARAMS float2 uv
#endif
#endif

#ifndef LIGHTMAP_NAME
    #define LIGHTMAP_NAME unity_Lightmap
    #define LIGHTMAP_INDIRECTION_NAME unity_LightmapInd
    #define LIGHTMAP_SAMPLER_NAME samplerunity_Lightmap
    #define SHADOWMASK_NAME unity_ShadowMask
    #define SHADOWMASK_SAMPLER_NAME samplerunity_ShadowMask
#endif

float3 SampleSingleLightmap(TEXTURE2D_LIGHTMAP_PARAM(lightmapTex, lightmapSampler), LIGHTMAP_EXTRA_ARGS, float4 transform, bool encodedLightmap, float4 decodeInstructions)
{
    uv = uv * transform.xy + transform.zw;
#if defined(UNITY_LIGHTMAP_TEXTURE_ARRAY)
    float4 illuminance = SAMPLE_TEXTURE2D_ARRAY(lightmapTex, lightmapSampler, uv, slice);
#else
    float4 illuminance = SAMPLE_TEXTURE2D(lightmapTex, lightmapSampler, uv);
#endif
    return encodedLightmap ? DecodeLightmap(illuminance, decodeInstructions) : illuminance.rgb;
}

float3 SampleDirectionalLightmap(TEXTURE2D_LIGHTMAP_PARAM(lightmapTex, lightmapSampler), TEXTURE2D_LIGHTMAP_PARAM(lightmapDirTex, lightmapDirSampler), LIGHTMAP_EXTRA_ARGS, float4 transform, float3 normalWS, float3 backNormalWS, bool encodedLightmap, float4 decodeInstructions)
{
    uv = uv * transform.xy + transform.zw;
#if defined(UNITY_LIGHTMAP_TEXTURE_ARRAY)
    float4 direction = SAMPLE_TEXTURE2D_ARRAY(lightmapDirTex, lightmapDirSampler, uv, slice);
    float4 rawIllum = SAMPLE_TEXTURE2D_ARRAY(lightmapTex, lightmapSampler, uv, slice);
#else
    float4 direction = SAMPLE_TEXTURE2D(lightmapDirTex, lightmapDirSampler, uv);
    float4 rawIllum = SAMPLE_TEXTURE2D(lightmapTex, lightmapSampler, uv);
#endif
    float3 illuminance = encodedLightmap ? DecodeLightmap(rawIllum, decodeInstructions) : rawIllum.rgb;
    float halfLambert = dot(normalWS, direction.xyz - 0.5) + 0.5;
    return illuminance * halfLambert / max(1e-4, direction.w);
}

float3 SampleDirectionalLightmap(TEXTURE2D_LIGHTMAP_PARAM(lightmapTex, lightmapSampler), TEXTURE2D_LIGHTMAP_PARAM(lightmapDirTex, lightmapDirSampler), LIGHTMAP_EXTRA_ARGS, float4 transform, float3 normalWS, bool encodedLightmap, float4 decodeInstructions)
{
    return SampleDirectionalLightmap(TEXTURE2D_LIGHTMAP_ARGS(lightmapTex, lightmapSampler), TEXTURE2D_LIGHTMAP_ARGS(lightmapDirTex, lightmapDirSampler), LIGHTMAP_EXTRA_ARGS_USE, transform, normalWS, -normalWS, encodedLightmap, decodeInstructions);
}

float3 SampleDirectionalLightmap(TEXTURE2D_LIGHTMAP_PARAM(lightmapTex, lightmapSampler), TEXTURE2D_LIGHTMAP_PARAM(lightmapDirTex, lightmapDirSampler), LIGHTMAP_EXTRA_ARGS, float4 transform, float3 normalWS, float4 decodeInstructions)
{
#if defined(UNITY_LIGHTMAP_FULL_HDR)
    bool encodedLightmap = false;
#else
    bool encodedLightmap = true;
#endif
    return SampleDirectionalLightmap(TEXTURE2D_LIGHTMAP_ARGS(lightmapTex, lightmapSampler), TEXTURE2D_LIGHTMAP_ARGS(lightmapDirTex, lightmapDirSampler), LIGHTMAP_EXTRA_ARGS_USE, transform, normalWS, -normalWS, encodedLightmap, decodeInstructions);
}

float3 SampleDirectionalLightmap(TEXTURE2D_LIGHTMAP_PARAM(lightmapTex, lightmapSampler), TEXTURE2D_LIGHTMAP_PARAM(lightmapDirTex, lightmapDirSampler), LIGHTMAP_EXTRA_ARGS, float4 transform, float3 normalWS, float3 backNormalWS, float4 decodeInstructions)
{
#if defined(UNITY_LIGHTMAP_FULL_HDR)
    bool encodedLightmap = false;
#else
    bool encodedLightmap = true;
#endif
    return SampleDirectionalLightmap(TEXTURE2D_LIGHTMAP_ARGS(lightmapTex, lightmapSampler), TEXTURE2D_LIGHTMAP_ARGS(lightmapDirTex, lightmapDirSampler), LIGHTMAP_EXTRA_ARGS_USE, transform, normalWS, backNormalWS, encodedLightmap, decodeInstructions);
}

float3 SampleSingleLightmap(TEXTURE2D_LIGHTMAP_PARAM(lightmapTex, lightmapSampler), LIGHTMAP_EXTRA_ARGS, float4 transform, float4 decodeInstructions)
{
#if defined(UNITY_LIGHTMAP_FULL_HDR)
    bool encodedLightmap = false;
#else
    bool encodedLightmap = true;
#endif
    return SampleSingleLightmap(TEXTURE2D_LIGHTMAP_ARGS(lightmapTex, lightmapSampler), LIGHTMAP_EXTRA_ARGS_USE, transform, encodedLightmap, decodeInstructions);
}

float4 SampleShadowmask(TEXTURE2D_SHADOWMASK_PARAM(shadowmaskTex, shadowmaskSampler), LIGHTMAP_EXTRA_ARGS)
{
#if defined(UNITY_LIGHTMAP_TEXTURE_ARRAY)
    return SAMPLE_TEXTURE2D_ARRAY(shadowmaskTex, shadowmaskSampler, uv, slice);
#else
    return SAMPLE_TEXTURE2D(shadowmaskTex, shadowmaskSampler, uv);
#endif
}

#endif
