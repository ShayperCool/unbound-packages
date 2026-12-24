// Clean-room polygonal area light irradiance helpers for ShaderLibrary/AreaLighting.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_AREALIGHTING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_AREALIGHTING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float3 ComputeEdgeFactor(float3 V1, float3 V2)
{
    float V1oV2 = dot(V1, V2);
    float3 V1xV2 = cross(V1, V2);
    float sinTheta = length(V1xV2);
    float theta = atan2(sinTheta, V1oV2);
    return (sinTheta > 1e-5) ? (V1xV2 * (theta / sinTheta)) : float3(0.0, 0.0, 0.0);
}

float PolygonIrradiance(float4x3 L)
{
    float3 F = ComputeEdgeFactor(L[0], L[1])
             + ComputeEdgeFactor(L[1], L[2])
             + ComputeEdgeFactor(L[2], L[3])
             + ComputeEdgeFactor(L[3], L[0]);
    return saturate(abs(F.z) * INV_TWO_PI);
}

#endif
