#ifndef NOISE_VALUE_IMPL_INC
#define NOISE_VALUE_IMPL_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/NoiseCommon.hlsl"

float ValueNoise2D(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = cubic(f);
    float a = hash(i + float2(0.0, 0.0));
    float b = hash(i + float2(1.0, 0.0));
    float c = hash(i + float2(0.0, 1.0));
    float d = hash(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y) * 2.0 - 1.0;
}

float ValueNoise3D(float3 p)
{
    float3 i = floor(p);
    float3 f = p - i;
    float3 u = cubic(f);
    float n000 = hash(i + float3(0,0,0));
    float n100 = hash(i + float3(1,0,0));
    float n010 = hash(i + float3(0,1,0));
    float n110 = hash(i + float3(1,1,0));
    float n001 = hash(i + float3(0,0,1));
    float n101 = hash(i + float3(1,0,1));
    float n011 = hash(i + float3(0,1,1));
    float n111 = hash(i + float3(1,1,1));
    float nx00 = lerp(n000, n100, u.x);
    float nx10 = lerp(n010, n110, u.x);
    float nx01 = lerp(n001, n101, u.x);
    float nx11 = lerp(n011, n111, u.x);
    return lerp(lerp(nx00, nx10, u.y), lerp(nx01, nx11, u.y), u.z) * 2.0 - 1.0;
}

float ValueNoise1D(float p) { return ValueNoise2D(float2(p, 0.0)); }
#endif
