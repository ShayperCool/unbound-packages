#ifndef NOISE_FBM_BILLOW_INC
#define NOISE_FBM_BILLOW_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Implementation/BillowImpl.hlsl"

float BillowFbm(float2 p, float octaves, float amplitude, float frequency, float persistence, float lacunarity, float warpIterations, float warpStrength, float4 warpOffsets)
{
    float2 q = p;
    int wIters = (int)clamp(warpIterations, 0.0, 8.0);
    for (int w = 0; w < wIters; w++)
    {
        float wx = BillowNoise2D(q + warpOffsets.xy);
        float wy = BillowNoise2D(q + warpOffsets.zw);
        q += float2(wx, wy) * warpStrength;
    }

    float sum = 0.0;
    float amp = amplitude;
    float freq = frequency;
    int count = (int)clamp(ceil(octaves), 1.0, 16.0);
    for (int i = 0; i < count; i++)
    {
        float weight = saturate(octaves - (float)i);
        sum += BillowNoise2D(q * freq) * amp * weight;
        freq *= lacunarity;
        amp *= persistence;
    }
    return sum;
}

float BillowFbm(float3 p, float octaves, float amplitude, float frequency, float persistence, float lacunarity, float warpIterations, float warpStrength, float4 warpOffsets)
{
    float3 q = p;
    int wIters = (int)clamp(warpIterations, 0.0, 8.0);
    for (int w = 0; w < wIters; w++)
    {
        float wx = BillowNoise3D(q + warpOffsets.xyz);
        float wy = BillowNoise3D(q + warpOffsets.yzw);
        float wz = BillowNoise3D(q + warpOffsets.zwx);
        q += float3(wx, wy, wz) * warpStrength;
    }

    float sum = 0.0;
    float amp = amplitude;
    float freq = frequency;
    int count = (int)clamp(ceil(octaves), 1.0, 16.0);
    for (int i = 0; i < count; i++)
    {
        float weight = saturate(octaves - (float)i);
        sum += BillowNoise3D(q * freq) * amp * weight;
        freq *= lacunarity;
        amp *= persistence;
    }
    return sum;
}
#endif
