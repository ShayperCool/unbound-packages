#ifndef NOISE_STRATA_RIDGE_INC
#define NOISE_STRATA_RIDGE_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Fbm/Ridge.hlsl"

float RidgeStrata(float2 p, float octaves, float amplitude, float frequency, float persistence, float lacunarity, float warpIterations, float warpStrength, float4 warpOffsets, float strataOffset, float strataScale)
{
    float v = RidgeFbm(p, octaves, amplitude, frequency, persistence, lacunarity, warpIterations, warpStrength, warpOffsets);
    float s = max(strataScale, 1e-4);
    float stepped = floor((v + strataOffset) * s) / s;
    return lerp(v, stepped, 0.5);
}

float RidgeStrata(float3 p, float octaves, float amplitude, float frequency, float persistence, float lacunarity, float warpIterations, float warpStrength, float4 warpOffsets, float strataOffset, float strataScale)
{
    float v = RidgeFbm(p, octaves, amplitude, frequency, persistence, lacunarity, warpIterations, warpStrength, warpOffsets);
    float s = max(strataScale, 1e-4);
    float stepped = floor((v + strataOffset) * s) / s;
    return lerp(v, stepped, 0.5);
}
#endif
