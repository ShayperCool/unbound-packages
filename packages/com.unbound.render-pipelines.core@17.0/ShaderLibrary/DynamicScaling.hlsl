// Clean-room dynamic resolution UV scaling helpers for ShaderLibrary/DynamicScaling.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_DYNAMICSCALING_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_DYNAMICSCALING_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

// Common.hlsl also includes this file in shaders without pipeline
// constants. Preserve the unit-viewport overloads there. The explicit
// clamping header replaces these aliases once camera globals exist.
#ifndef UNBOUND_CORE_SHADERLIBRARY_DYNAMICSCALINGCLAMPING_HLSL_INCLUDED
float2 UnboundClampUnitBilinear(float2 uv, float2 texelSize)
{
    float2 guard = 0.5 * texelSize;
    return clamp(uv, guard, 1.0 - guard);
}

float2 UnboundClampUnitBilinear(float2 uv)
{
    return saturate(uv);
}

#define ClampUVForBilinear UnboundClampUnitBilinear
#define ClampAndScaleUVForBilinear UnboundClampUnitBilinear
#define ClampAndScaleUVForPoint UnboundClampUnitBilinear
#define UNBOUND_CORE_UNIT_VIEWPORT_ALIASES
#endif

float2 DynamicScaleApplyScaleBias(float2 uv, float4 scaleBias)
{
    return uv * scaleBias.xy + scaleBias.zw;
}

float2 DynamicScaleRemoveScaleBias(float2 uv, float4 scaleBias)
{
    return (uv - scaleBias.zw) / max(scaleBias.xy, float2(1e-6, 1e-6));
}

float2 DynamicScalingApplyScaleBias(float2 uv, float4 scaleBias)
{
    return uv * scaleBias.xy + scaleBias.zw;
}

float2 DynamicScalingRemoveScaleBias(float2 uv, float4 scaleBias)
{
    return (uv - scaleBias.zw) / max(scaleBias.xy, float2(1e-6, 1e-6));
}

#ifndef DYNAMIC_SCALING_APPLY_SCALEBIAS
#define DYNAMIC_SCALING_APPLY_SCALEBIAS(uv) (uv)
#endif

#ifndef DYNAMIC_SCALING_REMOVE_SCALEBIAS
#define DYNAMIC_SCALING_REMOVE_SCALEBIAS(uv) (uv)
#endif

#endif
