// Clean-room pseudo-random & noise helpers for ShaderLibrary/Random.hlsl.
// Includes Jimenez (2014) Interleaved Gradient Noise and Wang/Jenkins integer hashing.
#ifndef UNBOUND_CORE_SHADERLIBRARY_RANDOM_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_RANDOM_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

// Jenkins one-at-a-time 32-bit hash
uint Hash(uint s)
{
    s ^= 2747636419u;
    s *= 2654435769u;
    s ^= s >> 16u;
    s *= 2654435769u;
    s ^= s >> 16u;
    s *= 2654435769u;
    return s;
}

uint Hash(uint2 v) { return Hash(v.x ^ Hash(v.y)); }
uint Hash(uint3 v) { return Hash(v.x ^ Hash(v.y) ^ Hash(v.z)); }
uint Hash(uint4 v) { return Hash(v.x ^ Hash(v.y) ^ Hash(v.z) ^ Hash(v.w)); }

// Convert 32-bit hash bits to [0, 1) float via IEEE-754 mantissa
float ConstructFloat(uint m)
{
    const uint ieeeMantissa = 0x007FFFFFu;
    const uint ieeeOne      = 0x3F800000u;
    m &= ieeeMantissa;
    m |= ieeeOne;
    float f = asfloat(m);
    return f - 1.0;
}

float GenerateHashedRandomFloat(uint x)  { return ConstructFloat(Hash(x)); }
float GenerateHashedRandomFloat(uint2 v) { return ConstructFloat(Hash(v)); }
float GenerateHashedRandomFloat(uint3 v) { return ConstructFloat(Hash(v)); }
float GenerateHashedRandomFloat(uint4 v) { return ConstructFloat(Hash(v)); }

float GenerateHashedRandomFloat(int x)  { return ConstructFloat(Hash((uint)x)); }
float GenerateHashedRandomFloat(int2 v) { return ConstructFloat(Hash((uint2)v)); }
float GenerateHashedRandomFloat(int3 v) { return ConstructFloat(Hash((uint3)v)); }
float GenerateHashedRandomFloat(int4 v) { return ConstructFloat(Hash((uint4)v)); }

float GenerateHashedRandomFloat(float x)  { return ConstructFloat(Hash(asuint(x))); }
float GenerateHashedRandomFloat(float2 v) { return ConstructFloat(Hash(asuint(v))); }
float GenerateHashedRandomFloat(float3 v) { return ConstructFloat(Hash(asuint(v))); }
float GenerateHashedRandomFloat(float4 v) { return ConstructFloat(Hash(asuint(v))); }

// Jimenez (2014) Interleaved Gradient Noise
float InterleavedGradientNoise(float2 pixCoord, int frameCount)
{
    const float3 magic = float3(0.06711056, 0.00583715, 52.9829189);
    float2 frameMagicScale = float2(2.083, 4.867);
    pixCoord += (float)frameCount * frameMagicScale;
    return frac(magic.z * frac(dot(pixCoord, magic.xy)));
}

#endif
