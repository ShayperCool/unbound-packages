#ifndef UNBOUND_RR_TRIANGLE_MESH_HLSL
#define UNBOUND_RR_TRIANGLE_MESH_HLSL

#include "intersector_common.hlsl"

struct RRTriangleIndices
{
    uint i0;
    uint i1;
    uint i2;
    uint originalPrimitiveIndex;
};

bool RRIntersectTriangle(
    float3 rayOrigin,
    float3 rayDir,
    float tMin,
    float tMax,
    float3 v0,
    float3 v1,
    float3 v2,
    uint instanceFlags,
    uint rayFlags,
    out float outT,
    out float2 outUV,
    out bool outFrontFace)
{
    outT = tMax;
    outUV = float2(0.0f, 0.0f);
    outFrontFace = true;

    float3 e1 = v1 - v0;
    float3 e2 = v2 - v0;
    float3 pvec = cross(rayDir, e2);
    float det = dot(e1, pvec);

    // Negated comparisons reject NaN safely under IEEE-754.
    if (!(abs(det) >= 1e-12f))
        return false;

    bool frontCCW = (instanceFlags & 2u) != 0u;
    bool isFront = frontCCW ? (det < 0.0f) : (det > 0.0f);

    bool cullingEnabled = (instanceFlags & 1u) != 0u;
    if (cullingEnabled)
    {
        if (((rayFlags & RR_RAY_FLAG_CULL_BACK) != 0u) && !isFront)
            return false;
        if (((rayFlags & RR_RAY_FLAG_CULL_FRONT) != 0u) && isFront)
            return false;
    }

    float invDet = 1.0f / det;
    float3 tvec = rayOrigin - v0;
    float u = dot(tvec, pvec) * invDet;
    if (!(u >= 0.0f && u <= 1.0f))
        return false;

    float3 qvec = cross(tvec, e1);
    float v = dot(rayDir, qvec) * invDet;
    if (!(v >= 0.0f && (u + v) <= 1.0f))
        return false;

    float t = dot(e2, qvec) * invDet;
    if (!(t >= tMin && t <= tMax))
        return false;

    outT = t;
    outUV = float2(u, v);
    outFrontFace = isFront;
    return true;
}

#endif
