// Clean-room STP shared shader constants and color/jitter helpers.
#ifndef UNBOUND_CORE_STP_COMMON_HLSL_INCLUDED
#define UNBOUND_CORE_STP_COMMON_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float3 StpRGBToYCoCg(float3 rgb)
{
    return float3(
         0.25 * rgb.r + 0.5 * rgb.g + 0.25 * rgb.b,
         0.5  * rgb.r               - 0.5  * rgb.b,
        -0.25 * rgb.r + 0.5 * rgb.g - 0.25 * rgb.b
    );
}

float3 StpYCoCgToRGB(float3 ycocg)
{
    return float3(
        ycocg.x + ycocg.y - ycocg.z,
        ycocg.x + ycocg.z,
        ycocg.x - ycocg.y - ycocg.z
    );
}

float3 StpClampHistoryYCoCg(float3 historyRgb, float3 boxMin, float3 boxMax)
{
    float3 clamped = clamp(StpRGBToYCoCg(historyRgb), boxMin, boxMax);
    return max(StpYCoCgToRGB(clamped), float3(0.0, 0.0, 0.0));
}

#endif
