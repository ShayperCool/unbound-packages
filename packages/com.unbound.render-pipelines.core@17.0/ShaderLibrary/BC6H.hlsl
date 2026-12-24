// Clean-room BC6H HDR half-float quantization helpers for ShaderLibrary/BC6H.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_BC6H_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_BC6H_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

uint3 QuantizeBC6HEndpoint(float3 color, uint bits)
{
    uint maxVal = (1u << bits) - 1u;
    float3 scaled = saturate(color / max(HALF_MAX, 1.0)) * float(maxVal);
    return uint3(round(scaled));
}

float3 UnquantizeBC6HEndpoint(uint3 q, uint bits)
{
    uint maxVal = (1u << bits) - 1u;
    return (float3(q) / float(maxVal)) * HALF_MAX;
}

#endif
