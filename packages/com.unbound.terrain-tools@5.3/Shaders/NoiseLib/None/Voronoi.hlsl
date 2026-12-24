#ifndef NOISE_NONE_VORONOI_INC
#define NOISE_NONE_VORONOI_INC
#include "Packages/com.unity.terrain-tools/Shaders/NoiseLib/Implementation/VoronoiImpl.hlsl"

float VoronoiNone(float p) { return VoronoiNoise1D(p); }
float VoronoiNone(float2 p) { return VoronoiNoise2D(p); }
float VoronoiNone(float3 p) { return VoronoiNoise3D(p); }
#endif
