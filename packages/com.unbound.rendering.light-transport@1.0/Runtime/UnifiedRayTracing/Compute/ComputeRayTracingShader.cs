using System;
using Unity.Mathematics;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal sealed class ComputeRayTracingShader : IRayTracingShader
    {
        private static readonly int s_DispatchThreadCountId = Shader.PropertyToID("g_dispatch_thread_count");
        private static readonly int s_IsIndirectDispatchId = Shader.PropertyToID("g_is_indirect_dispatch");
        private static readonly int s_DispatchDimensionsId = Shader.PropertyToID("g_dispatch_dimensions");
        private static readonly int s_DispatchDimsWorkgroupsId = Shader.PropertyToID("g_dispatch_dims_in_workgroups");

        private readonly ComputeShader m_Shader;
        private readonly int m_KernelIndex;
        private readonly int m_IndirectDimsKernelIndex;
        private readonly uint3 m_ThreadGroupSizes;
        private readonly GraphicsBuffer m_IndirectWorkgroupsBuffer;
        private readonly int[] m_ThreadCountScratch = new int[3];

        public ComputeRayTracingShader(ComputeShader shader, string kernelName, GraphicsBuffer dispatchBuffer)
        {
            m_Shader = shader ?? throw new ArgumentNullException(nameof(shader));
            string targetKernel = string.IsNullOrEmpty(kernelName) ? "MainRayGenShader" : kernelName;
            m_KernelIndex = m_Shader.FindKernel(targetKernel);
            m_IndirectDimsKernelIndex = m_Shader.HasKernel("ComputeIndirectDispatchDims")
                ? m_Shader.FindKernel("ComputeIndirectDispatchDims")
                : -1;

            m_Shader.GetKernelThreadGroupSizes(m_KernelIndex, out uint tx, out uint ty, out uint tz);
            m_ThreadGroupSizes = new uint3(tx > 0u ? tx : 1u, ty > 0u ? ty : 1u, tz > 0u ? tz : 1u);
            m_IndirectWorkgroupsBuffer = dispatchBuffer;
        }

        internal static ulong ComputeRequiredTraceScratchBytes(uint width, uint height, uint depth)
        {
            ulong rays = (ulong)width * (ulong)height * (ulong)depth;
            if (rays == 0ul)
                return 0ul;
            return BackendHelpers.AlignUp(rays * 4ul, 4ul);
        }

        public uint3 GetThreadGroupSizes()
        {
            return m_ThreadGroupSizes;
        }

        public void SetAccelerationStructure(CommandBuffer cmd, string name, IRayTracingAccelStruct accelStruct)
        {
            if (cmd == null || accelStruct is not ComputeRayTracingAccelStruct computeAccel)
                return;
            computeAccel.Bind(cmd, name, m_Shader, m_KernelIndex);
        }

        public void SetIntParam(CommandBuffer cmd, int nameID, int val)
        {
            cmd.SetComputeIntParam(m_Shader, nameID, val);
        }

        public void SetFloatParam(CommandBuffer cmd, int nameID, float val)
        {
            cmd.SetComputeFloatParam(m_Shader, nameID, val);
        }

        public void SetVectorParam(CommandBuffer cmd, int nameID, Vector4 val)
        {
            cmd.SetComputeVectorParam(m_Shader, nameID, val);
        }

        public void SetMatrixParam(CommandBuffer cmd, int nameID, Matrix4x4 val)
        {
            cmd.SetComputeMatrixParam(m_Shader, nameID, val);
        }

        public void SetTextureParam(CommandBuffer cmd, int nameID, RenderTargetIdentifier rt)
        {
            cmd.SetComputeTextureParam(m_Shader, m_KernelIndex, nameID, rt);
        }

        public void SetBufferParam(CommandBuffer cmd, int nameID, GraphicsBuffer buffer)
        {
            cmd.SetComputeBufferParam(m_Shader, m_KernelIndex, nameID, buffer);
        }

        public void SetBufferParam(CommandBuffer cmd, int nameID, ComputeBuffer buffer)
        {
            cmd.SetComputeBufferParam(m_Shader, m_KernelIndex, nameID, buffer);
        }

        public void Dispatch(CommandBuffer cmd, GraphicsBuffer scratchBuffer, uint width, uint height, uint depth)
        {
            if (cmd == null || width == 0u || height == 0u || depth == 0u)
                return;

            m_ThreadCountScratch[0] = (int)width;
            m_ThreadCountScratch[1] = (int)height;
            m_ThreadCountScratch[2] = (int)depth;
            cmd.SetComputeIntParam(m_Shader, s_IsIndirectDispatchId, 0);
            cmd.SetComputeIntParams(m_Shader, s_DispatchThreadCountId, m_ThreadCountScratch);
            if (m_IndirectWorkgroupsBuffer != null)
                cmd.SetComputeBufferParam(m_Shader, m_KernelIndex, s_DispatchDimensionsId, m_IndirectWorkgroupsBuffer);

            int gx = (int)BackendHelpers.DivUp(width, m_ThreadGroupSizes.x);
            int gy = (int)BackendHelpers.DivUp(height, m_ThreadGroupSizes.y);
            int gz = (int)BackendHelpers.DivUp(depth, m_ThreadGroupSizes.z);
            cmd.DispatchCompute(m_Shader, m_KernelIndex, gx, gy, gz);
        }

        public void Dispatch(CommandBuffer cmd, GraphicsBuffer scratchBuffer, GraphicsBuffer argsBuffer)
        {
            if (cmd == null || argsBuffer == null)
                return;

            // Keep indirect dispatch args in m_IndirectWorkgroupsBuffer while binding argsBuffer as
            // read-only g_dispatch_dimensions on MainRayGenShader so strict wgpu validation never sees
            // simultaneous STORAGE_READ_WRITE + INDIRECT usage on the same buffer.
            GraphicsBuffer indirectBuf = m_IndirectWorkgroupsBuffer;
            cmd.SetComputeIntParam(m_Shader, s_IsIndirectDispatchId, 1);

            if (m_IndirectDimsKernelIndex >= 0 && indirectBuf != null && !ReferenceEquals(indirectBuf, argsBuffer))
            {
                cmd.SetComputeBufferParam(m_Shader, m_IndirectDimsKernelIndex, s_DispatchDimensionsId, argsBuffer);
                cmd.SetComputeBufferParam(m_Shader, m_IndirectDimsKernelIndex, s_DispatchDimsWorkgroupsId, indirectBuf);
                cmd.DispatchCompute(m_Shader, m_IndirectDimsKernelIndex, 1, 1, 1);

                cmd.SetComputeBufferParam(m_Shader, m_KernelIndex, s_DispatchDimensionsId, argsBuffer);
                cmd.DispatchCompute(m_Shader, m_KernelIndex, indirectBuf, 0u);
            }
            else
            {
                cmd.SetComputeBufferParam(m_Shader, m_KernelIndex, s_DispatchDimensionsId, argsBuffer);
                cmd.DispatchCompute(m_Shader, m_KernelIndex, argsBuffer, RayTracingHelper.k_GroupSizeByteOffset);
            }
        }

        public ulong GetTraceScratchBufferRequiredSizeInBytes(uint width, uint height, uint depth)
        {
            return ComputeRequiredTraceScratchBytes(width, height, depth);
        }
    }
}
