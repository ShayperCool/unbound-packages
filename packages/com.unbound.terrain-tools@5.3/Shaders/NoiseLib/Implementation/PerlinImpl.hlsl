#ifndef NOISE_PERLIN_IMPL_INC
#define NOISE_PERLIN_IMPL_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/NoiseCommon.hlsl"

float PerlinGrad2D(float2 cell, float2 fracPos)
{
    float2 g = hash22(cell) * 2.0 - 1.0;
    float len = max(length(g), 1e-5);
    return dot(g / len, fracPos);
}

float PerlinGrad3D(float3 cell, float3 fracPos)
{
    float3 g = hash33(cell) * 2.0 - 1.0;
    float len = max(length(g), 1e-5);
    return dot(g / len, fracPos);
}

float PerlinNoise2D(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = quintic(f);

    float n00 = PerlinGrad2D(i + float2(0.0, 0.0), f - float2(0.0, 0.0));
    float n10 = PerlinGrad2D(i + float2(1.0, 0.0), f - float2(1.0, 0.0));
    float n01 = PerlinGrad2D(i + float2(0.0, 1.0), f - float2(0.0, 1.0));
    float n11 = PerlinGrad2D(i + float2(1.0, 1.0), f - float2(1.0, 1.0));

    return lerp(lerp(n00, n10, u.x), lerp(n01, n11, u.x), u.y);
}

float PerlinNoise3D(float3 p)
{
    float3 i = floor(p);
    float3 f = p - i;
    float3 u = quintic(f);

    float n000 = PerlinGrad3D(i + float3(0,0,0), f - float3(0,0,0));
    float n100 = PerlinGrad3D(i + float3(1,0,0), f - float3(1,0,0));
    float n010 = PerlinGrad3D(i + float3(0,1,0), f - float3(0,1,0));
    float n110 = PerlinGrad3D(i + float3(1,1,0), f - float3(1,1,0));
    float n001 = PerlinGrad3D(i + float3(0,0,1), f - float3(0,0,1));
    float n101 = PerlinGrad3D(i + float3(1,0,1), f - float3(1,0,1));
    float n011 = PerlinGrad3D(i + float3(0,1,1), f - float3(0,1,1));
    float n111 = PerlinGrad3D(i + float3(1,1,1), f - float3(1,1,1));

    float nx00 = lerp(n000, n100, u.x);
    float nx10 = lerp(n010, n110, u.x);
    float nx01 = lerp(n001, n101, u.x);
    float nx11 = lerp(n011, n111, u.x);
    return lerp(lerp(nx00, nx10, u.y), lerp(nx01, nx11, u.y), u.z);
}

float PerlinNoise1D(float p) { return PerlinNoise2D(float2(p, 0.0)); }
#endif
