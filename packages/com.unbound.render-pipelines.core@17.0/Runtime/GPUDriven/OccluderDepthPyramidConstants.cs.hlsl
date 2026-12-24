// Clean-room GPUDriven occluder depth pyramid CBuffer for OccluderDepthPyramidConstants.cs.hlsl.
#ifndef UNBOUND_CORE_GPUDRIVEN_OCCLUDERDEPTHPYRAMIDCONSTANTS_CS_HLSL_INCLUDED
#define UNBOUND_CORE_GPUDRIVEN_OCCLUDERDEPTHPYRAMIDCONSTANTS_CS_HLSL_INCLUDED

CBUFFER_START(OccluderDepthPyramidConstants)
    float4x4 _InvViewProjMatrix[6];
    float4 _SilhouettePlanes[6];
    uint4 _SrcOffset[6];
    uint4 _MipOffsetAndSize[12];
    uint _OccluderMipLayoutSizeX;
    uint _OccluderMipLayoutSizeY;
    uint _OccluderDepthPyramidPad0;
    uint _OccluderDepthPyramidPad1;
CBUFFER_END

#endif
