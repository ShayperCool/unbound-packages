// Clean-room geometric primitives and plane helpers for ShaderLibrary/GeometricTools.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_GEOMETRICTOOLS_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_GEOMETRICTOOLS_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

// Signed distance from point p to plane (normal = plane.xyz, offset = plane.w)
float DistanceFromPlane(float3 pos, float4 plane)
{
    return dot(float4(pos, 1.0), plane);
}

bool CullSphereFrustum(float3 center, float radius, float4 frustumPlanes[6])
{
    UNITY_UNROLL
    for (int i = 0; i < 6; i++)
    {
        if (DistanceFromPlane(center, frustumPlanes[i]) < -radius)
            return true;
    }
    return false;
}

#endif
