using System;
using Unity.Mathematics;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal sealed class HardwareRayTracingShader : IRayTracingShader
    {
        private readonly RayTracingShader m_Shader;
        private readonly string m_KernelName;

        public HardwareRayTracingShader(RayTracingShader shader, string kernelName, GraphicsBuffer dispatchBuffer)
        {
            m_Shader = shader ?? throw new ArgumentNullException(nameof(shader));
            m_KernelName = string.IsNullOrEmpty(kernelName) ? "MainRayGenShader" : kernelName;
        }

        public uint3 GetThreadGroupSizes()
        {
            return new uint3(1u, 1u, 1u);
        }

        public void SetAccelerationStructure(CommandBuffer cmd, string name, IRayTracingAccelStruct accelStruct)
        {
            if (cmd == null || accelStruct is not HardwareRayTracingAccelStruct hwAccel)
                return;
            cmd.SetRayTracingAccelerationStructure(m_Shader, name, hwAccel.NativeAccelStruct);
        }

        public void SetIntParam(CommandBuffer cmd, int nameID, int val)
        {
            cmd.SetRayTracingIntParam(m_Shader, nameID, val);
        }

        public void SetFloatParam(CommandBuffer cmd, int nameID, float val)
        {
            cmd.SetRayTracingFloatParam(m_Shader, nameID, val);
        }

        public void SetVectorParam(CommandBuffer cmd, int nameID, Vector4 val)
        {
            cmd.SetRayTracingVectorParam(m_Shader, nameID, val);
        }

        public void SetMatrixParam(CommandBuffer cmd, int nameID, Matrix4x4 val)
        {
            cmd.SetRayTracingMatrixParam(m_Shader, nameID, val);
        }

        public void SetTextureParam(CommandBuffer cmd, int nameID, RenderTargetIdentifier rt)
        {
            cmd.SetRayTracingTextureParam(m_Shader, nameID, rt);
        }

        public void SetBufferParam(CommandBuffer cmd, int nameID, GraphicsBuffer buffer)
        {
            cmd.SetRayTracingBufferParam(m_Shader, nameID, buffer);
        }

        public void SetBufferParam(CommandBuffer cmd, int nameID, ComputeBuffer buffer)
        {
            cmd.SetRayTracingBufferParam(m_Shader, nameID, buffer);
        }

        public void Dispatch(CommandBuffer cmd, GraphicsBuffer scratchBuffer, uint width, uint height, uint depth)
        {
            if (cmd == null || width == 0u || height == 0u || depth == 0u)
                return;
            cmd.DispatchRays(m_Shader, m_KernelName, width, height, depth);
        }

        public void Dispatch(CommandBuffer cmd, GraphicsBuffer scratchBuffer, GraphicsBuffer argsBuffer)
        {
            if (cmd == null || argsBuffer == null)
                return;
            cmd.DispatchRays(m_Shader, m_KernelName, argsBuffer, 0u);
        }

        public ulong GetTraceScratchBufferRequiredSizeInBytes(uint width, uint height, uint depth)
        {
            return 0ul;
        }
    }
}
