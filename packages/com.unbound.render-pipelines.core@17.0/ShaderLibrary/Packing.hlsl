#ifndef UNBOUND_CORE_PACKING_INCLUDED
#define UNBOUND_CORE_PACKING_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float3 UnpackNormalRGBNoScale(float4 packedNormal)
{
    return packedNormal.rgb * 2.0 - 1.0;
}

float3 UnpackNormalRGB(float4 packedNormal, float scale = 1.0)
{
    float3 normal = packedNormal.rgb * 2.0 - 1.0;
    normal.xy *= scale;
    return normal;
}

float3 UnpackNormalAG(float4 packedNormal, float scale = 1.0)
{
    float3 normal;
    normal.xy = packedNormal.ag * 2.0 - 1.0;
    // Recover the authored hemisphere first. Strength changes only the
    // tangent-plane components, even for zero or negative strengths.
    // At the rim the FP32 sweep retained Z = 1e-16. A zero-strength
    // normal must still point forward after normalization.
    normal.z = sqrt(max(1.0 - saturate(dot(normal.xy, normal.xy)), 1e-32));
    normal.xy *= scale;
    return normal;
}

float3 UnpackNormalmapRGorAG(float4 packedNormal, float scale = 1.0)
{
    packedNormal.a *= packedNormal.r;
    return UnpackNormalAG(packedNormal, scale);
}

float3 UnpackNormal(float4 packedNormal)
{
    #if defined(UNITY_ASTC_NORMALMAP_ENCODING)
        return UnpackNormalAG(packedNormal, 1.0);
    #elif defined(UNITY_NO_DXT5nm)
        return UnpackNormalRGBNoScale(packedNormal);
    #else
        return UnpackNormalmapRGorAG(packedNormal, 1.0);
    #endif
}

float3 UnpackNormalScale(float4 packedNormal, float bumpScale)
{
    #if defined(UNITY_ASTC_NORMALMAP_ENCODING)
        return UnpackNormalAG(packedNormal, bumpScale);
    #elif defined(UNITY_NO_DXT5nm)
        return UnpackNormalRGB(packedNormal, bumpScale);
    #else
        return UnpackNormalmapRGorAG(packedNormal, bumpScale);
    #endif
}

// Octahedral unit-vector encoding (Cigolle et al. 2014) -> [-1, 1]^2
float2 PackNormalOctQuadEncode(float3 n)
{
    n /= (abs(n.x) + abs(n.y) + abs(n.z) + FLT_MIN);
    if (n.z < 0.0)
    {
        float2 wrapped = (1.0 - abs(n.yx)) * float2(n.x >= 0.0 ? 1.0 : -1.0, n.y >= 0.0 ? 1.0 : -1.0);
        n.xy = wrapped;
    }
    return n.xy;
}

float3 UnpackNormalOctQuadEncode(float2 f)
{
    float3 n = float3(f.x, f.y, 1.0 - abs(f.x) - abs(f.y));
    float t = max(-n.z, 0.0);
    n.x += n.x >= 0.0 ? -t : t;
    n.y += n.y >= 0.0 ? -t : t;
    return SafeNormalize(n);
}

// Rectangular octahedron layout. Rotate the L1 diamond into a square,
// then give each hemisphere one half of the signed horizontal axis.
// The equator belongs to the positive side in the 17.0 direction sweep.
float2 PackNormalOctRectEncode(float3 n)
{
    float2 p = n.xy / max(abs(n.x) + abs(n.y) + abs(n.z), FLT_MIN);
    float u = 0.5 * (1.0 + p.y - p.x);
    return float2(n.z < 0.0 ? -u : u, p.x + p.y);
}

float3 UnpackNormalOctRectEncode(float2 f)
{
    float x = 0.5 * (1.0 + f.y) - abs(f.x);
    float y = f.y - x;
    float z = 1.0 - abs(x) - abs(y);
    return SafeNormalize(float3(x, y, f.x < 0.0 ? -z : z));
}

float4 PackFloatToR8G8B8A8(float v)
{
    float4 enc = float4(1.0, 255.0, 65025.0, 16581375.0) * v;
    enc = frac(enc);
    enc -= enc.yzww * float4(1.0 / 255.0, 1.0 / 255.0, 1.0 / 255.0, 0.0);
    return enc;
}

float UnpackR8G8B8A8ToFloat(float4 rgba)
{
    return dot(rgba, float4(1.0, 1.0 / 255.0, 1.0 / 65025.0, 1.0 / 16581375.0));
}

float4 EncodeRGBM(float3 rgb, float maxRange = 6.0)
{
    rgb /= maxRange;
    float m = max(max(rgb.r, rgb.g), max(rgb.b, 1e-6));
    m = ceil(saturate(m) * 255.0) / 255.0;
    return float4(rgb / max(m, 1e-6), m);
}

float3 DecodeRGBM(float4 rgbm, float maxRange = 6.0)
{
    return rgbm.rgb * (rgbm.a * maxRange);
}

uint PackFloatToUInt(float src, uint offset, uint numBits)
{
    uint mask = (1u << numBits) - 1u;
    return (uint(round(saturate(src) * float(mask))) & mask) << offset;
}

float UnpackUIntToFloat(uint src, uint offset, uint numBits)
{
    uint mask = (1u << numBits) - 1u;
    return float((src >> offset) & mask) / float(mask);
}

float PackByte(float x) { return saturate(x); }
float UnpackByte(float x) { return x; }

// Unity terrain heightmap packing/unpacking:
// Vulkan / GLES store 16-bit heights as little-endian R8G8_UNorm (RG16): (r + g * 256) / 257.
// Metal / GLCore / D3D11 store 16-bit heights directly in R16_UNorm (height.r).
float UnpackHeightmap(float4 height)
{
    #if defined(SHADER_API_VULKAN) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3) || defined(UNITY_NO_RGBM)
    return (height.r + height.g * 256.0) / 257.0;
    #else
    return height.r;
    #endif
}

float4 PackHeightmap(float height)
{
    #if defined(SHADER_API_VULKAN) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3) || defined(UNITY_NO_RGBM)
    uint a = (uint)(65535.0 * saturate(height));
    return float4((a >> 0) & 0xFF, (a >> 8) & 0xFF, 0, 0) / 255.0;
    #else
    return float4(saturate(height), 0.0, 0.0, 0.0);
    #endif
}

#endif
