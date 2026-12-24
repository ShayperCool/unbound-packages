// Clean-room APV scenario blending helpers for Runtime/Lighting/ProbeVolume/ProbeVolumeBlendStates.hlsl.
#ifndef UNBOUND_CORE_PROBEVOLUME_BLENDSTATES_HLSL_INCLUDED
#define UNBOUND_CORE_PROBEVOLUME_BLENDSTATES_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

float4 APVBlendSHL0L1(float4 stateA, float4 stateB, float factor)
{
    return lerp(stateA, stateB, saturate(factor));
}

float4 APVBlendSHL2(float4 stateA, float4 stateB, float factor)
{
    return lerp(stateA, stateB, saturate(factor));
}

#endif
