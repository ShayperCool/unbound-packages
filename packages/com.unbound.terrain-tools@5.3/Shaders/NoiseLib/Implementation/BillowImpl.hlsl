#ifndef NOISE_BILLOW_IMPL_INC
#define NOISE_BILLOW_IMPL_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Implementation/PerlinImpl.hlsl"

float BillowNoise1D(float p) { return abs(PerlinNoise1D(p)) * 2.0 - 1.0; }
float BillowNoise2D(float2 p) { return abs(PerlinNoise2D(p)) * 2.0 - 1.0; }
float BillowNoise3D(float3 p) { return abs(PerlinNoise3D(p)) * 2.0 - 1.0; }
#endif
