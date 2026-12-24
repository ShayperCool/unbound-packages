// Clean-room APV debug visualization helper functions for Runtime/Debug/ProbeVolumeDebugFunctions.hlsl.
#ifndef UNBOUND_CORE_PROBEVOLUME_DEBUGFUNCTIONS_HLSL_INCLUDED
#define UNBOUND_CORE_PROBEVOLUME_DEBUGFUNCTIONS_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/Debug/ProbeVolumeDebugBase.hlsl"
#include "Packages/com.unity.render-pipelines.core/Runtime/Lighting/ProbeVolume/ProbeVolume.hlsl"

float3 EvaluateAPVDebugColor(float3 posWS, float3 normalWS, float3 viewDirWS, float2 posSS)
{
    float3 diffuseGI = float3(0.0, 0.0, 0.0);
    float4 probeOcc = float4(1.0, 1.0, 1.0, 1.0);
    EvaluateAdaptiveProbeVolume(posWS, normalWS, viewDirWS, posSS, 0xFFFFFFFFu, diffuseGI, probeOcc);
    int mode = (int)_ProbeDebugParams.x;
    if (mode == DEBUGPROBESHADINGMODE_PROBE_OCCLUSION)
        return probeOcc.rgb;
    if (mode == DEBUGPROBESHADINGMODE_VALIDITY)
        return float3(probeOcc.a, 1.0 - probeOcc.a, 0.0);
    return max(diffuseGI, float3(0.0, 0.0, 0.0));
}

#endif
