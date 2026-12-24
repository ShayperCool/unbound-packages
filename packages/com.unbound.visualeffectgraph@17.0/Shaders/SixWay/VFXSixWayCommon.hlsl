#ifndef UNBOUND_VFX_SIX_WAY_COMMON_HLSL
#define UNBOUND_VFX_SIX_WAY_COMMON_HLSL

float3 ApplyLightMapContrast(float3 lightMap, float contrast)
{
    return saturate((lightMap - 0.5f) * contrast + 0.5f);
}

float3 RemapLightMaps(float3 lightMap, float2 fromRange, float2 toRange)
{
    float denom = max(fromRange.y - fromRange.x, 1e-5f);
    float3 t = saturate((lightMap - fromRange.x) / denom);
    return lerp(toRange.x, toRange.y, t);
}

float3 RemapLightMapsRangesFrom(float3 lightMap, float2 fromRange)
{
    return RemapLightMaps(lightMap, fromRange, float2(0.0f, 1.0f));
}

float3 RemapLightMapsRangesTo(float3 lightMap, float2 toRange)
{
    return lerp(toRange.x, toRange.y, saturate(lightMap));
}

float2 SixWaySwapUV(float2 uv, bool swap)
{
    return swap ? uv.yx : uv;
}

#endif // UNBOUND_VFX_SIX_WAY_COMMON_HLSL
