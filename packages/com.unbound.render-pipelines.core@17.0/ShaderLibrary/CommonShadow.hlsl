// Clean-room shadow bias and coordinate helpers for ShaderLibrary/CommonShadow.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_COMMONSHADOW_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_COMMONSHADOW_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float3 ApplyShadowNormalBias(float3 positionWS, float3 normalWS, float3 lightDirection, float depthBias, float normalBias)
{
    float invNdotL = 1.0 - saturate(dot(lightDirection, normalWS));
    float scale = invNdotL * normalBias;
    return positionWS + lightDirection * depthBias + normalWS * scale;
}

float ComputeCascadeBlendFactor(float distanceSq, float maxDistanceSq, float fadeScale)
{
    return saturate((1.0 - distanceSq / max(maxDistanceSq, FLT_EPS)) * fadeScale);
}

#endif
