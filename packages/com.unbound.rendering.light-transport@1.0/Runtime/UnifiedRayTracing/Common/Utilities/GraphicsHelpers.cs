using System;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal static class GraphicsHelpers
    {
        private static readonly int s_SrcBufferId = Shader.PropertyToID("_SrcBuffer");
        private static readonly int s_DstBufferId = Shader.PropertyToID("_DstBuffer");
        private static readonly int s_SrcOffsetId = Shader.PropertyToID("_SrcOffset");
        private static readonly int s_DstOffsetId = Shader.PropertyToID("_DstOffset");
        private static readonly int s_CountId = Shader.PropertyToID("_Count");

        public static GraphicsBuffer AllocateStructuredBuffer(int count, int stride, GraphicsBuffer.Target extraTargets = 0)
        {
            int safeCount = count > 0 ? count : 1;
            try
            {
                return new GraphicsBuffer(GraphicsBuffer.Target.Structured | extraTargets, safeCount, stride);
            }
            catch (Exception ex)
            {
                throw new UnifiedRayTracingException(
                    $"Failed to allocate GraphicsBuffer (count={safeCount}, stride={stride}): {ex.Message}",
                    UnifiedRayTracingError.OutOfGraphicsBufferMemory);
            }
        }

        public static void CopyBuffer(
            CommandBuffer cmd,
            ComputeShader copyShader,
            GraphicsBuffer src,
            int srcOffsetDwords,
            GraphicsBuffer dst,
            int dstOffsetDwords,
            int countDwords)
        {
            if (cmd == null || copyShader == null || src == null || dst == null || countDwords <= 0)
                return;

            int kernel = copyShader.FindKernel("CopyBuffer");
            cmd.SetComputeBufferParam(copyShader, kernel, s_SrcBufferId, src);
            cmd.SetComputeBufferParam(copyShader, kernel, s_DstBufferId, dst);
            cmd.SetComputeIntParam(copyShader, s_SrcOffsetId, srcOffsetDwords);
            cmd.SetComputeIntParam(copyShader, s_DstOffsetId, dstOffsetDwords);
            cmd.SetComputeIntParam(copyShader, s_CountId, countDwords);
            cmd.DispatchCompute(copyShader, kernel, BackendHelpers.DivUp(countDwords, 64), 1, 1);
        }
    }
}
