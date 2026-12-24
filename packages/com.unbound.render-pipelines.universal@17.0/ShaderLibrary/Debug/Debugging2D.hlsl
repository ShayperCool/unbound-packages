// MIT License - Clean-room Unbound Universal RP 2D surface debug overrides.
#ifndef UNBOUND_URP_DEBUGGING_2D_INCLUDED
#define UNBOUND_URP_DEBUGGING_2D_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/DebuggingCommon.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/SurfaceData2D.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/InputData2D.hlsl"

bool CanDebugOverrideOutputColor(inout SurfaceData2D surfaceData, inout InputData2D inputData, inout half4 debugColor)
{
#if defined(DEBUG_DISPLAY)
    if (_DebugMaterialMode == DEBUGMATERIALMODE_ALBEDO)
    {
        debugColor = half4(surfaceData.albedo, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_ALPHA)
    {
        debugColor = half4(surfaceData.alpha.xxx, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_SPRITE_MASK)
    {
        debugColor = half4(surfaceData.mask.rgb, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_NORMAL_TANGENT_SPACE)
    {
        debugColor = half4(surfaceData.normalTS * 0.5h + 0.5h, 1.0h);
        return true;
    }
#endif
    return false;
}

#endif
