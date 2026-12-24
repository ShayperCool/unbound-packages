// Clean-room debug visualization helpers for ShaderLibrary/Debug.hlsl.
#ifndef UNBOUND_CORE_SHADERLIBRARY_DEBUG_HLSL_INCLUDED
#define UNBOUND_CORE_SHADERLIBRARY_DEBUG_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SDF2D.hlsl"

#define DEBUG_COLORS_COUNT 16

static const float4 kDebugColorGradient[DEBUG_COLORS_COUNT] =
{
    float4(0.0, 0.0, 0.5, 1.0),
    float4(0.0, 0.0, 1.0, 1.0),
    float4(0.0, 0.35, 1.0, 1.0),
    float4(0.0, 0.7, 1.0, 1.0),
    float4(0.0, 1.0, 0.8, 1.0),
    float4(0.0, 1.0, 0.4, 1.0),
    float4(0.2, 1.0, 0.0, 1.0),
    float4(0.6, 1.0, 0.0, 1.0),
    float4(1.0, 1.0, 0.0, 1.0),
    float4(1.0, 0.8, 0.0, 1.0),
    float4(1.0, 0.6, 0.0, 1.0),
    float4(1.0, 0.4, 0.0, 1.0),
    float4(1.0, 0.2, 0.0, 1.0),
    float4(1.0, 0.0, 0.0, 1.0),
    float4(0.85, 0.0, 0.5, 1.0),
    float4(1.0, 1.0, 1.0, 1.0)
};

float3 GetDebugColor(int index)
{
    uint idx = (uint)(index < 0 ? -index : index) % (uint)DEBUG_COLORS_COUNT;
    return kDebugColorGradient[idx].rgb;
}

float3 OverlayHeatmap(float value, float minVal, float maxVal)
{
    float t = saturate((value - minVal) / max(maxVal - minVal, FLT_EPS));
    float scaled = t * (float)(DEBUG_COLORS_COUNT - 1);
    uint i0 = (uint)floor(scaled);
    uint i1 = min(i0 + 1u, (uint)(DEBUG_COLORS_COUNT - 1));
    return lerp(kDebugColorGradient[i0].rgb, kDebugColorGradient[i1].rgb, frac(scaled));
}

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreaming.hlsl"

#endif
