using System;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    public enum RayTracingBackend : int
    {
        Hardware = 0,
        Compute = 1
    }

    public sealed class RayTracingContext : IDisposable
    {
        private const string DefaultRayGenKernelName = "MainRayGenShader";

        public RayTracingResources Resources;
        public RayTracingBackend BackendType { get; }

        private readonly IRayTracingBackend m_Backend;
        private readonly ReferenceCounter m_AccelStructCounter = new ReferenceCounter();
        private GraphicsBuffer m_DispatchBuffer;
        private bool m_Disposed;

        public static bool IsBackendSupported(RayTracingBackend backend)
        {
            return backend switch
            {
                RayTracingBackend.Hardware => SystemInfo.supportsRayTracing,
                RayTracingBackend.Compute => SystemInfo.supportsComputeShaders,
                _ => false
            };
        }

        public static uint GetScratchBufferStrideInBytes()
        {
            return 4u;
        }

        public RayTracingContext(RayTracingBackend backend, RayTracingResources resources)
        {
            if (!IsBackendSupported(backend))
                throw new InvalidOperationException("Unsupported backend: " + backend);

            BackendType = backend;
            Resources = resources;
            m_Backend = backend == RayTracingBackend.Hardware
                ? (IRayTracingBackend)new HardwareRayTracingBackend(resources)
                : new ComputeRayTracingBackend(resources);

            if (SystemInfo.supportsComputeShaders)
                m_DispatchBuffer = RayTracingHelper.CreateDispatchDimensionBuffer();
        }

        public IRayTracingAccelStruct CreateAccelerationStructure(AccelerationStructureOptions options)
        {
            return m_Backend.CreateAccelerationStructure(options ?? new AccelerationStructureOptions(), m_AccelStructCounter);
        }

        public IRayTracingShader CreateRayTracingShader(Object shader)
        {
            return m_Backend.CreateRayTracingShader(shader, DefaultRayGenKernelName, m_DispatchBuffer);
        }

        public IRayTracingShader CreateRayTracingShader(ComputeShader computeShader)
        {
            return CreateRayTracingShader((Object)computeShader);
        }

        public IRayTracingShader CreateRayTracingShader(RayTracingShader rtShader)
        {
            return CreateRayTracingShader((Object)rtShader);
        }

        public IRayTracingShader LoadRayTracingShader(string fileName)
        {
#if UNITY_EDITOR
            Type assetType = BackendType == RayTracingBackend.Hardware
                ? typeof(RayTracingShader)
                : typeof(ComputeShader);
            Object asset = UnityEditor.AssetDatabase.LoadAssetAtPath(fileName, assetType);
            if (asset == null)
                throw new ArgumentException($"Unable to load ray tracing shader at path '{fileName}' for backend {BackendType}.", nameof(fileName));
            return CreateRayTracingShader(asset);
#else
            throw new NotSupportedException("LoadRayTracingShader is only supported in the Unity Editor.");
#endif
        }

        public ulong GetRequiredTraceScratchBufferSizeInBytes(uint width, uint height, uint depth)
        {
            return m_Backend.GetRequiredTraceScratchBufferSizeInBytes(width, height, depth);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

            if (m_AccelStructCounter.value != 0)
            {
                Debug.LogError(
                    $"Memory Leak: {m_AccelStructCounter.value} IRayTracingAccelStruct instance(s) were not disposed before RayTracingContext.Dispose().");
            }

            if (m_DispatchBuffer != null)
            {
                m_DispatchBuffer.Dispose();
                m_DispatchBuffer = null;
            }
        }
    }

    public static class RayTracingHelper
    {
        public const GraphicsBuffer.Target ScratchBufferTarget = GraphicsBuffer.Target.Structured;
        public static readonly uint k_DimensionByteOffset = 0u;
        public static readonly uint k_GroupSizeByteOffset = 12u;

        public static GraphicsBuffer CreateDispatchDimensionBuffer()
        {
            return new GraphicsBuffer(
                GraphicsBuffer.Target.IndirectArguments |
                GraphicsBuffer.Target.Structured |
                GraphicsBuffer.Target.CopySource,
                6,
                sizeof(uint));
        }

        public static GraphicsBuffer CreateScratchBufferForBuild(IRayTracingAccelStruct accelStruct)
        {
            if (accelStruct == null)
                return null;
            return AllocateScratchBuffer(accelStruct.GetBuildScratchBufferRequiredSizeInBytes());
        }

        public static GraphicsBuffer CreateScratchBufferForBuildAndDispatch(
            IRayTracingAccelStruct accelStruct,
            IRayTracingShader shader,
            uint dispatchWidth,
            uint dispatchHeight,
            uint dispatchDepth)
        {
            ulong buildBytes = accelStruct != null ? accelStruct.GetBuildScratchBufferRequiredSizeInBytes() : 0ul;
            ulong traceBytes = shader != null ? shader.GetTraceScratchBufferRequiredSizeInBytes(dispatchWidth, dispatchHeight, dispatchDepth) : 0ul;
            return AllocateScratchBuffer(buildBytes >= traceBytes ? buildBytes : traceBytes);
        }

        public static void ResizeScratchBufferForBuild(IRayTracingAccelStruct accelStruct, ref GraphicsBuffer scratchBuffer)
        {
            if (accelStruct == null)
                return;
            ResizeScratchBuffer(accelStruct.GetBuildScratchBufferRequiredSizeInBytes(), ref scratchBuffer);
        }

        public static void ResizeScratchBufferForTrace(
            IRayTracingShader shader,
            uint dispatchWidth,
            uint dispatchHeight,
            uint dispatchDepth,
            ref GraphicsBuffer scratchBuffer)
        {
            if (shader == null)
                return;
            ResizeScratchBuffer(shader.GetTraceScratchBufferRequiredSizeInBytes(dispatchWidth, dispatchHeight, dispatchDepth), ref scratchBuffer);
        }

        private static GraphicsBuffer AllocateScratchBuffer(ulong requiredBytes)
        {
            if (requiredBytes == 0ul)
                return null;

            uint stride = RayTracingContext.GetScratchBufferStrideInBytes();
            ulong elemCount = (requiredBytes + stride - 1ul) / stride;
            if (elemCount > int.MaxValue)
                throw new UnifiedRayTracingException(
                    $"Requested scratch buffer size ({requiredBytes} bytes) exceeds maximum GraphicsBuffer element count.",
                    UnifiedRayTracingError.OutOfGraphicsBufferMemory);

            return new GraphicsBuffer(ScratchBufferTarget, (int)elemCount, (int)stride);
        }

        private static void ResizeScratchBuffer(ulong requiredBytes, ref GraphicsBuffer scratchBuffer)
        {
            if (requiredBytes == 0ul)
                return;

            if (scratchBuffer != null)
            {
                ulong currentBytes = (ulong)scratchBuffer.count * (ulong)scratchBuffer.stride;
                if (currentBytes >= requiredBytes)
                    return;

                scratchBuffer.Dispose();
                scratchBuffer = null;
            }

            scratchBuffer = AllocateScratchBuffer(requiredBytes);
        }
    }
}
