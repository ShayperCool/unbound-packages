using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    public sealed class GeometryPool : IDisposable
    {
        private sealed class PoolEntry
        {
            public bool valid;
            public uint refCount;
            public int meshInstanceId;
            public Mesh mesh;
            public bool dirty;
            public BlockAllocator.Allocation meshChunkTableAlloc;
            public GeometryPoolSubmeshData[] submeshes;
        }

        private readonly ComputeShader m_Kernels;
        private readonly ComputeShader m_CopyBuffer;

        private GraphicsBuffer m_GlobalVertexBuffer;
        private GraphicsBuffer m_GlobalIndexBuffer;
        private GraphicsBuffer m_GlobalMeshChunkTableEntryBuffer;

        private BlockAllocator m_VertexAllocator;
        private BlockAllocator m_IndexAllocator;
        private BlockAllocator m_ChunkTableAllocator;

        private readonly List<PoolEntry> m_Entries = new List<PoolEntry>(64);
        private readonly Stack<int> m_FreeSlots = new Stack<int>(32);
        private readonly Dictionary<int, GeometryPoolHandle> m_MeshIdToHandle = new Dictionary<int, GeometryPoolHandle>(64);
        private readonly List<int> m_DirtyHandles = new List<int>(32);

        // Reusable CPU scratch buffers to minimize GC pressure during uploads.
        private GeometryPoolVertex[] m_VertexScratch = Array.Empty<GeometryPoolVertex>();
        private uint[] m_IndexScratch = Array.Empty<uint>();
        private GeoPoolMeshChunk[] m_ChunkScratch = Array.Empty<GeoPoolMeshChunk>();
        private readonly List<Vector3> m_PosList = new List<Vector3>(256);
        private readonly List<Vector3> m_NormList = new List<Vector3>(256);
        private readonly List<Vector2> m_Uv0List = new List<Vector2>(256);
        private readonly List<Vector2> m_Uv1List = new List<Vector2>(256);
        private readonly List<int> m_TriList = new List<int>(512);

        private bool m_Disposed;

        public GraphicsBuffer globalVertexBuffer => m_GlobalVertexBuffer;
        public GraphicsBuffer globalIndexBuffer => m_GlobalIndexBuffer;
        public GraphicsBuffer globalMeshChunkTableEntryBuffer => m_GlobalMeshChunkTableEntryBuffer;
        public int globalVertexBufferStrideInBytes => GeometryPoolVertex.StrideInBytes;

        public GeometryPool(in GeometryPoolDesc desc, ComputeShader geometryPoolKernels, ComputeShader copyBuffer)
        {
            m_Kernels = geometryPoolKernels;
            m_CopyBuffer = copyBuffer;

            int vertexCapacity = Math.Max(64, desc.vertexPoolByteSize / GeometryPoolVertex.StrideInBytes);
            int indexCapacity = Math.Max(192, desc.indexPoolByteSize / sizeof(uint));
            int chunkStride = Marshal.SizeOf<GeoPoolMeshChunk>();
            int chunkCapacity = Math.Max(16, desc.meshChunkTablesByteSize / chunkStride);

            m_VertexAllocator = new BlockAllocator();
            m_VertexAllocator.Initialize(vertexCapacity);
            m_IndexAllocator = new BlockAllocator();
            m_IndexAllocator.Initialize(indexCapacity);
            m_ChunkTableAllocator = new BlockAllocator();
            m_ChunkTableAllocator.Initialize(chunkCapacity);

            m_GlobalVertexBuffer = GraphicsHelpers.AllocateStructuredBuffer(vertexCapacity, GeometryPoolVertex.StrideInBytes);
            m_GlobalIndexBuffer = GraphicsHelpers.AllocateStructuredBuffer(indexCapacity, sizeof(uint));
            m_GlobalMeshChunkTableEntryBuffer = GraphicsHelpers.AllocateStructuredBuffer(chunkCapacity, chunkStride);
        }

        public bool Register(Mesh mesh, out GeometryPoolHandle outHandle)
        {
            var desc = new GeometryPoolEntryDesc { mesh = mesh };
            return Register(in desc, out outHandle);
        }

        public bool Register(in GeometryPoolEntryDesc desc, out GeometryPoolHandle outHandle)
        {
            Mesh mesh = desc.mesh;
            if (m_Disposed || mesh == null || mesh.subMeshCount <= 0)
            {
                outHandle = GeometryPoolHandle.Invalid;
                return false;
            }

            int meshId = mesh.GetInstanceID();
            if (m_MeshIdToHandle.TryGetValue(meshId, out GeometryPoolHandle existing))
            {
                PoolEntry existingEntry = m_Entries[existing.index];
                if (existingEntry.valid)
                {
                    existingEntry.refCount++;
                    outHandle = existing;
                    return true;
                }
            }

            int subMeshCount = mesh.subMeshCount;
            int totalVerts = mesh.vertexCount;

            BlockAllocator.Allocation chunkAlloc = AllocateChunks(subMeshCount);
            if (!chunkAlloc.valid)
            {
                outHandle = GeometryPoolHandle.Invalid;
                return false;
            }

            // Allocate a shared vertex slice for all submeshes of this mesh, and per-submesh index slices.
            BlockAllocator.Allocation sharedVertAlloc = AllocateVertices(Math.Max(1, totalVerts));
            if (!sharedVertAlloc.valid)
            {
                m_ChunkTableAllocator.FreeAllocation(in chunkAlloc);
                outHandle = GeometryPoolHandle.Invalid;
                return false;
            }

            var submeshes = new GeometryPoolSubmeshData[subMeshCount];
            for (int s = 0; s < subMeshCount; s++)
            {
                int idxCount = mesh.GetTopology(s) == MeshTopology.Triangles ? (int)mesh.GetIndexCount(s) : 0;
                BlockAllocator.Allocation idxAlloc = AllocateIndices(Math.Max(1, idxCount));
                if (!idxAlloc.valid)
                {
                    for (int prev = 0; prev < s; prev++)
                        m_IndexAllocator.FreeAllocation(in submeshes[prev].indexAlloc);
                    m_VertexAllocator.FreeAllocation(in sharedVertAlloc);
                    m_ChunkTableAllocator.FreeAllocation(in chunkAlloc);
                    outHandle = GeometryPoolHandle.Invalid;
                    return false;
                }

                submeshes[s] = new GeometryPoolSubmeshData
                {
                    vertexAlloc = sharedVertAlloc,
                    indexAlloc = idxAlloc,
                    submeshIndex = s,
                    chunkInfo = new GeoPoolMeshChunk
                    {
                        vertexOffset = (uint)sharedVertAlloc.block.offset,
                        indexOffset = (uint)idxAlloc.block.offset,
                        vertexCount = (uint)totalVerts,
                        indexCount = (uint)idxCount,
                        flags = 0u
                    }
                };
            }

            int slotIndex;
            PoolEntry entry;
            if (m_FreeSlots.Count > 0)
            {
                slotIndex = m_FreeSlots.Pop();
                entry = m_Entries[slotIndex];
            }
            else
            {
                slotIndex = m_Entries.Count;
                entry = new PoolEntry();
                m_Entries.Add(entry);
            }

            entry.valid = true;
            entry.refCount = 1u;
            entry.meshInstanceId = meshId;
            entry.mesh = mesh;
            entry.dirty = true;
            entry.meshChunkTableAlloc = chunkAlloc;
            entry.submeshes = submeshes;

            outHandle = new GeometryPoolHandle { index = slotIndex };
            m_MeshIdToHandle[meshId] = outHandle;
            m_DirtyHandles.Add(slotIndex);
            return true;
        }

        public void Unregister(GeometryPoolHandle handle)
        {
            if (m_Disposed || !handle.valid || handle.index >= m_Entries.Count)
                return;

            PoolEntry entry = m_Entries[handle.index];
            if (!entry.valid)
                return;

            if (entry.refCount > 1u)
            {
                entry.refCount--;
                return;
            }

            entry.refCount = 0u;
            entry.valid = false;
            entry.dirty = false;
            m_MeshIdToHandle.Remove(entry.meshInstanceId);

            if (entry.submeshes != null && entry.submeshes.Length > 0)
            {
                // Shared vertex allocation freed once.
                m_VertexAllocator.FreeAllocation(in entry.submeshes[0].vertexAlloc);
                for (int i = 0; i < entry.submeshes.Length; i++)
                    m_IndexAllocator.FreeAllocation(in entry.submeshes[i].indexAlloc);
            }

            m_ChunkTableAllocator.FreeAllocation(in entry.meshChunkTableAlloc);
            entry.mesh = null;
            entry.submeshes = null;
            entry.meshChunkTableAlloc = BlockAllocator.Allocation.Invalid;
            m_FreeSlots.Push(handle.index);
        }

        public GeometryPoolHandle GetHandle(Mesh mesh)
        {
            if (mesh == null)
                return GeometryPoolHandle.Invalid;
            return m_MeshIdToHandle.TryGetValue(mesh.GetInstanceID(), out GeometryPoolHandle h)
                ? h
                : GeometryPoolHandle.Invalid;
        }

        public GeometryPoolEntryInfo GetEntryInfo(GeometryPoolHandle handle)
        {
            if (!handle.valid || handle.index >= m_Entries.Count)
                return default;

            PoolEntry entry = m_Entries[handle.index];
            return new GeometryPoolEntryInfo
            {
                valid = entry.valid,
                refCount = entry.refCount,
                mesh = entry.mesh
            };
        }

        public GeometryPoolEntryGeomAllocation GetEntryGeomAllocation(GeometryPoolHandle handle)
        {
            if (!handle.valid || handle.index >= m_Entries.Count)
                return default;

            PoolEntry entry = m_Entries[handle.index];
            if (!entry.valid)
                return default;

            return new GeometryPoolEntryGeomAllocation
            {
                valid = true,
                meshChunkTableAlloc = entry.meshChunkTableAlloc,
                meshChunks = entry.submeshes
            };
        }

        public int GetInstanceGeometryIndex(Mesh mesh)
        {
            GeometryPoolHandle handle = GetHandle(mesh);
            if (!handle.valid)
                return -1;
            return m_Entries[handle.index].meshChunkTableAlloc.block.offset;
        }

        public uint GetSubMeshGeometryIndex(GeometryPoolHandle handle, int subMeshIndex)
        {
            if (!handle.valid || handle.index >= m_Entries.Count)
                return 0u;
            PoolEntry entry = m_Entries[handle.index];
            if (!entry.valid)
                return 0u;
            int clamped = subMeshIndex >= 0 && subMeshIndex < entry.submeshes.Length ? subMeshIndex : 0;
            return (uint)(entry.meshChunkTableAlloc.block.offset + clamped);
        }

        public void SendGpuCommands()
        {
            if (m_Disposed || m_DirtyHandles.Count == 0)
                return;

            for (int d = 0; d < m_DirtyHandles.Count; d++)
            {
                int slot = m_DirtyHandles[d];
                if (slot < 0 || slot >= m_Entries.Count)
                    continue;
                PoolEntry entry = m_Entries[slot];
                if (!entry.valid || !entry.dirty || entry.mesh == null)
                    continue;

                UploadEntryToGpu(entry);
                entry.dirty = false;
            }

            m_DirtyHandles.Clear();
        }

        private void UploadEntryToGpu(PoolEntry entry)
        {
            Mesh mesh = entry.mesh;
            m_PosList.Clear();
            m_NormList.Clear();
            m_Uv0List.Clear();
            m_Uv1List.Clear();

            mesh.GetVertices(m_PosList);
            mesh.GetNormals(m_NormList);
            mesh.GetUVs(0, m_Uv0List);
            mesh.GetUVs(1, m_Uv1List);

            int vertCount = m_PosList.Count;
            bool hasNorm = m_NormList.Count == vertCount && vertCount > 0;
            bool hasUv0 = m_Uv0List.Count == vertCount && vertCount > 0;
            bool hasUv1 = m_Uv1List.Count == vertCount && vertCount > 0;
            uint flags = (hasNorm ? 1u : 0u) | (hasUv0 ? 2u : 0u) | (hasUv1 ? 4u : 0u);

            if (vertCount > 0)
            {
                if (m_VertexScratch.Length < vertCount)
                    m_VertexScratch = new GeometryPoolVertex[Utils.NextPowerOfTwo(vertCount)];

                for (int i = 0; i < vertCount; i++)
                {
                    m_VertexScratch[i] = new GeometryPoolVertex
                    {
                        position = m_PosList[i],
                        normal = hasNorm ? m_NormList[i] : Vector3.up,
                        uv0 = hasUv0 ? m_Uv0List[i] : Vector2.zero,
                        uv1 = hasUv1 ? m_Uv1List[i] : Vector2.zero
                    };
                }

                int dstVertOffset = entry.submeshes[0].vertexAlloc.block.offset;
                m_GlobalVertexBuffer.SetData(m_VertexScratch, 0, dstVertOffset, vertCount);
            }

            int subCount = entry.submeshes.Length;
            if (m_ChunkScratch.Length < subCount)
                m_ChunkScratch = new GeoPoolMeshChunk[Utils.NextPowerOfTwo(subCount)];

            for (int s = 0; s < subCount; s++)
            {
                ref GeometryPoolSubmeshData sub = ref entry.submeshes[s];
                m_TriList.Clear();
                if (s < mesh.subMeshCount && mesh.GetTopology(s) == MeshTopology.Triangles)
                    mesh.GetTriangles(m_TriList, s);
                int idxCount = m_TriList.Count;

                if (idxCount > 0)
                {
                    if (m_IndexScratch.Length < idxCount)
                        m_IndexScratch = new uint[Utils.NextPowerOfTwo(idxCount)];

                    for (int i = 0; i < idxCount; i++)
                        m_IndexScratch[i] = (uint)m_TriList[i];

                    m_GlobalIndexBuffer.SetData(m_IndexScratch, 0, sub.indexAlloc.block.offset, idxCount);
                }

                sub.chunkInfo.flags = flags;
                sub.chunkInfo.vertexCount = (uint)vertCount;
                sub.chunkInfo.indexCount = (uint)idxCount;
                m_ChunkScratch[s] = sub.chunkInfo;
            }

            m_GlobalMeshChunkTableEntryBuffer.SetData(m_ChunkScratch, 0, entry.meshChunkTableAlloc.block.offset, subCount);
        }

        private BlockAllocator.Allocation AllocateVertices(int count)
        {
            BlockAllocator.Allocation alloc = m_VertexAllocator.Allocate(count);
            if (alloc.valid)
                return alloc;

            alloc = m_VertexAllocator.GrowAndAllocate(count, out int _, out int newCap);
            if (!alloc.valid)
                return BlockAllocator.Allocation.Invalid;

            ReallocateBufferAndMarkAllDirty(ref m_GlobalVertexBuffer, newCap, GeometryPoolVertex.StrideInBytes);
            return alloc;
        }

        private BlockAllocator.Allocation AllocateIndices(int count)
        {
            BlockAllocator.Allocation alloc = m_IndexAllocator.Allocate(count);
            if (alloc.valid)
                return alloc;

            alloc = m_IndexAllocator.GrowAndAllocate(count, out int _, out int newCap);
            if (!alloc.valid)
                return BlockAllocator.Allocation.Invalid;

            ReallocateBufferAndMarkAllDirty(ref m_GlobalIndexBuffer, newCap, sizeof(uint));
            return alloc;
        }

        private BlockAllocator.Allocation AllocateChunks(int count)
        {
            BlockAllocator.Allocation alloc = m_ChunkTableAllocator.Allocate(count);
            if (alloc.valid)
                return alloc;

            alloc = m_ChunkTableAllocator.GrowAndAllocate(count, out int _, out int newCap);
            if (!alloc.valid)
                return BlockAllocator.Allocation.Invalid;

            ReallocateBufferAndMarkAllDirty(ref m_GlobalMeshChunkTableEntryBuffer, newCap, Marshal.SizeOf<GeoPoolMeshChunk>());
            return alloc;
        }

        private void ReallocateBufferAndMarkAllDirty(ref GraphicsBuffer buffer, int newCount, int stride)
        {
            GraphicsBuffer oldBuf = buffer;
            GraphicsBuffer newBuf = GraphicsHelpers.AllocateStructuredBuffer(newCount, stride);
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
            for (int i = 0; i < m_Entries.Count; i++)
            {
                PoolEntry e = m_Entries[i];
                if (e.valid && !e.dirty)
                {
                    e.dirty = true;
                    m_DirtyHandles.Add(i);
                }
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

            m_GlobalVertexBuffer?.Dispose();
            m_GlobalVertexBuffer = null;
            m_GlobalIndexBuffer?.Dispose();
            m_GlobalIndexBuffer = null;
            m_GlobalMeshChunkTableEntryBuffer?.Dispose();
            m_GlobalMeshChunkTableEntryBuffer = null;

            m_VertexAllocator.Dispose();
            m_IndexAllocator.Dispose();
            m_ChunkTableAllocator.Dispose();

            m_Entries.Clear();
            m_FreeSlots.Clear();
            m_MeshIdToHandle.Clear();
            m_DirtyHandles.Clear();
        }
    }
}
