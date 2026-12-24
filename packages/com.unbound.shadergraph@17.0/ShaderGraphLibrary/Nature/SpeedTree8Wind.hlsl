#ifndef SPEEDTREE8_WIND_INCLUDED
#define SPEEDTREE8_WIND_INCLUDED

#include "Packages/com.unity.shadergraph/ShaderGraphLibrary/Nature/SpeedTreeCommon.hlsl"

// Clean-room Unbound SpeedTree 8 wind displacement helpers.

#ifndef UNBOUND_ST8_WIND_UNIFORMS_DEFINED
#define UNBOUND_ST8_WIND_UNIFORMS_DEFINED
CBUFFER_START(SpeedTree8Wind)
#ifndef UNBOUND_ST_WIND_VECTOR_DEFINED
#define UNBOUND_ST_WIND_VECTOR_DEFINED
    float4 _ST_WindVector;
#endif
    float4 _ST_WindGlobal;
    float4 _ST_WindBranch;
    float4 _ST_WindBranchTwitch;
    float4 _ST_WindBranchWhip;
    float4 _ST_WindBranchAnchor;
    float4 _ST_WindBranchAdherences;
    float4 _ST_WindTurbulences;
    float4 _ST_WindLeaf1Ripple;
    float4 _ST_WindLeaf1Tumble;
    float4 _ST_WindLeaf1Twitch;
    float4 _ST_WindLeaf2Ripple;
    float4 _ST_WindLeaf2Tumble;
    float4 _ST_WindLeaf2Twitch;
    float4 _ST_WindFrondRipple;
    float4 _ST_WindAnimation;
CBUFFER_END
#endif

void SpeedTree8Wind_float(
    float3 positionOS,
    float3 normalOS,
    float4 uv0,
    float4 uv1,
    float4 uv2,
    float4 uv3,
    float windQuality,
    out float3 outPositionOS,
    out float3 outNormalOS)
{
    outPositionOS = positionOS;
    outNormalOS = normalOS;
    if (windQuality > 0.5f)
    {
        float3 localWind = TransformWindVectorFromWorldToLocalSpace(_ST_WindVector.xyz);
        float swayPhase = sin(_ST_WindGlobal.x + dot(positionOS, float3(0.37f, 0.21f, 0.43f)));
        float heightWeight = saturate(positionOS.y * _ST_WindGlobal.y);
        outPositionOS += localWind * (swayPhase * heightWeight * _ST_WindGlobal.z);
    }
}

void SpeedTree8Wind_half(
    half3 positionOS,
    half3 normalOS,
    half4 uv0,
    half4 uv1,
    half4 uv2,
    half4 uv3,
    half windQuality,
    out half3 outPositionOS,
    out half3 outNormalOS)
{
    float3 p, n;
    SpeedTree8Wind_float((float3)positionOS, (float3)normalOS, (float4)uv0, (float4)uv1, (float4)uv2, (float4)uv3, (float)windQuality, p, n);
    outPositionOS = (half3)p;
    outNormalOS = (half3)n;
}

#endif // SPEEDTREE8_WIND_INCLUDED
