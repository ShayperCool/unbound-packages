// Clean-room virtual texture stack helpers for ShaderLibrary/TextureStack.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_TEXTURESTACK_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_TEXTURESTACK_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GraniteShaderLibBase.hlsl"

struct StackInfo
{
    float2 uv;
    float lod;
    float4 resolveOutput;
};

StackInfo PrepareVT(float2 uv, float2 dx, float2 dy)
{
    StackInfo info;
    info.uv = uv;
    float rho = max(length(dx), length(dy));
    info.lod = max(log2(max(rho, FLT_EPS)), 0.0);
    info.resolveOutput = float4(uv, info.lod, 1.0);
    return info;
}

#endif
