#ifndef NOISE_STRATA_PERLIN_INC
#define NOISE_STRATA_PERLIN_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Fbm/Perlin.hlsl"

float PerlinStrata(float2 p, float octaves, float amplitude, float frequency, float persistence, float lacunarity, float warpIterations, float warpStrength, float4 warpOffsets, float strataOffset, float strataScale)
{
    float v = PerlinFbm(p, octaves, amplitude, frequency, persistence, lacunarity, warpIterations, warpStrength, warpOffsets);
    float s = max(strataScale, 1e-4);
    float stepped = floor((v + strataOffset) * s) / s;
    return lerp(v, stepped, 0.5);
}

float PerlinStrata(float3 p, float octaves, float amplitude, float frequency, float persistence, float lacunarity, float warpIterations, float warpStrength, float4 warpOffsets, float strataOffset, float strataScale)
{
    float v = PerlinFbm(p, octaves, amplitude, frequency, persistence, lacunarity, warpIterations, warpStrength, warpOffsets);
    float s = max(strataScale, 1e-4);
    float stepped = floor((v + strataOffset) * s) / s;
    return lerp(v, stepped, 0.5);
}
#endif
