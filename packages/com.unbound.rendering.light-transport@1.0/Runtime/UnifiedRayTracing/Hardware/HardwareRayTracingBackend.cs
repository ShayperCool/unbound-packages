namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal sealed class HardwareRayTracingBackend : IRayTracingBackend
    {
        private readonly RayTracingResources m_Resources;

        public HardwareRayTracingBackend(RayTracingResources resources)
        {
            m_Resources = resources;
        }

        public IRayTracingShader CreateRayTracingShader(Object shader, string kernelName, GraphicsBuffer dispatchBuffer)
        {
            return new HardwareRayTracingShader((RayTracingShader)shader, kernelName, dispatchBuffer);
        }

        public IRayTracingAccelStruct CreateAccelerationStructure(AccelerationStructureOptions options, ReferenceCounter counter)
        {
            return new HardwareRayTracingAccelStruct(options, counter, m_Resources);
        }

        public ulong GetRequiredTraceScratchBufferSizeInBytes(uint width, uint height, uint depth)
        {
            return 0ul;
        }
    }
}
