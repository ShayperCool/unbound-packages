// MIT License - Clean-room Unbound Universal RP fullscreen debug view overlays.
#ifndef UNBOUND_URP_DEBUGGING_FULLSCREEN_INCLUDED
#define UNBOUND_URP_DEBUGGING_FULLSCREEN_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/DebuggingCommon.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"

bool CanDebugOverrideFullscreenColor(half4 sceneColor, float2 uv, out half4 debugColor)
{
    debugColor = sceneColor;
#if defined(DEBUG_DISPLAY)
    if (_DebugFullScreenMode == DEBUGFULLSCREENMODE_DEPTH)
    {
        float rawDepth = SampleSceneDepth(uv);
        float lin01 = Linear01Depth(rawDepth, _ZBufferParams);
        debugColor = half4((half3)lin01.xxx, 1.0h);
        return true;
    }
    if (_DebugMaterialMode == DEBUGMATERIALMODE_AMBIENT_OCCLUSION)
    {
        half ao = SampleAmbientOcclusion(uv);
        debugColor = half4(ao.xxx, 1.0h);
        return true;
    }
#endif
    return false;
}

#endif
