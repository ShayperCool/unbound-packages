// MIT License - Clean-room Unbound Universal RP SimpleLit material input.
#ifndef UNBOUND_URP_SIMPLE_LIT_INPUT_INCLUDED
#define UNBOUND_URP_SIMPLE_LIT_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _SpecColor;
    half4 _EmissionColor;
    half _Cutoff;
    half _Surface;
    half _Smoothness;
    half _BumpScale;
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
UNITY_DOTS_INSTANCING_END(MaterialPropertyMetadata)
#define _BaseColor URP_DOTS_PROP_ACCESS(float4, _BaseColor)
#define _SpecColor URP_DOTS_PROP_ACCESS(float4, _SpecColor)
#define _EmissionColor URP_DOTS_PROP_ACCESS(float4, _EmissionColor)
#define _Cutoff URP_DOTS_PROP_ACCESS(float, _Cutoff)
#define _Smoothness URP_DOTS_PROP_ACCESS(float, _Smoothness)
#define _BumpScale URP_DOTS_PROP_ACCESS(float, _BumpScale)
#define _Surface URP_DOTS_PROP_ACCESS(float, _Surface)
#endif

TEXTURE2D(_SpecGlossMap); SAMPLER(sampler_SpecGlossMap);

half4 SampleSpecularSmoothness(float2 uv, half alpha, half4 specColor, TEXTURE2D(specMap), SAMPLER(sampler_specMap))
{
    half4 specularSmoothness = half4(0.0h, 0.0h, 0.0h, 1.0h);
#ifdef _SPECGLOSSMAP
    specularSmoothness = (half4)SAMPLE_TEXTURE2D_BIAS(specMap, sampler_specMap, uv, _GlobalMipBias.x);
#elif defined(_SPECULAR_COLOR)
    specularSmoothness = specColor;
#endif
#ifdef _GLOSSINESS_FROM_BASE_ALPHA
    specularSmoothness.a = alpha;
#endif
    specularSmoothness.a = saturate(specularSmoothness.a * max(_Smoothness, 0.01h));
    return specularSmoothness;
}

void InitializeSimpleLitSurfaceData(float2 uv, out SurfaceData outSurfaceData)
{
    half4 diffuseAlpha = SampleAlbedoAlpha(uv, _BaseMap, sampler_BaseMap);
    half3 diffuse = diffuseAlpha.rgb * _BaseColor.rgb;
    half alpha = diffuseAlpha.a * _BaseColor.a;
    AlphaDiscard(alpha, _Cutoff);

    half4 specularSmoothness = SampleSpecularSmoothness(uv, diffuseAlpha.a, _SpecColor, _SpecGlossMap, sampler_SpecGlossMap);

    outSurfaceData.albedo = diffuse;
    outSurfaceData.alpha = alpha;
    outSurfaceData.metallic = 0.0h;
    outSurfaceData.specular = specularSmoothness.rgb;
    outSurfaceData.smoothness = specularSmoothness.a;
    outSurfaceData.normalTS = SampleNormal(uv, _BumpMap, sampler_BumpMap, _BumpScale);
    outSurfaceData.occlusion = 1.0h;
    outSurfaceData.emission = SampleEmission(uv, _EmissionColor.rgb, _EmissionMap, sampler_EmissionMap);
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
