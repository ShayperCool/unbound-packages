#pragma max_recursion_depth 1

#include "../Bindings.hlsl"

[shader("raygeneration")]
void MainRayGenShader()
{
    uint3 dispatchIdx = DispatchRaysIndex();
    uint3 dispatchDims = DispatchRaysDimensions();

    UnifiedRT::DispatchInfo info;
    info.dispatchThreadID = dispatchIdx;
    info.localThreadIndex = 0u;
    info.dispatchDimensionsInThreads = dispatchDims;
    info.globalThreadIndex =
        dispatchIdx.x +
        dispatchIdx.y * dispatchDims.x +
        dispatchIdx.z * dispatchDims.x * dispatchDims.y;

    RayGenExecute(info);
}
