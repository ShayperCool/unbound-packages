#ifndef NOISE_RIDGE_IMPL_INC
#define NOISE_RIDGE_IMPL_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Implementation/PerlinImpl.hlsl"

float RidgeNoise1D(float p) { float n = 1.0 - abs(PerlinNoise1D(p)); return n * n * 2.0 - 1.0; }
float RidgeNoise2D(float2 p) { float n = 1.0 - abs(PerlinNoise2D(p)); return n * n * 2.0 - 1.0; }
float RidgeNoise3D(float3 p) { float n = 1.0 - abs(PerlinNoise3D(p)); return n * n * 2.0 - 1.0; }
#endif
