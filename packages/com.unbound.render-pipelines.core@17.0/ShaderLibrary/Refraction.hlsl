// Clean-room thin-sphere and box refraction ray models for ShaderLibrary/Refraction.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_REFRACTION_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_REFRACTION_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

struct RefractionModelResult
{
    float dist;
    float3 positionWS;
    float3 rayWS;
};

RefractionModelResult RefractionModelSphere(float3 V, float3 positionWS, float3 normalWS, float ior, float thickness)
{
    RefractionModelResult result;
    float3 R1 = refract(-V, normalWS, 1.0 / max(ior, 1e-3));
    float3 C = positionWS - normalWS * (thickness * 0.5);
    float NoR1 = dot(normalWS, R1);
    float dist = -NoR1 * thickness;
    float3 P1 = positionWS + R1 * dist;
    float3 N1 = SafeNormalize(C - P1);
    float3 R2 = refract(R1, N1, ior);
    result.dist = dist;
    result.positionWS = P1;
    result.rayWS = (dot(R2, R2) > 0.0) ? R2 : R1;
    return result;
}

RefractionModelResult RefractionModelBox(float3 V, float3 positionWS, float3 normalWS, float ior, float thickness)
{
    RefractionModelResult result;
    float3 R1 = refract(-V, normalWS, 1.0 / max(ior, 1e-3));
    float dist = thickness / max(dot(R1, -normalWS), 1e-4);
    result.dist = dist;
    result.positionWS = positionWS + R1 * dist;
    result.rayWS = -V;
    return result;
}

#endif
