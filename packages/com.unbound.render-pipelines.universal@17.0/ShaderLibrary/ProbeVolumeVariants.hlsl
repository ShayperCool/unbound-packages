// MIT License - Clean-room Unbound Universal RP Adaptive Probe Volume variant pragmas & helpers.
#ifndef UNBOUND_URP_PROBE_VOLUME_VARIANTS_INCLUDED
#define UNBOUND_URP_PROBE_VOLUME_VARIANTS_INCLUDED

#pragma multi_compile _ PROBE_VOLUMES_L1 PROBE_VOLUMES_L2

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"

#if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
    #define URP_PROBE_VOLUMES_ENABLED 1
#else
    #define URP_PROBE_VOLUMES_ENABLED 0
#endif

half3 EvaluateProbeVolumeOrSH(float3 positionWS, half3 normalWS, half3 viewDirectionWS, float2 positionSS)
{
#if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
    return SampleProbeVolumePixel(SampleSH(normalWS), positionWS, normalWS, viewDirectionWS, positionSS, GetMeshRenderingLayer());
#else
    return SampleSH(normalWS);
#endif
}

#endif
