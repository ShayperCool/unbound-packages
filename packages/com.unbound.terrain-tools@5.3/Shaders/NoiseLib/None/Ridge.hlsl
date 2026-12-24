#ifndef NOISE_NONE_RIDGE_INC
#define NOISE_NONE_RIDGE_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Implementation/RidgeImpl.hlsl"

float RidgeNone(float p) { return RidgeNoise1D(p); }
float RidgeNone(float2 p) { return RidgeNoise2D(p); }
float RidgeNone(float3 p) { return RidgeNoise3D(p); }
#endif
