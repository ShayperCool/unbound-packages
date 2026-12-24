#ifndef NOISE_NONE_PERLIN_INC
#define NOISE_NONE_PERLIN_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Implementation/PerlinImpl.hlsl"

float PerlinNone(float p) { return PerlinNoise1D(p); }
float PerlinNone(float2 p) { return PerlinNoise2D(p); }
float PerlinNone(float3 p) { return PerlinNoise3D(p); }
#endif
