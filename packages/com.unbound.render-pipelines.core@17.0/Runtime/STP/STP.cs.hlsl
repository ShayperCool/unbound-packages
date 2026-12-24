// Clean-room STP generated-equivalent constant definitions for Runtime/STP/STP.cs.hlsl.
#ifndef UNBOUND_CORE_STP_CS_HLSL_INCLUDED
#define UNBOUND_CORE_STP_CS_HLSL_INCLUDED

#define STP_DEBUG_VIEW_CLIPPED_INPUT_COLOR 0
#define STP_DEBUG_VIEW_LOG_INPUT_LUMA      1
#define STP_DEBUG_VIEW_DILATED_MOTION      2
#define STP_DEBUG_VIEW_TEMPORAL_CONVERGENCE 3

CBUFFER_START(StpConstantBufferData)
    float4 _StpConstantSizeParams;
    float4 _StpConstantJitterParams;
CBUFFER_END

#endif
