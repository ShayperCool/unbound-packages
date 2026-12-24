using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct InstanceData
    {
        public Matrix4x4 localToWorld;
        public Matrix4x4 previousLocalToWorld;
        public Matrix4x4 localToWorldNormals;
        public uint renderingLayerMask;
        public uint instanceMask;
        public uint userMaterialID;
        public uint geometryIndex;
    }

    internal sealed class AccelStructInstances : IDisposable
    {
        internal sealed class ObjectRecord
        {
            public int objectHandle;
            public int[] accelHandles;
            public BlockAllocator.Allocation[] gpuSlots;
            public GeometryPoolHandle[] geoHandles;
            public Mesh[] ownedMeshes;
            public bool transformModifiedThisFrame;
            public bool transformModifiedPrevFrame;
        }

        private readonly GeometryPool m_GeometryPool;
        private readonly PersistentGpuArray<InstanceData> m_InstanceGpuArray;
        private readonly Dictionary<int, ObjectRecord> m_Records = new Dictionary<int, ObjectRecord>(64);
        private readonly List<ObjectRecord> m_ModifiedCurrFrame = new List<ObjectRecord>(32);
        private readonly List<ObjectRecord> m_ModifiedPrevFrame = new List<ObjectRecord>(32);
        private bool m_Disposed;

        public GraphicsBuffer InstanceListBuffer => m_InstanceGpuArray.GetGpuBuffer();

        public AccelStructInstances(GeometryPool geometryPool, int initialCapacity = 64)
        {
            m_GeometryPool = geometryPool;
            m_InstanceGpuArray = new PersistentGpuArray<InstanceData>(initialCapacity);
        }

        public void AddObject(
            int objectHandle,
            int[] accelHandles,
            BlockAllocator.Allocation[] gpuSlots,
            GeometryPoolHandle[] geoHandles,
            Mesh[] ownedMeshes,
            IRayTracingAccelStruct accelStruct)
        {
            if (m_Records.ContainsKey(objectHandle))
                RemoveObject(objectHandle, accelStruct);

            m_Records[objectHandle] = new ObjectRecord
            {
                objectHandle = objectHandle,
                accelHandles = accelHandles,
                gpuSlots = gpuSlots,
                geoHandles = geoHandles,
                ownedMeshes = ownedMeshes
            };
        }

        public BlockAllocator.Allocation AllocateInstanceSlot(in InstanceData data)
        {
            return m_InstanceGpuArray.Add(in data);
        }

        public bool TryGetRecord(int objectHandle, out ObjectRecord record)
        {
            return m_Records.TryGetValue(objectHandle, out record);
        }

        public bool GetInstanceIDs(int objectHandle, out int[] instanceIDs)
        {
            if (m_Records.TryGetValue(objectHandle, out ObjectRecord rec))
            {
                instanceIDs = rec.accelHandles;
                return true;
            }
            instanceIDs = null;
            return false;
        }

        public void UpdateTransform(int objectHandle, Matrix4x4 localToWorldMatrix, IRayTracingAccelStruct accelStruct)
        {
            if (!m_Records.TryGetValue(objectHandle, out ObjectRecord rec))
                return;

            Matrix4x4 transposedL2W = localToWorldMatrix.transpose;
            Matrix4x4 normalsMat = BackendHelpers.ComputeNormalMatrixForHlsl(in localToWorldMatrix);

            int count = rec.gpuSlots.Length;
            for (int i = 0; i < count; i++)
            {
                int slot = rec.gpuSlots[i].block.offset;
                ref InstanceData data = ref m_InstanceGpuArray.GetRef(slot);
                data.localToWorld = transposedL2W;
                data.localToWorldNormals = normalsMat;
                m_InstanceGpuArray.MarkDirty(slot);
                accelStruct.UpdateInstanceTransform(rec.accelHandles[i], localToWorldMatrix);
            }

            if (!rec.transformModifiedThisFrame)
            {
                rec.transformModifiedThisFrame = true;
                m_ModifiedCurrFrame.Add(rec);
            }
        }

        public void UpdateMask(int objectHandle, uint mask, IRayTracingAccelStruct accelStruct)
        {
            if (!m_Records.TryGetValue(objectHandle, out ObjectRecord rec))
                return;

            int count = rec.gpuSlots.Length;
            for (int i = 0; i < count; i++)
            {
                int slot = rec.gpuSlots[i].block.offset;
                ref InstanceData data = ref m_InstanceGpuArray.GetRef(slot);
                data.instanceMask = mask;
                m_InstanceGpuArray.MarkDirty(slot);
                accelStruct.UpdateInstanceMask(rec.accelHandles[i], mask);
            }
        }

        public void UpdateMask(int objectHandle, Span<uint> perSubMeshMask, IRayTracingAccelStruct accelStruct)
        {
            if (!m_Records.TryGetValue(objectHandle, out ObjectRecord rec))
                return;

            int count = rec.gpuSlots.Length;
            int spanLen = perSubMeshMask.Length;
            for (int i = 0; i < count; i++)
            {
                uint mask = spanLen > 0 ? perSubMeshMask[i < spanLen ? i : spanLen - 1] : 0xFFFFFFFFu;
                int slot = rec.gpuSlots[i].block.offset;
                ref InstanceData data = ref m_InstanceGpuArray.GetRef(slot);
                data.instanceMask = mask;
                m_InstanceGpuArray.MarkDirty(slot);
                accelStruct.UpdateInstanceMask(rec.accelHandles[i], mask);
            }
        }

        public void UpdateMaterialIDs(int objectHandle, Span<uint> perSubMeshMaterialIDs)
        {
            if (!m_Records.TryGetValue(objectHandle, out ObjectRecord rec))
                return;

            int count = rec.gpuSlots.Length;
            int spanLen = perSubMeshMaterialIDs.Length;
            for (int i = 0; i < count; i++)
            {
                uint matId = spanLen > 0 ? perSubMeshMaterialIDs[i < spanLen ? i : spanLen - 1] : 0u;
                int slot = rec.gpuSlots[i].block.offset;
                ref InstanceData data = ref m_InstanceGpuArray.GetRef(slot);
                data.userMaterialID = matId;
                m_InstanceGpuArray.MarkDirty(slot);
            }
        }

        public void NextFrame()
        {
            // Snapshot previousLocalToWorld for records modified in the previous frame.
            int prevCount = m_ModifiedPrevFrame.Count;
            for (int i = 0; i < prevCount; i++)
            {
                ObjectRecord rec = m_ModifiedPrevFrame[i];
                rec.transformModifiedPrevFrame = false;
                if (!rec.transformModifiedThisFrame && rec.gpuSlots != null)
                {
                    int slotCount = rec.gpuSlots.Length;
                    for (int s = 0; s < slotCount; s++)
                    {
                        int slot = rec.gpuSlots[s].block.offset;
                        ref InstanceData data = ref m_InstanceGpuArray.GetRef(slot);
                        data.previousLocalToWorld = data.localToWorld;
                        m_InstanceGpuArray.MarkDirty(slot);
                    }
                }
            }
            m_ModifiedPrevFrame.Clear();

            int currCount = m_ModifiedCurrFrame.Count;
            for (int i = 0; i < currCount; i++)
            {
                ObjectRecord rec = m_ModifiedCurrFrame[i];
                rec.transformModifiedThisFrame = false;
                if (rec.gpuSlots != null)
                {
                    int slotCount = rec.gpuSlots.Length;
                    for (int s = 0; s < slotCount; s++)
                    {
                        int slot = rec.gpuSlots[s].block.offset;
                        ref InstanceData data = ref m_InstanceGpuArray.GetRef(slot);
                        data.previousLocalToWorld = data.localToWorld;
                        m_InstanceGpuArray.MarkDirty(slot);
                    }
                    rec.transformModifiedPrevFrame = true;
                    m_ModifiedPrevFrame.Add(rec);
                }
            }
            m_ModifiedCurrFrame.Clear();
        }

        public void RemoveObject(int objectHandle, IRayTracingAccelStruct accelStruct)
        {
            if (!m_Records.TryGetValue(objectHandle, out ObjectRecord rec))
                return;

            m_Records.Remove(objectHandle);
            ReleaseRecord(rec, accelStruct);
        }

        public void SyncToGpu(CommandBuffer cmd = null)
        {
            m_InstanceGpuArray.SyncToGpu(cmd);
        }

        private void ReleaseRecord(ObjectRecord rec, IRayTracingAccelStruct accelStruct)
        {
            if (rec.accelHandles != null && accelStruct != null)
            {
                for (int i = 0; i < rec.accelHandles.Length; i++)
                    accelStruct.RemoveInstance(rec.accelHandles[i]);
            }

            if (rec.gpuSlots != null)
            {
                for (int i = 0; i < rec.gpuSlots.Length; i++)
                    m_InstanceGpuArray.Remove(in rec.gpuSlots[i]);
                rec.gpuSlots = null;
            }

            if (rec.geoHandles != null && m_GeometryPool != null)
            {
                for (int i = 0; i < rec.geoHandles.Length; i++)
                    m_GeometryPool.Unregister(rec.geoHandles[i]);
                rec.geoHandles = null;
            }

            if (rec.ownedMeshes != null)
            {
                for (int i = 0; i < rec.ownedMeshes.Length; i++)
                {
                    if (rec.ownedMeshes[i] != null)
                    {
                        if (Application.isPlaying)
                            Object.Destroy(rec.ownedMeshes[i]);
                        else
                            Object.DestroyImmediate(rec.ownedMeshes[i]);
                    }
                }
                rec.ownedMeshes = null;
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

            foreach (var kv in m_Records)
                ReleaseRecord(kv.Value, null);
            m_Records.Clear();
            m_ModifiedCurrFrame.Clear();
            m_ModifiedPrevFrame.Clear();
            m_InstanceGpuArray.Dispose();
        }
    }
}
