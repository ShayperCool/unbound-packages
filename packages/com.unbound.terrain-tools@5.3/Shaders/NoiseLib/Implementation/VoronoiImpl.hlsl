#ifndef NOISE_VORONOI_IMPL_INC
#define NOISE_VORONOI_IMPL_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/NoiseCommon.hlsl"

float VoronoiNoise2D(float2 p)
{
    float2 n = floor(p);
    float2 f = p - n;
    float minDist = 8.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 g = float2((float)x, (float)y);
            float2 o = hash22(n + g);
            float2 r = g + o - f;
            minDist = min(minDist, dot(r, r));
        }
    }
    return sqrt(minDist) * 2.0 - 1.0;
}

float VoronoiNoise3D(float3 p)
{
    float3 n = floor(p);
    float3 f = p - n;
    float minDist = 8.0;
    for (int z = -1; z <= 1; z++)
    {
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                float3 g = float3((float)x, (float)y, (float)z);
                float3 o = hash33(n + g);
                float3 r = g + o - f;
                minDist = min(minDist, dot(r, r));
            }
        }
    }
    return sqrt(minDist) * 2.0 - 1.0;
}

float VoronoiNoise1D(float p) { return VoronoiNoise2D(float2(p, 0.0)); }
#endif
