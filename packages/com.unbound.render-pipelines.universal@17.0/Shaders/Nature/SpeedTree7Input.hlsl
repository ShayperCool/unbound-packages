// MIT License - Clean-room Unbound Universal RP SpeedTree 7 geometry input.
#ifndef UNBOUND_URP_SPEEDTREE7_INPUT_INCLUDED
#define UNBOUND_URP_SPEEDTREE7_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/Nature/SpeedTree7CommonInput.hlsl"

float3 ComputeSpeedTree7LeafOffset(float3 positionOS, float3 anchorOS, float windQuality)
{
    if (windQuality <= 0.0)
        return positionOS;
    float3 offset = positionOS - anchorOS;
    float ripple = sin(_Time.y * 2.5 + dot(anchorOS, float3(1.7, 2.3, 1.1))) * _ST_WindLeaf1Ripple.y;
    offset += _ST_WindVector.xyz * (ripple * 0.15);
    return anchorOS + offset;
}

half4 SampleSpeedTree7DetailAlbedo(float2 uv, float2 detailUV)
{
    half4 baseCol = (half4)SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * _Color;
#if defined(EFFECT_EXTRA_TEX)
    half4 detail = (half4)SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, detailUV);
    baseCol.rgb = lerp(baseCol.rgb, detail.rgb, detail.a);
#endif
    return baseCol;
}

#endif
