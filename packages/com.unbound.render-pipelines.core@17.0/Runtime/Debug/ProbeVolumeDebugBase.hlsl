// Clean-room APV debug shader base definitions for Runtime/Debug/ProbeVolumeDebugBase.hlsl.
#ifndef UNBOUND_CORE_PROBEVOLUME_DEBUGBASE_HLSL_INCLUDED
#define UNBOUND_CORE_PROBEVOLUME_DEBUGBASE_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/Runtime/Lighting/ProbeVolume/ProbeReferenceVolume.Debug.cs.hlsl"

float4 _ProbeDebugParams; // (shadingMode, probeSize, exposureCompensation, maxSubdiv)
float4 _ProbeDebugPositionWS;

float3 APVSubdivisionDebugColor(uint subdiv)
{
    if (subdiv == 0u) return float3(1.0, 0.2, 0.2);
    if (subdiv == 1u) return float3(0.2, 0.9, 0.2);
    if (subdiv == 2u) return float3(0.2, 0.4, 1.0);
    if (subdiv == 3u) return float3(1.0, 0.9, 0.2);
    return float3(0.8, 0.3, 0.9);
}

#endif
