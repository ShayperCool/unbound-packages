// Clean-room occlusion culling shared constants and helpers for Runtime/GPUDriven/OcclusionCullingCommon.hlsl.
#ifndef UNBOUND_CORE_GPUDRIVEN_OCCLUSIONCULLINGCOMMON_HLSL_INCLUDED
#define UNBOUND_CORE_GPUDRIVEN_OCCLUSIONCULLINGCOMMON_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/Runtime/GPUDriven/OcclusionTestCommon.hlsl"

#define OCCLUSION_MAX_SUBVIEWS 6u
#define OCCLUSION_MAX_PYRAMID_MIPS 12u

float ComputeConservativeDepth2x2(float d00, float d10, float d01, float d11)
{
    return min(min(d00, d10), min(d01, d11));
}

#endif
