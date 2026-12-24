// MIT License - Clean-room Unbound Universal RP common debug view helpers.
#ifndef UNBOUND_URP_DEBUGGING_COMMON_INCLUDED
#define UNBOUND_URP_DEBUGGING_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/DebugViewEnums.cs.hlsl"

int _DebugMaterialMode;
int _DebugVertexAttributeMode;
int _DebugMaterialValidationMode;
int _DebugLightingMode;
int _DebugLightingFeatureFlags;
int _DebugFullScreenMode;
float _DebugValidateAlbedoMinLuminance;
float _DebugValidateAlbedoMaxLuminance;
float _DebugValidateAlbedoHueTolerance;
float _DebugValidateAlbedoSaturationTolerance;
half4 _DebugValidateAlbedoCompareColor;
float _DebugValidateMetallicMinValue;
float _DebugValidateMetallicMaxValue;
half4 _DebugValidationWarningColor;

half3 DebugHeatmapColor(half t)
{
    t = saturate(t);
    half r = saturate(t * 2.0h - 0.5h);
    half g = saturate(1.0h - abs(t - 0.5h) * 2.0h);
    half b = saturate(1.0h - t * 2.0h);
    return half3(r, g, b);
}

half4 ValidateDebugAlbedo(half3 albedo)
{
    half lum = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
    if (lum < (half)_DebugValidateAlbedoMinLuminance)
        return half4(0.0h, 0.0h, 1.0h, 1.0h);
    if (lum > (half)_DebugValidateAlbedoMaxLuminance)
        return half4(1.0h, 0.0h, 0.0h, 1.0h);
    return half4(0.0h, 1.0h, 0.0h, 1.0h);
}

half4 ValidateDebugMetallic(half metallic)
{
    if (metallic < (half)_DebugValidateMetallicMinValue)
        return half4(0.0h, 0.0h, 1.0h, 1.0h);
    if (metallic > (half)_DebugValidateMetallicMaxValue)
        return half4(1.0h, 0.0h, 0.0h, 1.0h);
    return half4(0.0h, 1.0h, 0.0h, 1.0h);
}

#endif
