// Clean-room UV clamping helpers for ShaderLibrary/DynamicScalingClamping.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_DYNAMICSCALINGCLAMPING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_DYNAMICSCALINGCLAMPING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

#ifdef UNBOUND_CORE_UNIT_VIEWPORT_ALIASES
#undef ClampUVForBilinear
#undef ClampAndScaleUVForBilinear
#undef ClampAndScaleUVForPoint
#undef UNBOUND_CORE_UNIT_VIEWPORT_ALIASES
#endif

// Sampling can extend beyond the lower edge: the texture sampler
// handles that boundary. The upper edge may lie inside a larger RT.
// Already-scaled coordinates use a texel in allocation space.
float2 ClampUVForBilinear(float2 UV, float2 texelSize)
{
    return min(UV, _RTHandleScale.xy - 0.5 * texelSize);
}

// For viewport UVs, clamp in viewport space before scaling to the RT.
float2 ClampAndScaleUVForBilinear(float2 UV, float2 texelSize)
{
    return min(UV, 1.0 - 0.5 * texelSize) * _RTHandleScale.xy;
}

float2 ClampAndScaleUVForBilinear(float2 UV)
{
    return ClampAndScaleUVForBilinear(UV, _ScreenSize.zw);
}

float2 ClampAndScaleUVForPoint(float2 UV)
{
    return min(UV, 1.0) * _RTHandleScale.xy;
}

#endif
