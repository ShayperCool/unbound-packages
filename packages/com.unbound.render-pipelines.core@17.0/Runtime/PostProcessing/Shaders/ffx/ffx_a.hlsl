// Clean-room portable math/type helpers for Runtime/PostProcessing/Shaders/ffx/ffx_a.hlsl.
#ifndef UNBOUND_CORE_FFX_A_HLSL_INCLUDED
#define UNBOUND_CORE_FFX_A_HLSL_INCLUDED

#define AF1 float
#define AF2 float2
#define AF3 float3
#define AF4 float4
#define AU1 uint
#define AU2 uint2
#define AU3 uint3
#define AU4 uint4
#define AI1 int
#define AI2 int2
#define AI3 int3
#define AI4 int4

#define AF1_(x) ((float)(x))
#define AF2_(x) float2((float)(x), (float)(x))
#define AF3_(x) float3((float)(x), (float)(x), (float)(x))
#define AF4_(x) float4((float)(x), (float)(x), (float)(x), (float)(x))
#define AU1_(x) ((uint)(x))
#define AU2_(x) uint2((uint)(x), (uint)(x))
#define AU3_(x) uint3((uint)(x), (uint)(x), (uint)(x))
#define AU4_(x) uint4((uint)(x), (uint)(x), (uint)(x), (uint)(x))

AF1 ARcpF1(AF1 x) { return rcp(x); }
AF1 ASatF1(AF1 x) { return saturate(x); }
AF3 ASatF3(AF3 x) { return saturate(x); }
AF1 AMin3F1(AF1 x, AF1 y, AF1 z) { return min(x, min(y, z)); }
AF1 AMax3F1(AF1 x, AF1 y, AF1 z) { return max(x, max(y, z)); }
AF1 AMed3F1(AF1 x, AF1 y, AF1 z) { return max(min(x, y), min(max(x, y), z)); }
AF1 ALerpF1(AF1 a, AF1 b, AF1 t) { return lerp(a, b, t); }
AF3 ALerpF3(AF3 a, AF3 b, AF1 t) { return lerp(a, b, t); }

AU1 ABfe(AU1 src, AU1 off, AU1 bits) { return (src >> off) & ((1u << bits) - 1u); }
AU1 ABfiM(AU1 src, AU1 ins, AU1 mask) { return (ins & mask) | (src & ~mask); }

// 8x8 Z-order Morton curve swizzle for cache-friendly 64-thread compute tiles
AU2 ARmp8x8(AU1 a)
{
    return AU2(
        ABfiM(ABfe(a, 1u, 3u), a, 1u),
        ABfiM(ABfe(a, 3u, 3u), ABfe(a, 2u, 1u), 1u)
    );
}

#endif
