#pragma kernel MainRayGenShader
#pragma kernel ComputeIndirectDispatchDims

#include "../Bindings.hlsl"

StructuredBuffer<uint> g_dispatch_dimensions;
RWStructuredBuffer<uint> g_dispatch_dims_in_workgroups;
uint3 g_dispatch_thread_count;
uint g_is_indirect_dispatch;

[numthreads(UNIFIED_RT_GROUP_SIZE_X, UNIFIED_RT_GROUP_SIZE_Y, UNIFIED_RT_GROUP_SIZE_Z)]
void MainRayGenShader(uint3 dispatchThreadID : SV_DispatchThreadID, uint groupIndex : SV_GroupIndex)
{
    uint3 threadDims = (g_is_indirect_dispatch != 0u)
        ? uint3(g_dispatch_dimensions[0], g_dispatch_dimensions[1], g_dispatch_dimensions[2])
        : g_dispatch_thread_count;

    if (dispatchThreadID.x >= threadDims.x ||
        dispatchThreadID.y >= threadDims.y ||
        dispatchThreadID.z >= threadDims.z)
        return;

    UnifiedRT::DispatchInfo info;
    info.dispatchThreadID = dispatchThreadID;
    info.localThreadIndex = groupIndex;
    info.dispatchDimensionsInThreads = threadDims;
    info.globalThreadIndex =
        dispatchThreadID.x +
        dispatchThreadID.y * threadDims.x +
        dispatchThreadID.z * threadDims.x * threadDims.y;

    RayGenExecute(info);
}

[numthreads(1, 1, 1)]
void ComputeIndirectDispatchDims(uint3 dispatchThreadID : SV_DispatchThreadID)
{
    g_dispatch_dims_in_workgroups[0] = (g_dispatch_dimensions[0] + UNIFIED_RT_GROUP_SIZE_X - 1u) / UNIFIED_RT_GROUP_SIZE_X;
    g_dispatch_dims_in_workgroups[1] = (g_dispatch_dimensions[1] + UNIFIED_RT_GROUP_SIZE_Y - 1u) / UNIFIED_RT_GROUP_SIZE_Y;
    g_dispatch_dims_in_workgroups[2] = (g_dispatch_dimensions[2] + UNIFIED_RT_GROUP_SIZE_Z - 1u) / UNIFIED_RT_GROUP_SIZE_Z;
}
