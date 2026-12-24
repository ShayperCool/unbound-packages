// MIT License - Clean-room Unbound Universal RP SpeedTree 8 material input.
#ifndef UNBOUND_URP_SPEEDTREE8_INPUT_INCLUDED
#define UNBOUND_URP_SPEEDTREE8_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTreeUtility.hlsl"

TEXTURE2D(_MainTex);       SAMPLER(sampler_MainTex);
TEXTURE2D(_ExtraTex);      SAMPLER(sampler_ExtraTex);
TEXTURE2D(_SubsurfaceTex); SAMPLER(sampler_SubsurfaceTex);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    half4 _Color;
    half4 _HueVariationColor;
    half4 _SubsurfaceColor;
    half _Glossiness;
    half _Metallic;
    half _SubsurfaceIndirect;
    half _BillboardShadowFade;
    half _Cutoff;
    half _WindQuality;
CBUFFER_END

void InitializeSpeedTree8SurfaceData(float2 uv, float3 objectOriginWS, out SurfaceData outSurfaceData, out half3 outSubsurface)
{
    half4 diffuse = (half4)SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * _Color;
    AlphaDiscard(diffuse.a, max(_Cutoff, 0.333h));
#if defined(EFFECT_HUE_VARIATION)
    diffuse.rgb = ApplySpeedTreeHueVariation(diffuse.rgb, _HueVariationColor, objectOriginWS);
#endif
    half4 extra = (half4)SAMPLE_TEXTURE2D(_ExtraTex, sampler_ExtraTex, uv);
    outSubsurface = (half3)SAMPLE_TEXTURE2D(_SubsurfaceTex, sampler_SubsurfaceTex, uv).rgb * _SubsurfaceColor.rgb;

    outSurfaceData.albedo = diffuse.rgb;
    outSurfaceData.alpha = diffuse.a;
    outSurfaceData.metallic = saturate(extra.g * _Metallic);
    outSurfaceData.specular = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.smoothness = saturate(extra.r * _Glossiness);
    outSurfaceData.normalTS = SampleNormal(uv, _BumpMap, sampler_BumpMap, 1.0h);
    outSurfaceData.occlusion = saturate(extra.b);
    outSurfaceData.emission = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
