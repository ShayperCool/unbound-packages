// MIT License - Clean-room Unbound Universal RP 2D shadow volume vertex extrusion.
#ifndef UNBOUND_URP_SHADOW_PROJECT_VERTEX_INCLUDED
#define UNBOUND_URP_SHADOW_PROJECT_VERTEX_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float _ShadowRadius;
float _ShadowSoftness;
float3 _ShadowLightPositionWS;

float3 ComputeShadowExtrusionPositionWS(float3 positionWS, float3 shadowPosWS)
{
    float3 delta = shadowPosWS - positionWS;
    float lenSq = dot(delta, delta);
    if (lenSq > 1e-6)
        return shadowPosWS;
    float2 fromLight = positionWS.xy - _ShadowLightPositionWS.xy;
    float dist = max(length(fromLight), 1e-4);
    float extrudeDist = max(_ShadowRadius, 10.0);
    return float3(positionWS.xy + (fromLight / dist) * extrudeDist, positionWS.z);
}

float4 ShadowProjectVertex(float3 positionOS, float3 shadowPosWS)
{
    float3 posWS = TransformObjectToWorld(positionOS);
    float3 extrudedWS = ComputeShadowExtrusionPositionWS(posWS, shadowPosWS);
    return TransformWorldToHClip(extrudedWS);
}

#endif
