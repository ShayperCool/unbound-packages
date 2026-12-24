#ifndef UNBOUND_RR_MATH_HLSL
#define UNBOUND_RR_MATH_HLSL

#define RR_BVH_LEAF_FLAG 0x80000000u
#define RR_INVALID_ID 0xFFFFFFFFu

uint RRExpandBits(uint v)
{
    v = (v * 0x00010001u) & 0xFF0000FFu;
    v = (v * 0x00000101u) & 0x0F00F00Fu;
    v = (v * 0x00000011u) & 0xC30C30C3u;
    v = (v * 0x00000005u) & 0x49249249u;
    return v;
}

uint RRComputeMorton3D(float3 p)
{
    float3 clamped = clamp(p * 1024.0f, 0.0f, 1023.0f);
    uint xx = RRExpandBits((uint)clamped.x);
    uint yy = RRExpandBits((uint)clamped.y);
    uint zz = RRExpandBits((uint)clamped.z);
    return (xx << 2u) | (yy << 1u) | zz;
}

float3 RRSafeInvDir(float3 d)
{
    float ix = abs(d.x) > 1e-12f ? (1.0f / d.x) : (d.x >= 0.0f ? 1e12f : -1e12f);
    float iy = abs(d.y) > 1e-12f ? (1.0f / d.y) : (d.y >= 0.0f ? 1e12f : -1e12f);
    float iz = abs(d.z) > 1e-12f ? (1.0f / d.z) : (d.z >= 0.0f ? 1e12f : -1e12f);
    return float3(ix, iy, iz);
}

bool RRIsNanFloat(float x)
{
    return (asuint(x) & 0x7FFFFFFFu) > 0x7F800000u;
}

bool RRIsNanFloat3(float3 v)
{
    return RRIsNanFloat(v.x) || RRIsNanFloat(v.y) || RRIsNanFloat(v.z);
}

#endif
