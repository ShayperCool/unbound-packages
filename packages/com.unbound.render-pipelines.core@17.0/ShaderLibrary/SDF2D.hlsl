// Clean-room 2D signed distance field and primitive drawing helpers for ShaderLibrary/SDF2D.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_SDF2D_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_SDF2D_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float SdCircle(float2 p, float r)
{
    return length(p) - r;
}

float SdBox(float2 p, float2 b)
{
    float2 d = abs(p) - b;
    return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}

float SdSegment(float2 p, float2 a, float2 b)
{
    float2 pa = p - a;
    float2 ba = b - a;
    float h = saturate(dot(pa, ba) / max(dot(ba, ba), FLT_EPS));
    return length(pa - ba * h);
}

float DrawSegment(float2 p, float2 a, float2 b, float thickness, float feather)
{
    float d = SdSegment(p, a, b);
    return saturate(1.0 - smoothstep(thickness * 0.5, thickness * 0.5 + max(feather, FLT_EPS), d));
}

float DrawSegment(float2 p, float2 a, float2 b, float thickness)
{
    return DrawSegment(p, a, b, thickness, 1.0);
}

float DrawSegment(float2 p, float2 a, float2 b)
{
    return DrawSegment(p, a, b, 1.0, 1.0);
}

bool IsPointInTriangle(float2 p, float2 a, float2 b, float2 c)
{
    float2 v0 = c - a;
    float2 v1 = b - a;
    float2 v2 = p - a;
    float dot00 = dot(v0, v0);
    float dot01 = dot(v0, v1);
    float dot02 = dot(v0, v2);
    float dot11 = dot(v1, v1);
    float dot12 = dot(v1, v2);
    float denom = dot00 * dot11 - dot01 * dot01;
    if (abs(denom) <= FLT_EPS)
        return false;
    float invDenom = 1.0 / denom;
    float u = (dot11 * dot02 - dot01 * dot12) * invDenom;
    float v = (dot00 * dot12 - dot01 * dot02) * invDenom;
    return (u >= 0.0) && (v >= 0.0) && (u + v <= 1.0);
}

#endif
