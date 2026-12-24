// Clean-room triangle tessellation factor and Phong tessellation helpers for ShaderLibrary/Tessellation.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_TESSELLATION_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_TESSELLATION_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float4 CalcTriTessFactorsFromEdgeTessFactors(float3 triVertexFactors)
{
    float4 tess;
    tess.x = triVertexFactors.x;
    tess.y = triVertexFactors.y;
    tess.z = triVertexFactors.z;
    tess.w = (triVertexFactors.x + triVertexFactors.y + triVertexFactors.z) / 3.0;
    return tess;
}

float CalcDistanceTessFactor(float3 vertexPosWS, float3 cameraPosWS, float minDist, float maxDist, float tess)
{
    float dist = distance(vertexPosWS, cameraPosWS);
    float f = clamp(1.0 - (dist - minDist) / max(maxDist - minDist, FLT_EPS), 0.01, 1.0) * tess;
    return f;
}

float3 PhongTessellation(float3 positionWS, float3 p0, float3 p1, float3 p2, float3 n0, float3 n1, float3 n2, float3 baryCoords, float shape)
{
    float3 c0 = positionWS - dot(positionWS - p0, n0) * n0;
    float3 c1 = positionWS - dot(positionWS - p1, n1) * n1;
    float3 c2 = positionWS - dot(positionWS - p2, n2) * n2;
    float3 phongPos = baryCoords.x * c0 + baryCoords.y * c1 + baryCoords.z * c2;
    return lerp(positionWS, phongPos, shape);
}

#endif
