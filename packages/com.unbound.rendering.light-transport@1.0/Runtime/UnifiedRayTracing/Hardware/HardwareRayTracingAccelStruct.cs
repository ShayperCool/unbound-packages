using System.Collections.Generic;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal sealed class HardwareRayTracingAccelStruct : IRayTracingAccelStruct
    {
        private readonly ReferenceCounter m_Counter;
        private readonly RayTracingAccelerationStructure m_AccelStruct;
        private Material m_Material;
        private readonly Dictionary<int, int> m_Handles = new Dictionary<int, int>();
        private int m_NextHandle = 1;
        private bool m_Disposed;

        internal RayTracingAccelerationStructure NativeAccelStruct => m_AccelStruct;

        public HardwareRayTracingAccelStruct(
            AccelerationStructureOptions options,
            ReferenceCounter counter,
            RayTracingResources resources)
        {
            m_Counter = counter;
            m_Counter?.Inc();

            m_AccelStruct = new RayTracingAccelerationStructure();
            if (resources != null && resources.hardwareRayTracingMaterial != null)
                m_Material = new Material(resources.hardwareRayTracingMaterial);
        }

        public int AddInstance(MeshInstanceDesc meshInstance)
        {
            int handle = m_NextHandle++;
            m_Handles[handle] = handle;
            return handle;
        }

        public void RemoveInstance(int instanceHandle)
        {
            m_Handles.Remove(instanceHandle);
        }

        public void ClearInstances()
        {
            m_Handles.Clear();
        }

        public void UpdateInstanceTransform(int instanceHandle, Matrix4x4 localToWorldMatrix)
        {
        }

        public void UpdateInstanceID(int instanceHandle, uint instanceID)
        {
        }

        public void UpdateInstanceMask(int instanceHandle, uint mask)
        {
        }

        public ulong GetBuildScratchBufferRequiredSizeInBytes()
        {
            return 0ul;
        }

        public void Build(CommandBuffer cmd, GraphicsBuffer scratchBuffer)
        {
            if (cmd != null && m_AccelStruct != null)
                cmd.BuildRayTracingAccelerationStructure(m_AccelStruct);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

            m_Handles.Clear();
            m_AccelStruct?.Dispose();

            if (m_Material != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(m_Material);
                else
                    Object.DestroyImmediate(m_Material);
                m_Material = null;
            }

            m_Counter?.Dec();
        }
    }
}
