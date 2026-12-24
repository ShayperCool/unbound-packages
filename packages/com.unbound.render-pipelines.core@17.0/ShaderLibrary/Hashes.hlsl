// Clean-room deterministic integer & legacy procedural hash helpers for ShaderLibrary/Hashes.hlsl.
// Follows SPEC_V8_2D.md Section 2.2 (32-bit wrap-around integer hash with round() quantization
// and 24-bit normalization by 1 / 0x00ffffff).
#ifndef UNBOUND_CORE_SHADERLIBRARY_HASHES_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_HASHES_HLSL_INCLUDED

// --- Deterministic 2D -> 1D Integer Hash ---
uint Hash_Tchou_2_1_u(uint2 v)
{
    v.y ^= 1103515245u;
    v.x += v.y;
    v.x *= v.y;
    v.x ^= v.x >> 5u;
    v.x *= 0x27d4eb2du;
    return v.x;
}

void Hash_Tchou_2_1_float(float2 p, out float o)
{
    uint2 v = (uint2)(int2)round(p);
    uint h = Hash_Tchou_2_1_u(v);
    o = float(h >> 8u) * (1.0 / 16777215.0);
}

void Hash_Tchou_2_1_half(half2 p, out half o)
{
    float fo;
    Hash_Tchou_2_1_float((float2)p, fo);
    o = (half)fo;
}

// --- Deterministic 2D -> 2D Integer Hash ---
uint2 Hash_Tchou_2_2_u(uint2 v)
{
    v.y ^= 1103515245u;
    v.x += v.y;
    v.x *= v.y;
    v.x ^= v.x >> 5u;
    v.x *= 0x27d4eb2du;
    v.y ^= v.x << 3u;
    return v;
}

void Hash_Tchou_2_2_float(float2 p, out float2 o)
{
    uint2 v = (uint2)(int2)round(p);
    uint2 h = Hash_Tchou_2_2_u(v);
    o = float2(h.x >> 8u, h.y >> 8u) * (1.0 / 16777215.0);
}

void Hash_Tchou_2_2_half(half2 p, out half2 o)
{
    float2 fo;
    Hash_Tchou_2_2_float((float2)p, fo);
    o = (half2)fo;
}

// --- Deterministic 2D -> 3D Integer Hash ---
uint3 Hash_Tchou_2_3_u(uint2 v)
{
    uint2 h2 = Hash_Tchou_2_2_u(v);
    uint z = (h2.x ^ h2.y) * 0x27d4eb2du;
    z ^= z >> 5u;
    return uint3(h2.x, h2.y, z);
}

void Hash_Tchou_2_3_float(float2 p, out float3 o)
{
    uint2 v = (uint2)(int2)round(p);
    uint3 h = Hash_Tchou_2_3_u(v);
    o = float3(h.x >> 8u, h.y >> 8u, h.z >> 8u) * (1.0 / 16777215.0);
}

void Hash_Tchou_2_3_half(half2 p, out half3 o)
{
    float3 fo;
    Hash_Tchou_2_3_float((float2)p, fo);
    o = (half3)fo;
}

// --- Deterministic 3D -> 1D / 2D / 3D Integer Hashes ---
uint Hash_Tchou_3_1_u(uint3 v)
{
    v.y ^= 1103515245u;
    v.z ^= 0x9e3779b9u;
    v.x += v.y;
    v.x *= v.y;
    v.x ^= v.x >> 5u;
    v.x += v.z;
    v.x *= 0x27d4eb2du;
    v.x ^= v.x >> 5u;
    return v.x;
}

void Hash_Tchou_3_1_float(float3 p, out float o)
{
    uint3 v = (uint3)(int3)round(p);
    uint h = Hash_Tchou_3_1_u(v);
    o = float(h >> 8u) * (1.0 / 16777215.0);
}

void Hash_Tchou_3_1_half(half3 p, out half o)
{
    float fo;
    Hash_Tchou_3_1_float((float3)p, fo);
    o = (half)fo;
}

uint3 Hash_Tchou_3_3_u(uint3 v)
{
    v.y ^= 1103515245u;
    v.z ^= 0x9e3779b9u;
    v.x += v.y;
    v.x *= v.y;
    v.x ^= v.x >> 5u;
    v.x += v.z;
    v.x *= 0x27d4eb2du;
    v.y ^= v.x << 3u;
    v.z ^= (v.x >> 3u) ^ (v.y << 5u);
    v.z *= 0x27d4eb2du;
    return v;
}

void Hash_Tchou_3_3_float(float3 p, out float3 o)
{
    uint3 v = (uint3)(int3)round(p);
    uint3 h = Hash_Tchou_3_3_u(v);
    o = float3(h.x >> 8u, h.y >> 8u, h.z >> 8u) * (1.0 / 16777215.0);
}

void Hash_Tchou_3_3_half(half3 p, out half3 o)
{
    float3 fo;
    Hash_Tchou_3_3_float((float3)p, fo);
    o = (half3)fo;
}

// --- LegacyMod 2D -> 1D Permutation Hash (GradientNoise LegacyMod) ---
void Hash_LegacyMod_2_1_float(float2 p, out float o)
{
    p = fmod(p, 289.0);
    float x = fmod((34.0 * p.x + 1.0) * p.x, 289.0) + p.y;
    x = fmod((34.0 * x + 1.0) * x, 289.0);
    o = frac(x / 41.0) * 2.0 - 1.0;
}

void Hash_LegacyMod_2_1_half(half2 p, out half o)
{
    float fo;
    Hash_LegacyMod_2_1_float((float2)p, fo);
    o = (half)fo;
}

// --- LegacySine 2D -> 1D Hash (SimpleNoise LegacySine) ---
void Hash_LegacySine_2_1_float(float2 p, out float o)
{
    o = frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
}

void Hash_LegacySine_2_1_half(half2 p, out half o)
{
    float fo;
    Hash_LegacySine_2_1_float((float2)p, fo);
    o = (half)fo;
}

// --- LegacySine 2D -> 2D Hash (Voronoi LegacySine - no extra scalar multiplier) ---
void Hash_LegacySine_2_2_float(float2 p, out float2 o)
{
    float2x2 m = float2x2(15.27, 47.63, 99.41, 89.98);
    o = frac(sin(mul(p, m)));
}

void Hash_LegacySine_2_2_half(half2 p, out half2 o)
{
    float2 fo;
    Hash_LegacySine_2_2_float((float2)p, fo);
    o = (half2)fo;
}

#endif
