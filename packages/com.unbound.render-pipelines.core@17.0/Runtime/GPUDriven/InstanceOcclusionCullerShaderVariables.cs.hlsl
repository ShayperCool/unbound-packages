// Clean-room GPUDriven culler CBuffer for Runtime/GPUDriven/InstanceOcclusionCullerShaderVariables.cs.hlsl.
#ifndef UNBOUND_CORE_GPUDRIVEN_INSTANCEOCCLUSIONCULLERSHADERVARIABLES_CS_HLSL_INCLUDED
#define UNBOUND_CORE_GPUDRIVEN_INSTANCEOCCLUSIONCULLERSHADERVARIABLES_CS_HLSL_INCLUDED

CBUFFER_START(InstanceOcclusionCullerShaderVariables)
    uint _DrawInfoAllocIndex;
    uint _DrawInfoCount;
    uint _InstanceMultiplierShift;
    uint _OccluderMipLayoutSizeX;
    uint _OccluderMipLayoutSizeY;
    uint _OcclusionDebugOverlayEnabled;
    uint _Padding0;
    uint _Padding1;
CBUFFER_END

#endif
