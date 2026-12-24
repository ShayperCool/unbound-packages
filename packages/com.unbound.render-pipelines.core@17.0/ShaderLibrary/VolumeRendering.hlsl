// Clean-room volumetric scattering & transmittance helpers for ShaderLibrary/VolumeRendering.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_VOLUMERENDERING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_VOLUMERENDERING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float HenyeyGreensteinPhaseFunction(float g, float cosTheta)
{
    float g2 = g * g;
    float denom = max(1.0 + g2 - 2.0 * g * cosTheta, FLT_EPS);
    return (1.0 - g2) / (FOUR_PI * denom * sqrt(denom));
}

float TransmittanceFromOpticalDepth(float opticalDepth)
{
    return exp(-max(opticalDepth, 0.0));
}

float3 IntegrateScatteringStep(float3 inScatter, float extinction, float stepLength, out float transmittance)
{
    transmittance = exp(-max(extinction, 0.0) * max(stepLength, 0.0));
    float3 integ = (inScatter - inScatter * transmittance) / max(extinction, 1e-5);
    return (extinction > 1e-5) ? integ : (inScatter * stepLength);
}

#endif
