namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal sealed class ReferenceCounter
    {
        public long value;

        public void Inc()
        {
            value++;
        }

        public void Dec()
        {
            value--;
        }
    }

    internal interface IRayTracingBackend
    {
        IRayTracingShader CreateRayTracingShader(Object shader, string kernelName, GraphicsBuffer dispatchBuffer);
        IRayTracingAccelStruct CreateAccelerationStructure(AccelerationStructureOptions options, ReferenceCounter counter);
        ulong GetRequiredTraceScratchBufferSizeInBytes(uint width, uint height, uint depth);
    }
}
