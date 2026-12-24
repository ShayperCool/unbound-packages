// Clean-room six-way directional lightmap evaluation for ShaderLibrary/SixWayLighting.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SIXWAYLIGHTING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SIXWAYLIGHTING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float EvaluateSixWayFactor(float3 lightDirTS, float4 positiveMaps, float4 negativeMaps)
{
    float x = lightDirTS.x >= 0.0 ? positiveMaps.r * lightDirTS.x : negativeMaps.r * (-lightDirTS.x);
    float y = lightDirTS.y >= 0.0 ? positiveMaps.g * lightDirTS.y : negativeMaps.g * (-lightDirTS.y);
    float z = lightDirTS.z >= 0.0 ? positiveMaps.b * lightDirTS.z : negativeMaps.b * (-lightDirTS.z);
    return saturate(x + y + z);
}

#endif
