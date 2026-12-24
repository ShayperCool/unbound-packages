#ifndef NOISE_NONE_VALUE_INC
#define NOISE_NONE_VALUE_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Implementation/ValueImpl.hlsl"

float ValueNone(float p) { return ValueNoise1D(p); }
float ValueNone(float2 p) { return ValueNoise2D(p); }
float ValueNone(float3 p) { return ValueNoise3D(p); }
#endif
