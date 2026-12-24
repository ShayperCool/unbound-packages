#ifndef UNBOUND_VFX_COMMON_COMPUTE_HLSL
#define UNBOUND_VFX_COMMON_COMPUTE_HLSL

#ifndef NB_THREADS_PER_GROUP
    #define NB_THREADS_PER_GROUP 64
#endif

uint dispatchWidth;
uint4 instancingConstants;
uint4 instancingBufferOffsets;
float4 cameraXRSettings;

uint VFXGetComputeThreadId(uint3 groupId, uint3 groupThreadId)
{
    uint flatGroup = groupId.x + groupId.y * max(dispatchWidth, 1u);
    return flatGroup * NB_THREADS_PER_GROUP + groupThreadId.x;
}

#endif // UNBOUND_VFX_COMMON_COMPUTE_HLSL
