// Clean-room surface-gradient bump mapping helpers (Mikkelsen 2020) for ShaderLibrary/NormalSurfaceGradient.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_NORMALSURFACEGRADIENT_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_NORMALSURFACEGRADIENT_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float3 SurfaceGradientFromTBN(float2 deriv, float3 vT, float3 vB)
{
    return deriv.x * vT + deriv.y * vB;
}

float3 SurfaceGradientFromPerturbedNormal(float3 nrmVertexNormal, float3 v)
{
    float k = dot(nrmVertexNormal, v);
    return (k * nrmVertexNormal - v) / max(abs(k), 1e-4);
}

float3 SurfaceGradientResolveNormal(float3 nrmVertexNormal, float3 surfgrad)
{
    return SafeNormalize(nrmVertexNormal - surfgrad);
}

#endif
