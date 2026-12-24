// Clean-room math helpers for spatial upsampling (Runtime/PostProcessing/Shaders/ffx_a.hlsl).
#ifndef UNBOUND_CORE_FFX_A_INCLUDED
#define UNBOUND_CORE_FFX_A_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

#define AF1 float
#define AF2 float2
#define AF3 float3
#define AF4 float4
#define AU1 uint
#define AU2 uint2
#define AU3 uint3
#define AU4 uint4

AF1 AF1_(AF1 a) { return a; }
AF2 AF2_(AF1 a) { return AF2(a, a); }
AF3 AF3_(AF1 a) { return AF3(a, a, a); }
AF4 AF4_(AF1 a) { return AF4(a, a, a, a); }

AF1 AMax3F1(AF1 x, AF1 y, AF1 z) { return max(x, max(y, z)); }
AF1 AMin3F1(AF1 x, AF1 y, AF1 z) { return min(x, min(y, z)); }
AF3 AMax3F3(AF3 x, AF3 y, AF3 z) { return max(x, max(y, z)); }
AF3 AMin3F3(AF3 x, AF3 y, AF3 z) { return min(x, min(y, z)); }
AF1 ASatF1(AF1 x) { return saturate(x); }
AF3 ASatF3(AF3 x) { return saturate(x); }
AF1 ARcpF1(AF1 x) { return rcp(x); }
AF1 ARsqF1(AF1 x) { return rsqrt(max(x, FLT_MIN)); }

#endif
