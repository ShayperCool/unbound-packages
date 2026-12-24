// Clean-room punctual lighting attenuation and orientation helpers for ShaderLibrary/CommonLighting.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_COMMONLIGHTING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_COMMONLIGHTING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float ClampNdotV(float NdotV)
{
    return max(NdotV, 0.0001);
}

float DistanceAttenuation(float distanceSqr, float2 distanceAttenuation)
{
    float lightAtten = rcp(max(distanceSqr, 0.0001));
    float factor = distanceSqr * distanceAttenuation.x;
    float smoothFactor = saturate(1.0 - factor * factor);
    return lightAtten * (smoothFactor * smoothFactor);
}

float SmoothWindowedDistanceAttenuation(float distSqr, float invSqrAttRadius)
{
    float factor = distSqr * invSqrAttRadius;
    float smoothFactor = saturate(1.0 - factor * factor);
    return smoothFactor * smoothFactor;
}

float PunctualLightAttenuation(float4 distances, float rangeAttenuationScale, float rangeAttenuationBias, float lightAngleScale, float lightAngleOffset)
{
    float distAtten = DistanceAttenuation(distances.y, float2(rangeAttenuationScale, rangeAttenuationBias));
    float angleAtten = saturate(distances.z * lightAngleScale + lightAngleOffset);
    return distAtten * angleAtten * angleAtten;
}

float AngleAttenuation(float3 spotDirection, float3 lightDirection, float2 spotAttenuation)
{
    float SdotL = dot(spotDirection, lightDirection);
    float atten = saturate(SdotL * spotAttenuation.x + spotAttenuation.y);
    return atten * atten;
}

float3 GetViewDirectionTangentSpace(float4 tangentWS, float3 normalWS, float3 viewDirWS)
{
    float3 bitangentWS = cross(normalWS, tangentWS.xyz) * tangentWS.w;
    return float3(dot(viewDirWS, tangentWS.xyz), dot(viewDirWS, bitangentWS), dot(viewDirWS, normalWS));
}

#endif
