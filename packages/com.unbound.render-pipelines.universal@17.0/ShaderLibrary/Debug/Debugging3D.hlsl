// MIT License - Clean-room Unbound Universal RP 3D surface debug overrides.
#ifndef UNBOUND_URP_DEBUGGING_3D_INCLUDED
#define UNBOUND_URP_DEBUGGING_3D_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/DebuggingCommon.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Input.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceData.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl"

bool CalculateDebugMaterialColor3D(InputData inputData, SurfaceData surfaceData, out half4 debugColor)
{
    debugColor = half4(0.0h, 0.0h, 0.0h, 1.0h);
    if (_DebugMaterialMode == DEBUGMATERIALMODE_ALBEDO)
    {
        debugColor = half4(surfaceData.albedo, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_SPECULAR)
    {
        debugColor = half4(surfaceData.specular, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_ALPHA)
    {
        debugColor = half4(surfaceData.alpha.xxx, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_SMOOTHNESS)
    {
        debugColor = half4(surfaceData.smoothness.xxx, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_AMBIENT_OCCLUSION)
    {
        debugColor = half4(surfaceData.occlusion.xxx, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_EMISSION)
    {
        debugColor = half4(surfaceData.emission, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_NORMAL_WORLD_SPACE)
    {
        debugColor = half4((half3)inputData.normalWS * 0.5h + 0.5h, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_NORMAL_TANGENT_SPACE)
    {
        debugColor = half4(surfaceData.normalTS * 0.5h + 0.5h, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_METALLIC)
    {
        debugColor = half4(surfaceData.metallic.xxx, 1.0h);
        return true;
    }
    return false;
}

bool CanDebugOverrideOutputColor(inout InputData inputData, inout SurfaceData surfaceData, inout BRDFData brdfData, inout half4 debugColor)
{
#if defined(DEBUG_DISPLAY)
    if (CalculateDebugMaterialColor3D(inputData, surfaceData, debugColor))
        return true;
    if (_DebugMaterialValidationMode == DEBUGMATERIALVALIDATIONMODE_ALBEDO)
    {
        debugColor = ValidateDebugAlbedo(surfaceData.albedo);
        return true;
    }
    if (_DebugMaterialValidationMode == DEBUGMATERIALVALIDATIONMODE_METALLIC)
    {
        debugColor = ValidateDebugMetallic(surfaceData.metallic);
        return true;
    }
#endif
    return false;
}

#endif
