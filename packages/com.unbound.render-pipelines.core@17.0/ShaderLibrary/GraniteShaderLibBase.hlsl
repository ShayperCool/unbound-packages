// Clean-room virtual texturing coordinate helpers for ShaderLibrary/GraniteShaderLibBase.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_GRANITESHADERLIBBASE_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_GRANITESHADERLIBBASE_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

struct VTResolveCoord
{
    float2 uv;
    float2 ddxUV;
    float2 ddyUV;
    float lodBias;
};

VTResolveCoord MakeVTResolveCoord(float2 uv, float2 dx, float2 dy, float bias)
{
    VTResolveCoord c;
    c.uv = uv;
    c.ddxUV = dx;
    c.ddyUV = dy;
    c.lodBias = bias;
    return c;
}

#endif
