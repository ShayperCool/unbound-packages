// MIT License - Clean-room Unbound Universal RP SpeedTree 7 common material input.
#ifndef UNBOUND_URP_SPEEDTREE7_COMMON_INPUT_INCLUDED
#define UNBOUND_URP_SPEEDTREE7_COMMON_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTreeUtility.hlsl"

TEXTURE2D(_MainTex);   SAMPLER(sampler_MainTex);
TEXTURE2D(_DetailTex); SAMPLER(sampler_DetailTex);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    float4 _DetailTex_ST;
    half4 _Color;
    half4 _HueVariation;
    half _Cutoff;
    half _Shininess;
    half _WindQuality;
CBUFFER_END

void InitializeSpeedTree7SurfaceData(float2 uv, float3 objectOriginWS, out SurfaceData outSurfaceData)
{
    half4 diffuse = (half4)SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * _Color;
    AlphaDiscard(diffuse.a, _Cutoff);
#if defined(EFFECT_HUE_VARIATION)
    diffuse.rgb = ApplySpeedTreeHueVariation(diffuse.rgb, _HueVariation, objectOriginWS);
#endif
    outSurfaceData.albedo = diffuse.rgb;
    outSurfaceData.alpha = diffuse.a;
    outSurfaceData.metallic = 0.0h;
    outSurfaceData.specular = half3(0.04h, 0.04h, 0.04h);
    outSurfaceData.smoothness = saturate(_Shininess);
    outSurfaceData.normalTS = SampleNormal(uv, _BumpMap, sampler_BumpMap, 1.0h);
    outSurfaceData.occlusion = 1.0h;
    outSurfaceData.emission = half3(0.0h, 0.0h, 0.0h);
    outSurfaceData.clearCoatMask = 0.0h;
    outSurfaceData.clearCoatSmoothness = 0.0h;
}

#endif
