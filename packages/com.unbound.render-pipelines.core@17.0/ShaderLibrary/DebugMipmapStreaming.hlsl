// Clean-room mipmap streaming debug visualization helpers for ShaderLibrary/DebugMipmapStreaming.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_DEBUGMIPMAPSTREAMING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_DEBUGMIPMAPSTREAMING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Debug.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"

// 3x5 bitmask font for decimal digits 0..9 (15 bits, row-major top-to-bottom).
static const uint kDebugDigitFont3x5[10] =
{
    0x7B6Fu, // 0
    0x2492u, // 1
    0x73E7u, // 2
    0x73CFu, // 3
    0x5BC9u, // 4
    0x79CFu, // 5
    0x79EFu, // 6
    0x7249u, // 7
    0x7BEFu, // 8
    0x7BCFu  // 9
};

float _SampleDebugDigit(uint digit, float2 uv)
{
    if (uv.x < 0.0 || uv.x >= 1.0 || uv.y < 0.0 || uv.y >= 1.0)
        return 0.0;
    uint x = min((uint)floor(uv.x * 3.0), 2u);
    uint y = min((uint)floor((1.0 - uv.y) * 5.0), 4u);
    uint bit = 14u - (y * 3u + x);
    return ((kDebugDigitFont3x5[digit % 10u] >> bit) & 1u) != 0u ? 1.0 : 0.0;
}

float SampleDebugFontNumber2Digits(int number, float2 uv)
{
    uint val = (uint)clamp(abs(number), 0, 99);
    uint tens = val / 10u;
    uint ones = val % 10u;
    float2 cellUV = frac(uv);
    if (cellUV.x < 0.5)
        return _SampleDebugDigit(tens, float2(cellUV.x * 2.0, cellUV.y));
    return _SampleDebugDigit(ones, float2((cellUV.x - 0.5) * 2.0, cellUV.y));
}

float SampleDebugFontNumber2Digits(float number, float2 uv)
{
    return SampleDebugFontNumber2Digits((int)round(number), uv);
}

void SampleDebugFontNumber2Digits(int number, uint2 unCoord, float3 fontColor, inout float3 color)
{
    float2 uv = frac(float2(unCoord) / float2(16.0, 16.0));
    float mask = SampleDebugFontNumber2Digits(number, uv);
    color = lerp(color, fontColor, mask);
}

void SampleDebugFontNumber2Digits(uint number, uint2 unCoord, float3 fontColor, inout float3 color)
{
    SampleDebugFontNumber2Digits((int)number, unCoord, fontColor, color);
}

float SampleDebugFontNumber2Digits(uint number, uint2 unCoord)
{
    return SampleDebugFontNumber2Digits((int)number, frac(float2(unCoord) / float2(16.0, 16.0)));
}

float4 GetDebugMipCountColor(float mipCount, float4 mipInfo)
{
    float normalized = saturate(mipCount / max(mipInfo.x, 12.0));
    return float4(OverlayHeatmap(normalized, 0.0, 1.0), 1.0);
}

float4 GetDebugMipCountColor(float mipCount)
{
    return GetDebugMipCountColor(mipCount, float4(12.0, 0.0, 0.0, 0.0));
}

float4 GetDebugMipCountHatchingColor(float mipCount, float2 uv, float4 mipInfo)
{
    float4 baseCol = GetDebugMipCountColor(mipCount, mipInfo);
    float stripe = step(0.5, frac((uv.x + uv.y) * 8.0));
    return lerp(baseCol, baseCol * 0.5, stripe * 0.35);
}

float4 GetDebugMipCountHatchingColor(float mipCount, float2 uv)
{
    return GetDebugMipCountHatchingColor(mipCount, uv, float4(12.0, 0.0, 0.0, 0.0));
}

float4 GetDebugMipColorIncludingMipReduction(float3 baseColor, float4 mipInfo, float2 uv)
{
    float reduction = max(mipInfo.y - mipInfo.z, 0.0);
    float4 heat = GetDebugMipCountColor(reduction, float4(8.0, 0.0, 0.0, 0.0));
    return float4(lerp(baseColor, heat.rgb, 0.65), 1.0);
}

float4 GetDebugMipColorIncludingMipReduction(float4 mipInfo, float2 uv)
{
    return GetDebugMipColorIncludingMipReduction(float3(0.5, 0.5, 0.5), mipInfo, uv);
}

float4 GetDebugStreamingMipColor(float3 baseColor, float4 mipInfo, float2 uv)
{
    float delta = saturate((mipInfo.x - mipInfo.y) / 8.0);
    float3 col = lerp(float3(0.0, 0.8, 0.2), float3(0.95, 0.15, 0.05), delta);
    return float4(lerp(baseColor, col, 0.6), 1.0);
}

float4 GetDebugStreamingMipColor(float4 mipInfo, float2 uv)
{
    return GetDebugStreamingMipColor(float3(0.5, 0.5, 0.5), mipInfo, uv);
}

#endif
