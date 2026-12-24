// Clean-room STP main include header.
#ifndef UNBOUND_CORE_STP_HLSL_INCLUDED
#define UNBOUND_CORE_STP_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/STP/StpCommon.hlsl"
#include "Packages/com.unity.render-pipelines.core/Runtime/STP/STP.cs.hlsl"

float4 StpCombineTemporalSample(float4 currentCol, float3 historyRgb, float3 boxMin, float3 boxMax, float blendAlpha)
{
    float3 clampedHistory = StpClampHistoryYCoCg(historyRgb, boxMin, boxMax);
    float3 resolved = lerp(clampedHistory, currentCol.rgb, clamp(blendAlpha, 0.05, 1.0));
    return float4(max(resolved, float3(0.0, 0.0, 0.0)), currentCol.a);
}

#endif
