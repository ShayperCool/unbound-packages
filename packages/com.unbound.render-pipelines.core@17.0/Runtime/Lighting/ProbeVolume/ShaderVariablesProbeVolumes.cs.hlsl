// Clean-room ShaderVariablesProbeVolumes constant buffer matching SPEC_V8_3D.md Section 2.1.4.
#ifndef UNBOUND_CORE_RUNTIME_LIGHTING_PROBEVOLUME_SHADERVARIABLESPROBEVOLUMES_CS_HLSL_INCLUDED
#define UNBOUND_CORE_RUNTIME_LIGHTING_PROBEVOLUME_SHADERVARIABLESPROBEVOLUMES_CS_HLSL_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

#define APV_LEAK_REDUCTION_MODE_NONE        0
#define APV_LEAK_REDUCTION_MODE_PERFORMANCE 1
#define APV_LEAK_REDUCTION_MODE_QUALITY     2

CBUFFER_START(ShaderVariablesProbeVolumes)
    float4 _Offset_LayerCount;
    float4 _MinLoadedCellInEntries_IndirectionEntryDim;
    float4 _MaxLoadedCellInEntries_RcpIndirectionEntryDim;
    float4 _PoolDim_MinBrickSize;
    float4 _RcpPoolDim_XY;
    float4 _MinEntryPos_Noise;
    uint4  _EntryCount_X_XY_LeakReduction;
    float4 _Biases_NormalizationClamp;
    float4 _FrameIndex_Weights;
    uint4  _ProbeVolumeLayerMask;
CBUFFER_END

#define _APVWorldOffset                (_Offset_LayerCount.xyz)
#define _APVLayerCount                 (_Offset_LayerCount.w)
#define _APVMinLoadedCellInEntries     (_MinLoadedCellInEntries_IndirectionEntryDim.xyz)
#define _APVIndirectionEntryDim        (_MinLoadedCellInEntries_IndirectionEntryDim.w)
#define _APVMaxLoadedCellInEntries     (_MaxLoadedCellInEntries_RcpIndirectionEntryDim.xyz)
#define _APVRcpIndirectionEntryDim     (_MaxLoadedCellInEntries_RcpIndirectionEntryDim.w)
#define _APVPoolDim                    (_PoolDim_MinBrickSize.xyz)
#define _APVMinBrickSize               (_PoolDim_MinBrickSize.w)
#define _APVRcpPoolDim                 (_RcpPoolDim_XY.xyz)
#define _APVRcpPoolDimXY               (_RcpPoolDim_XY.w)
#define _APVMinEntryPos                (_MinEntryPos_Noise.xyz)
#define _APVSamplingNoise              (_MinEntryPos_Noise.w)
#define _APVEntryCountX                (_EntryCount_X_XY_LeakReduction.x)
#define _APVEntryCountXY               (_EntryCount_X_XY_LeakReduction.y)
#define _APVLeakReductionMode          (_EntryCount_X_XY_LeakReduction.z)
#define _APVNormalBias                 (_Biases_NormalizationClamp.x)
#define _APVViewBias                   (_Biases_NormalizationClamp.y)
#define _APVMinValidDotProduct         (_Biases_NormalizationClamp.z)
#define _APVNormalizationClamp         (_Biases_NormalizationClamp.w)
#define _APVFrameIndex                 (_FrameIndex_Weights.x)
#define _APVWeight                     (_FrameIndex_Weights.y)
#define _APVSkyOcclusionWeight         (_FrameIndex_Weights.z)
#define _APVSkyShadingDirectionEnabled (_FrameIndex_Weights.w)

#endif
