// Clean-room most representative point helpers for ShaderLibrary/MostRepresentativePoint.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_MOSTREPRESENTATIVEPOINT_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_MOSTREPRESENTATIVEPOINT_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float3 ClosestPointOnSegment(float3 p, float3 a, float3 b)
{
    float3 ab = b - a;
    float t = saturate(dot(p - a, ab) / max(dot(ab, ab), FLT_EPS));
    return a + ab * t;
}

float3 ClosestPointOnSphere(float3 rayDir, float3 sphereCenter, float sphereRadius)
{
    float3 centerToRay = dot(sphereCenter, rayDir) * rayDir - sphereCenter;
    float dist = length(centerToRay);
    return sphereCenter + centerToRay * saturate(sphereRadius / max(dist, FLT_EPS));
}

#endif
