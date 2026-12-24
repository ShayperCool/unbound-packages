#ifndef NOISE_NONE_BILLOW_INC
#define NOISE_NONE_BILLOW_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Implementation/BillowImpl.hlsl"

float BillowNone(float p) { return BillowNoise1D(p); }
float BillowNone(float2 p) { return BillowNoise2D(p); }
float BillowNone(float3 p) { return BillowNoise3D(p); }
#endif
