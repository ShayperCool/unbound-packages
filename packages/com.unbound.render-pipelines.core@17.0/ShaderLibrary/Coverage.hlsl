// Clean-room alpha-to-coverage helpers for ShaderLibrary/Coverage.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_COVERAGE_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_COVERAGE_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float SharpenAlpha(float alpha, float alphaClipThreshold)
{
    float deriv = max(fwidth(alpha), 1e-4);
    return saturate((alpha - alphaClipThreshold) / deriv + 0.5);
}

uint ComputeSampleMaskFromCoverage(float coverage, uint sampleCount)
{
    uint covered = min((uint)round(saturate(coverage) * float(sampleCount)), sampleCount);
    return (covered >= 32u) ? 0xFFFFFFFFu : ((1u << covered) - 1u);
}

#endif
