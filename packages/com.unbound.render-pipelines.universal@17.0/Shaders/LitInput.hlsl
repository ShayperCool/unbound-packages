#ifndef UNBOUND_URP_LIT_INPUT_INCLUDED
#define UNBOUND_URP_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _SpecColor;
    half4 _EmissionColor;
    half _Cutoff;
    half _Smoothness;
    half _Metallic;
    half _BumpScale;
    half _OcclusionStrength;
    half _Surface;
CBUFFER_END

#if defined(DOTS_INSTANCING_ON)
UNITY_DOTS_INSTANCING_START(MaterialPropertyMetadata)
    UNITY_DOTS_INSTANCED_PROP(float4, _BaseColor)
    UNITY_DOTS_INSTANCED_PROP(float4, _SpecColor)
    UNITY_DOTS_INSTANCED_PROP(float4, _EmissionColor)
    UNITY_DOTS_INSTANCED_PROP(float, _Cutoff)
    UNITY_DOTS_INSTANCED_PROP(float, _Smoothness)
    UNITY_DOTS_INSTANCED_PROP(float, _BumpScale)
    UNITY_DOTS_INSTANCED_PROP(float, _Surface)
    UNITY_DOTS_INSTANCED_PROP(float, _Metallic)
    UNITY_DOTS_INSTANCED_PROP(float, _OcclusionStrength)
UNITY_DOTS_INSTANCING_END(MaterialPropertyMetadata)
#define _BaseColor URP_DOTS_PROP_ACCESS(float4, _BaseColor)
#define _SpecColor URP_DOTS_PROP_ACCESS(float4, _SpecColor)
#define _EmissionColor URP_DOTS_PROP_ACCESS(float4, _EmissionColor)
#define _Cutoff URP_DOTS_PROP_ACCESS(float, _Cutoff)
#define _Smoothness URP_DOTS_PROP_ACCESS(float, _Smoothness)
#define _BumpScale URP_DOTS_PROP_ACCESS(float, _BumpScale)
#define _Surface URP_DOTS_PROP_ACCESS(float, _Surface)
#define _Metallic URP_DOTS_PROP_ACCESS(float, _Metallic)
#define _OcclusionStrength URP_DOTS_PROP_ACCESS(float, _OcclusionStrength)
#endif

TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
TEXTURE2D(_SpecGlossMap);     SAMPLER(sampler_SpecGlossMap);
TEXTURE2D(_OcclusionMap);     SAMPLER(sampler_OcclusionMap);

half4 SampleMetallicSpecGloss(float2 uv, half albedoAlpha)
{
    half4 specGloss;
    #ifdef _METALLICSPECGLOSSMAP
        #ifdef _SPECULAR_SETUP
            specGloss = half4(SAMPLE_TEXTURE2D_BIAS(_SpecGlossMap, sampler_SpecGlossMap, uv, _GlobalMipBias.x));
        #else
            specGloss = half4(SAMPLE_TEXTURE2D_BIAS(_MetallicGlossMap, sampler_MetallicGlossMap, uv, _GlobalMipBias.x));
        #endif
        #ifdef _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            specGloss.a = albedoAlpha * _Smoothness;
        #else
            specGloss.a *= _Smoothness;
        #endif
    #else
        #ifdef _SPECULAR_SETUP
            specGloss.rgb = _SpecColor.rgb;
        #else
            specGloss.rgb = _Metallic.rrr;
        #endif
        #ifdef _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            specGloss.a = albedoAlpha * _Smoothness;
        #else
            specGloss.a = _Smoothness;
        #endif
    #endif
    return specGloss;
}

half SampleOcclusion(float2 uv)
{
    #ifdef _OCCLUSIONMAP
        half occ = SAMPLE_TEXTURE2D_BIAS(_OcclusionMap, sampler_OcclusionMap, uv, _GlobalMipBias.x).g;
        return lerp(1.0h, occ, _OcclusionStrength);
    #else
        return 1.0h;
    #endif
}

void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData outSurfaceData)
{
    half4 albedoAlpha = SampleAlbedoAlpha(uv, _BaseMap, sampler_BaseMap);
    outSurfaceData.alpha = Alpha(albedoAlpha.a, _BaseColor, _Cutoff);
    outSurfaceData.albedo = albedoAlpha.rgb * _BaseColor.rgb;

    half4 specGloss = SampleMetallicSpecGloss(uv, albedoAlpha.a);
    #ifdef _SPECULAR_SETUP
        outSurfaceData.metallic = 1.0h;
        outSurfaceData.specular = specGloss.rgb;
    #else
        outSurfaceData.metallic = specGloss.r;
        outSurfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    #endif

    outSurfaceData.smoothness = specGloss.a;
    outSurfaceData.normalTS = SampleNormal(uv, _BumpMap, sampler_BumpMap, _BumpScale);
    outSurfaceData.occlusion = SampleOcclusion(uv);
    outSurfaceData.emission = SampleEmission(uv, _EmissionColor.rgb, _EmissionMap, sampler_EmissionMap);
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
