using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine.Rendering.RadeonRays;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal sealed class ComputeRayTracingAccelStruct : IRayTracingAccelStruct
    {
        private sealed class BlasEntry
        {
            public long key;
            public Mesh mesh;
            public int subMeshIndex;
            public int refCount;
            public int triangleCount;
            public bool built;
            public RRAabb rootBounds;
            public BlockAllocator.Allocation nodeAlloc;
            public BlockAllocator.Allocation vertexAlloc;
            public BlockAllocator.Allocation triangleAlloc;
        }

        private struct InstanceSlot
        {
            public bool active;
            public BlasEntry blas;
            public Matrix4x4 localToWorld;
            public uint instanceID;
            public uint mask;
            public uint flags;
        }

        private readonly AccelerationStructureOptions m_Options;
        private readonly ReferenceCounter m_Counter;
        private readonly RadeonRaysAPI m_Api;
        private readonly ComputeShader m_CopyBuffer;

        private readonly List<InstanceSlot> m_Slots = new List<InstanceSlot>(64);
        private readonly Stack<int> m_FreeSlots = new Stack<int>(32);
        private readonly Dictionary<long, BlasEntry> m_BlasMap = new Dictionary<long, BlasEntry>(32);
        private readonly List<BlasEntry> m_DirtyBlas = new List<BlasEntry>(16);

        private int m_ActiveInstanceCount;
        private long m_TotalTriangles;
        private bool m_TlasDirty = true;
        private bool m_Disposed;

        // Single-entry fast-path cache for repeated instancing of the same (Mesh, subMeshIndex).
        private Mesh m_LastBlasMesh;
        private int m_LastBlasSubMesh = -1;
        private BlasEntry m_LastBlasEntry;

        // Shared BLAS GPU buffers + allocators
        private BlockAllocator m_BlasNodeAllocator;
        private BlockAllocator m_BlasVertexAllocator;
        private BlockAllocator m_BlasTriangleAllocator;
        private GraphicsBuffer m_BlasNodesBuffer;
        private GraphicsBuffer m_BlasVerticesBuffer;
        private GraphicsBuffer m_BlasTrianglesBuffer;

        // TLAS GPU buffers
        private GraphicsBuffer m_TlasNodesBuffer;
        private GraphicsBuffer m_InstancesBuffer;
        private int m_BuiltInstanceCount;

        // Reusable CPU scratch buffers
        private readonly List<Vector3> m_MeshVertsScratch = new List<Vector3>(256);
        private readonly List<int> m_MeshIndicesScratch = new List<int>(512);
        private Vector3[] m_VertArrayScratch = Array.Empty<Vector3>();
        private RRTriangleIndices[] m_TriArrayScratch = Array.Empty<RRTriangleIndices>();
        private RRBvhNode[] m_BlasNodesScratch = Array.Empty<RRBvhNode>();
        private RRBvhNode[] m_TlasNodesScratch = Array.Empty<RRBvhNode>();
        private RRInstance[] m_InstancesScratch = Array.Empty<RRInstance>();
        private RRAabb[] m_InstanceBoundsScratch = Array.Empty<RRAabb>();

        public ComputeRayTracingAccelStruct(
            AccelerationStructureOptions options,
            ReferenceCounter counter,
            RayTracingResources resources)
        {
            m_Options = options ?? new AccelerationStructureOptions();
            m_Counter = counter;
            m_Counter?.Inc();
            m_Api = new RadeonRaysAPI(resources);
            m_CopyBuffer = resources?.copyBuffer;

            const int initialNodes = 1024;
            const int initialVerts = 1024;
            const int initialTris = 1024;

            m_BlasNodeAllocator = new BlockAllocator();
            m_BlasNodeAllocator.Initialize(initialNodes);
            m_BlasVertexAllocator = new BlockAllocator();
            m_BlasVertexAllocator.Initialize(initialVerts);
            m_BlasTriangleAllocator = new BlockAllocator();
            m_BlasTriangleAllocator.Initialize(initialTris);

            m_BlasNodesBuffer = GraphicsHelpers.AllocateStructuredBuffer(initialNodes, Marshal.SizeOf<RRBvhNode>());
            m_BlasVerticesBuffer = GraphicsHelpers.AllocateStructuredBuffer(initialVerts, sizeof(float) * 3);
            m_BlasTrianglesBuffer = GraphicsHelpers.AllocateStructuredBuffer(initialTris, Marshal.SizeOf<RRTriangleIndices>());

            m_TlasNodesBuffer = GraphicsHelpers.AllocateStructuredBuffer(64, Marshal.SizeOf<RRBvhNode>());
            m_InstancesBuffer = GraphicsHelpers.AllocateStructuredBuffer(64, Marshal.SizeOf<RRInstance>());
        }

        public int AddInstance(MeshInstanceDesc meshInstance)
        {
            if (m_Disposed || meshInstance.mesh == null)
                return -1;

            Mesh mesh = meshInstance.mesh;
            int subMeshIdx = meshInstance.subMeshIndex;

            BlasEntry blas;
            if (ReferenceEquals(mesh, m_LastBlasMesh) && subMeshIdx == m_LastBlasSubMesh && m_LastBlasEntry != null)
            {
                blas = m_LastBlasEntry;
            }
            else
            {
                int subMeshCount = mesh.subMeshCount;
                if (subMeshCount <= 0)
                    return -1;
                if (subMeshIdx < 0 || subMeshIdx >= subMeshCount)
                    subMeshIdx = 0;

                long blasKey = ((long)mesh.GetInstanceID() << 32) | (uint)subMeshIdx;
                if (!m_BlasMap.TryGetValue(blasKey, out blas))
                {
                    int triCount = mesh.GetTopology(subMeshIdx) == MeshTopology.Triangles
                        ? (int)(mesh.GetIndexCount(subMeshIdx) / 3u)
                        : 0;
                    blas = new BlasEntry
                    {
                        key = blasKey,
                        mesh = mesh,
                        subMeshIndex = subMeshIdx,
                        refCount = 0,
                        triangleCount = triCount,
                        built = false,
                        nodeAlloc = BlockAllocator.Allocation.Invalid,
                        vertexAlloc = BlockAllocator.Allocation.Invalid,
                        triangleAlloc = BlockAllocator.Allocation.Invalid
                    };
                    m_BlasMap[blasKey] = blas;
                    m_DirtyBlas.Add(blas);
                }

                m_LastBlasMesh = mesh;
                m_LastBlasSubMesh = subMeshIdx;
                m_LastBlasEntry = blas;
            }

            blas.refCount++;
            m_ActiveInstanceCount++;
            m_TotalTriangles += blas.triangleCount;
            m_TlasDirty = true;

            uint flags = (meshInstance.enableTriangleCulling ? 1u : 0u) |
                         (meshInstance.frontTriangleCounterClockwise ? 2u : 0u);

            var slot = new InstanceSlot
            {
                active = true,
                blas = blas,
                localToWorld = meshInstance.localToWorldMatrix,
                instanceID = meshInstance.instanceID,
                mask = meshInstance.mask,
                flags = flags
            };

            int slotIndex;
            if (m_FreeSlots.Count > 0)
            {
                slotIndex = m_FreeSlots.Pop();
                m_Slots[slotIndex] = slot;
            }
            else
            {
                slotIndex = m_Slots.Count;
                m_Slots.Add(slot);
            }

            return slotIndex + 1;
        }

        public void RemoveInstance(int instanceHandle)
        {
            int idx = instanceHandle - 1;
            if (idx < 0 || idx >= m_Slots.Count)
                return;

            InstanceSlot slot = m_Slots[idx];
            if (!slot.active)
                return;

            slot.active = false;
            BlasEntry blas = slot.blas;
            slot.blas = null;
            m_Slots[idx] = slot;
            m_FreeSlots.Push(idx);

            m_ActiveInstanceCount--;
            if (blas != null)
            {
                m_TotalTriangles -= blas.triangleCount;
                if (m_TotalTriangles < 0) m_TotalTriangles = 0;

                blas.refCount--;
                if (blas.refCount <= 0)
                {
                    if (ReferenceEquals(m_LastBlasEntry, blas))
                    {
                        m_LastBlasMesh = null;
                        m_LastBlasSubMesh = -1;
                        m_LastBlasEntry = null;
                    }
                    ReleaseBlas(blas);
                    m_BlasMap.Remove(blas.key);
                }
            }

            m_TlasDirty = true;
        }

        public void ClearInstances()
        {
            for (int i = 0; i < m_Slots.Count; i++)
            {
                InstanceSlot slot = m_Slots[i];
                if (slot.active)
                {
                    slot.active = false;
                    slot.blas = null;
                    m_Slots[i] = slot;
                }
            }

            foreach (var kv in m_BlasMap)
                ReleaseBlas(kv.Value);

            m_Slots.Clear();
            m_FreeSlots.Clear();
            m_BlasMap.Clear();
            m_DirtyBlas.Clear();
            m_LastBlasMesh = null;
            m_LastBlasSubMesh = -1;
            m_LastBlasEntry = null;
            m_ActiveInstanceCount = 0;
            m_TotalTriangles = 0;
            m_BuiltInstanceCount = 0;
            m_TlasDirty = true;
        }

        public void UpdateInstanceTransform(int instanceHandle, Matrix4x4 localToWorldMatrix)
        {
            int idx = instanceHandle - 1;
            if (idx < 0 || idx >= m_Slots.Count)
                return;

            InstanceSlot slot = m_Slots[idx];
            if (!slot.active)
                return;

            slot.localToWorld = localToWorldMatrix;
            m_Slots[idx] = slot;
            m_TlasDirty = true;
        }

        public void UpdateInstanceID(int instanceHandle, uint instanceID)
        {
            int idx = instanceHandle - 1;
            if (idx < 0 || idx >= m_Slots.Count)
                return;

            InstanceSlot slot = m_Slots[idx];
            if (!slot.active)
                return;

            slot.instanceID = instanceID;
            m_Slots[idx] = slot;
            m_TlasDirty = true;
        }

        public void UpdateInstanceMask(int instanceHandle, uint mask)
        {
            int idx = instanceHandle - 1;
            if (idx < 0 || idx >= m_Slots.Count)
                return;

            InstanceSlot slot = m_Slots[idx];
            if (!slot.active)
                return;

            slot.mask = mask;
            m_Slots[idx] = slot;
            m_TlasDirty = true;
        }

        public ulong GetBuildScratchBufferRequiredSizeInBytes()
        {
            if (m_ActiveInstanceCount <= 0)
                return 0ul;

            ulong raw = (ulong)m_TotalTriangles * 32ul + (ulong)m_ActiveInstanceCount * 64ul + 256ul;
            return BackendHelpers.AlignUp(raw, 4ul);
        }

        public void Build(CommandBuffer cmd, GraphicsBuffer scratchBuffer)
        {
            if (m_Disposed)
                return;

            // 1. Pre-grow BLAS buffers once for the dirty batch to avoid O(M^2) repeated resizes.
            if (m_DirtyBlas.Count > 0)
            {
                PreGrowBlasBuffersForDirtyBatch();

                for (int i = 0; i < m_DirtyBlas.Count; i++)
                {
                    BlasEntry blas = m_DirtyBlas[i];
                    if (blas.refCount > 0 && !blas.built)
                        BuildBlasEntry(blas, cmd);
                }
                m_DirtyBlas.Clear();
            }

            if (!m_TlasDirty)
                return;
            m_TlasDirty = false;

            if (m_ActiveInstanceCount <= 0)
            {
                m_BuiltInstanceCount = 0;
                return;
            }

            if (m_InstancesScratch.Length < m_ActiveInstanceCount)
            {
                int newCap = Utils.NextPowerOfTwo(m_ActiveInstanceCount);
                m_InstancesScratch = new RRInstance[newCap];
                m_InstanceBoundsScratch = new RRAabb[newCap];
            }

            int count = 0;
            int slotCount = m_Slots.Count;
            for (int i = 0; i < slotCount; i++)
            {
                InstanceSlot slot = m_Slots[i];
                if (!slot.active || slot.blas == null || !slot.blas.built)
                    continue;

                BlasEntry blas = slot.blas;
                Matrix4x4 worldToLocal = slot.localToWorld.inverse;

                // Negative-determinant transforms invert triangle winding in world space.
                uint instFlags = slot.localToWorld.determinant < 0f ? (slot.flags ^ 2u) : slot.flags;

                m_InstancesScratch[count] = new RRInstance
                {
                    worldToLocal = worldToLocal.transpose,
                    blasRootNodeIndex = (uint)blas.nodeAlloc.block.offset,
                    blasVertexOffset = (uint)blas.vertexAlloc.block.offset,
                    blasTriangleOffset = (uint)blas.triangleAlloc.block.offset,
                    instanceID = slot.instanceID,
                    mask = slot.mask,
                    flags = instFlags
                };
                m_InstanceBoundsScratch[count] = TransformAabb(in blas.rootBounds, in slot.localToWorld);
                count++;
            }

            m_BuiltInstanceCount = count;
            if (count == 0)
                return;

            int tlasNodeCount = m_Api.TopLevelBuilder.BuildTopLevelBvh(
                m_InstancesScratch,
                m_InstanceBoundsScratch,
                count,
                ref m_TlasNodesScratch);

            EnsureBufferCapacity(ref m_TlasNodesBuffer, tlasNodeCount, Marshal.SizeOf<RRBvhNode>());
            EnsureBufferCapacity(ref m_InstancesBuffer, count, Marshal.SizeOf<RRInstance>());

            if (cmd != null)
            {
                cmd.SetBufferData(m_TlasNodesBuffer, m_TlasNodesScratch, 0, 0, tlasNodeCount);
                cmd.SetBufferData(m_InstancesBuffer, m_InstancesScratch, 0, 0, count);
            }
            else
            {
                m_TlasNodesBuffer.SetData(m_TlasNodesScratch, 0, 0, tlasNodeCount);
                m_InstancesBuffer.SetData(m_InstancesScratch, 0, 0, count);
            }
        }

        internal void Bind(CommandBuffer cmd, string name, ComputeShader shader, int kernelIndex)
        {
            if (m_Disposed || cmd == null || shader == null)
                return;

            cmd.SetComputeBufferParam(shader, kernelIndex, SID.g_URT_TlasNodes, m_TlasNodesBuffer);
            cmd.SetComputeBufferParam(shader, kernelIndex, SID.g_URT_Instances, m_InstancesBuffer);
            cmd.SetComputeBufferParam(shader, kernelIndex, SID.g_URT_BlasNodes, m_BlasNodesBuffer);
            cmd.SetComputeBufferParam(shader, kernelIndex, SID.g_URT_BlasVertices, m_BlasVerticesBuffer);
            cmd.SetComputeBufferParam(shader, kernelIndex, SID.g_URT_BlasTriangles, m_BlasTrianglesBuffer);
            cmd.SetComputeIntParam(shader, SID.g_URT_InstanceCount, m_BuiltInstanceCount);
        }

        private void PreGrowBlasBuffersForDirtyBatch()
        {
            long neededNodes = 0;
            long neededVerts = 0;
            long neededTris = 0;

            for (int i = 0; i < m_DirtyBlas.Count; i++)
            {
                BlasEntry b = m_DirtyBlas[i];
                if (b.refCount <= 0 || b.built || b.mesh == null)
                    continue;
                int tris = Math.Max(1, b.triangleCount);
                neededNodes += tris * 2L;
                neededVerts += Math.Max(1, b.mesh.vertexCount);
                neededTris += tris;
            }

            if (neededNodes > m_BlasNodeAllocator.freeElementsCount)
            {
                int target = Utils.NextPowerOfTwo((int)Math.Min(int.MaxValue, (long)m_BlasNodeAllocator.capacity + neededNodes));
                GrowBlasBufferPreservingContents(ref m_BlasNodesBuffer, ref m_BlasNodeAllocator, target, Marshal.SizeOf<RRBvhNode>());
            }
            if (neededVerts > m_BlasVertexAllocator.freeElementsCount)
            {
                int target = Utils.NextPowerOfTwo((int)Math.Min(int.MaxValue, (long)m_BlasVertexAllocator.capacity + neededVerts));
                GrowBlasBufferPreservingContents(ref m_BlasVerticesBuffer, ref m_BlasVertexAllocator, target, sizeof(float) * 3);
            }
            if (neededTris > m_BlasTriangleAllocator.freeElementsCount)
            {
                int target = Utils.NextPowerOfTwo((int)Math.Min(int.MaxValue, (long)m_BlasTriangleAllocator.capacity + neededTris));
                GrowBlasBufferPreservingContents(ref m_BlasTrianglesBuffer, ref m_BlasTriangleAllocator, target, Marshal.SizeOf<RRTriangleIndices>());
            }
        }

        private void BuildBlasEntry(BlasEntry blas, CommandBuffer cmd)
        {
            Mesh mesh = blas.mesh;
            if (mesh == null)
                return;

            m_MeshVertsScratch.Clear();
            m_MeshIndicesScratch.Clear();
            mesh.GetVertices(m_MeshVertsScratch);
            if (blas.subMeshIndex >= 0 && blas.subMeshIndex < mesh.subMeshCount &&
                mesh.GetTopology(blas.subMeshIndex) == MeshTopology.Triangles)
            {
                mesh.GetTriangles(m_MeshIndicesScratch, blas.subMeshIndex);
            }

            int vertCount = m_MeshVertsScratch.Count;
            int triCount = m_MeshIndicesScratch.Count / 3;
            blas.triangleCount = triCount;

            if (vertCount > 0)
            {
                if (m_VertArrayScratch.Length < vertCount)
                    m_VertArrayScratch = new Vector3[Utils.NextPowerOfTwo(vertCount)];
                for (int i = 0; i < vertCount; i++)
                    m_VertArrayScratch[i] = m_MeshVertsScratch[i];
            }

            if (triCount > 0)
            {
                if (m_TriArrayScratch.Length < triCount)
                    m_TriArrayScratch = new RRTriangleIndices[Utils.NextPowerOfTwo(triCount)];

                for (int t = 0; t < triCount; t++)
                {
                    int b = t * 3;
                    m_TriArrayScratch[t] = new RRTriangleIndices
                    {
                        i0 = (uint)m_MeshIndicesScratch[b],
                        i1 = (uint)m_MeshIndicesScratch[b + 1],
                        i2 = (uint)m_MeshIndicesScratch[b + 2],
                        originalPrimitiveIndex = (uint)t
                    };
                }
            }

            int nodeCount = m_Api.BottomLevelBuilder.BuildTriangleBvh(
                m_VertArrayScratch,
                m_TriArrayScratch,
                triCount,
                ref m_BlasNodesScratch,
                out RRAabb rootBounds);

            blas.rootBounds = rootBounds;

            int allocVerts = Math.Max(1, vertCount);
            int allocTris = Math.Max(1, triCount);

            blas.nodeAlloc = AllocateBlasBlock(ref m_BlasNodesBuffer, ref m_BlasNodeAllocator, nodeCount, Marshal.SizeOf<RRBvhNode>());
            blas.vertexAlloc = AllocateBlasBlock(ref m_BlasVerticesBuffer, ref m_BlasVertexAllocator, allocVerts, sizeof(float) * 3);
            blas.triangleAlloc = AllocateBlasBlock(ref m_BlasTrianglesBuffer, ref m_BlasTriangleAllocator, allocTris, Marshal.SizeOf<RRTriangleIndices>());
            blas.built = true;

            if (cmd != null)
            {
                cmd.SetBufferData(m_BlasNodesBuffer, m_BlasNodesScratch, 0, blas.nodeAlloc.block.offset, nodeCount);
                if (vertCount > 0)
                    cmd.SetBufferData(m_BlasVerticesBuffer, m_VertArrayScratch, 0, blas.vertexAlloc.block.offset, vertCount);
                if (triCount > 0)
                    cmd.SetBufferData(m_BlasTrianglesBuffer, m_TriArrayScratch, 0, blas.triangleAlloc.block.offset, triCount);
            }
            else
            {
                m_BlasNodesBuffer.SetData(m_BlasNodesScratch, 0, blas.nodeAlloc.block.offset, nodeCount);
                if (vertCount > 0)
                    m_BlasVerticesBuffer.SetData(m_VertArrayScratch, 0, blas.vertexAlloc.block.offset, vertCount);
                if (triCount > 0)
                    m_BlasTrianglesBuffer.SetData(m_TriArrayScratch, 0, blas.triangleAlloc.block.offset, triCount);
            }
        }

        private BlockAllocator.Allocation AllocateBlasBlock(
            ref GraphicsBuffer buffer,
            ref BlockAllocator allocator,
            int count,
            int stride)
        {
            BlockAllocator.Allocation alloc = allocator.Allocate(count);
            if (alloc.valid)
                return alloc;

            int target = Utils.NextPowerOfTwo(Math.Max(allocator.capacity * 2, allocator.capacity + count));
            GrowBlasBufferPreservingContents(ref buffer, ref allocator, target, stride);
            return allocator.Allocate(count);
        }

        private void GrowBlasBufferPreservingContents(
            ref GraphicsBuffer buffer,
            ref BlockAllocator allocator,
            int newCapacity,
            int stride)
        {
            int actualNewCap = allocator.Grow(newCapacity);
            if (buffer != null && buffer.count >= actualNewCap)
                return;

            GraphicsBuffer oldBuf = buffer;
            GraphicsBuffer newBuf = GraphicsHelpers.AllocateStructuredBuffer(actualNewCap, stride);
            buffer = newBuf;

            if (oldBuf != null && m_CopyBuffer != null && SystemInfo.supportsComputeShaders)
            {
                int oldDwords = oldBuf.count * (stride / 4);
                using (var copyCmd = new CommandBuffer())
                {
                    GraphicsHelpers.CopyBuffer(copyCmd, m_CopyBuffer, oldBuf, 0, newBuf, 0, oldDwords);
                    Graphics.ExecuteCommandBuffer(copyCmd);
                }
                oldBuf.Dispose();
                return;
            }

            oldBuf?.Dispose();
            // Fallback when CopyBuffer shader is unavailable: mark previously-built BLASes dirty.
            foreach (var kv in m_BlasMap)
            {
                BlasEntry existing = kv.Value;
                if (existing.built && existing.refCount > 0)
                {
                    if (existing.nodeAlloc.valid) m_BlasNodeAllocator.FreeAllocation(in existing.nodeAlloc);
                    if (existing.vertexAlloc.valid) m_BlasVertexAllocator.FreeAllocation(in existing.vertexAlloc);
                    if (existing.triangleAlloc.valid) m_BlasTriangleAllocator.FreeAllocation(in existing.triangleAlloc);
                    existing.nodeAlloc = BlockAllocator.Allocation.Invalid;
                    existing.vertexAlloc = BlockAllocator.Allocation.Invalid;
                    existing.triangleAlloc = BlockAllocator.Allocation.Invalid;
                    existing.built = false;
                    m_DirtyBlas.Add(existing);
                }
            }
        }

        private void ReleaseBlas(BlasEntry blas)
        {
            if (blas.nodeAlloc.valid) m_BlasNodeAllocator.FreeAllocation(in blas.nodeAlloc);
            if (blas.vertexAlloc.valid) m_BlasVertexAllocator.FreeAllocation(in blas.vertexAlloc);
            if (blas.triangleAlloc.valid) m_BlasTriangleAllocator.FreeAllocation(in blas.triangleAlloc);
            blas.nodeAlloc = BlockAllocator.Allocation.Invalid;
            blas.vertexAlloc = BlockAllocator.Allocation.Invalid;
            blas.triangleAlloc = BlockAllocator.Allocation.Invalid;
            blas.built = false;
            blas.mesh = null;
        }

        private static void EnsureBufferCapacity(ref GraphicsBuffer buffer, int neededCount, int stride)
        {
            int safeCount = Math.Max(1, neededCount);
            if (buffer != null && buffer.count >= safeCount)
                return;

            buffer?.Dispose();
            buffer = GraphicsHelpers.AllocateStructuredBuffer(Utils.NextPowerOfTwo(safeCount), stride);
        }

        private static RRAabb TransformAabb(in RRAabb local, in Matrix4x4 m)
        {
            if (local.min.x > local.max.x)
                return new RRAabb { min = Vector3.zero, max = Vector3.zero };

            RRAabb world = RRAabb.Empty;
            Vector3 mn = local.min;
            Vector3 mx = local.max;

            world.Encapsulate(m.MultiplyPoint3x4(new Vector3(mn.x, mn.y, mn.z)));
            world.Encapsulate(m.MultiplyPoint3x4(new Vector3(mx.x, mn.y, mn.z)));
            world.Encapsulate(m.MultiplyPoint3x4(new Vector3(mn.x, mx.y, mn.z)));
            world.Encapsulate(m.MultiplyPoint3x4(new Vector3(mx.x, mx.y, mn.z)));
            world.Encapsulate(m.MultiplyPoint3x4(new Vector3(mn.x, mn.y, mx.z)));
            world.Encapsulate(m.MultiplyPoint3x4(new Vector3(mx.x, mn.y, mx.z)));
            world.Encapsulate(m.MultiplyPoint3x4(new Vector3(mn.x, mx.y, mx.z)));
            world.Encapsulate(m.MultiplyPoint3x4(new Vector3(mx.x, mx.y, mx.z)));

            if (world.min.x > world.max.x)
                return new RRAabb { min = Vector3.zero, max = Vector3.zero };
            return world;
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

            ClearInstances();

            m_BlasNodesBuffer?.Dispose();
            m_BlasNodesBuffer = null;
            m_BlasVerticesBuffer?.Dispose();
            m_BlasVerticesBuffer = null;
            m_BlasTrianglesBuffer?.Dispose();
            m_BlasTrianglesBuffer = null;
            m_TlasNodesBuffer?.Dispose();
            m_TlasNodesBuffer = null;
            m_InstancesBuffer?.Dispose();
            m_InstancesBuffer = null;

            m_BlasNodeAllocator.Dispose();
            m_BlasVertexAllocator.Dispose();
            m_BlasTriangleAllocator.Dispose();

            m_Counter?.Dec();
        }
    }
}
