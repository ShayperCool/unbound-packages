// MIT License - Clean-room Unbound Universal RP Decal projection & input utilities.
#ifndef UNBOUND_URP_DECAL_INPUT_INCLUDED
#define UNBOUND_URP_DECAL_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float4 _NormalMap_ST;
    float4 _MaskMap_ST;
    half4 _BaseColor;
    float2 _DecalAngleFade;     // x: scale, y: bias for dot(surfaceNormal, decalForward)
    float _DecalMeshDepthBias;
    float _DecalMeshViewBias;
    half _NormalBlend;
    half _MetallicScale;
    half _SmoothnessScale;
    half _DecalFadeFactor;
CBUFFER_END

float3 TransformWorldToDecalSpace(float3 positionWS)
{
    return TransformWorldToObject(positionWS);
}

bool IsInsideDecalBox(float3 positionDS)
{
    float3 absPos = abs(positionDS);
    return (absPos.x <= 0.5) && (absPos.y <= 0.5) && (absPos.z <= 0.5);
}

float2 ComputeDecalUV(float3 positionDS, float4 uvScaleOffset)
{
    float2 uv = positionDS.xy + 0.5;
    return uv * uvScaleOffset.xy + uvScaleOffset.zw;
}

half ComputeDecalAngleFade(half3 surfaceNormalWS, half3 decalForwardWS, float2 angleFadeParams)
{
    half ndot = saturate(dot(surfaceNormalWS, -decalForwardWS));
    if (angleFadeParams.x <= 0.0 && angleFadeParams.y <= 0.0)
        return 1.0h;
    return saturate(ndot * (half)angleFadeParams.x + (half)angleFadeParams.y);
}

void ClipDecalPosition(float3 positionDS)
{
    clip(0.5 - abs(positionDS));
}

#endif
