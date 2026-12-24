// Clean-room AABB/frustum/sphere geometry utilities for Runtime/GPUDriven/GeometryUtilities.hlsl.
#ifndef UNBOUND_CORE_GPUDRIVEN_GEOMETRYUTILITIES_HLSL_INCLUDED
#define UNBOUND_CORE_GPUDRIVEN_GEOMETRYUTILITIES_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

struct AABB
{
    float3 center;
    float3 extents;
};

bool TestAABBPlane(AABB box, float4 plane)
{
    float r = dot(box.extents, abs(plane.xyz));
    float d = dot(box.center, plane.xyz) + plane.w;
    return (d + r) >= 0.0;
}

bool TestAABBFrustum(AABB box, float4 planes[6])
{
    [unroll]
    for (int i = 0; i < 6; i++)
    {
        if (!TestAABBPlane(box, planes[i]))
            return false;
    }
    return true;
}

#endif
