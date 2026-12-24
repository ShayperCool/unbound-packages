// Clean-room 3D brick pool texture allocator and CPU chunk uploader for APV.
// Matches SPEC_V8_3D.md Section 2.1.2 & 2.1.3.
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    internal partial class ProbeBrickPool
    {
        internal const int kBrickCellCount = 3;
        internal const int kBrickProbeCountPerDim = kBrickCellCount + 1; // 4
        internal const int kBrickProbeCountTotal = kBrickProbeCountPerDim * kBrickProbeCountPerDim * kBrickProbeCountPerDim; // 64
        internal const int kChunkSizeInBricks = 128;
        internal const int kChunkProbeCountPerDim = kChunkSizeInBricks * kBrickProbeCountPerDim; // 512
        internal const int kMaxPoolWidth = 2048;

        internal struct BrickChunkAlloc
        {
            public int x;
            public int y;
            public int z;

            internal int flattenIndex(int sx, int sy) => z * (sx * sy) + y * sx + x;
        }

        internal struct DataLocation
        {
            internal RenderTexture TexL0_L1rx;
            internal RenderTexture TexL1_G_ry;
            internal RenderTexture TexL1_B_rz;
            internal RenderTexture TexL2_0;
            internal RenderTexture TexL2_1;
            internal RenderTexture TexL2_2;
            internal RenderTexture TexL2_3;
            internal RenderTexture TexValidity;
            internal RenderTexture TexSkyOcclusion;
            internal RenderTexture TexSkyShadingDirectionIndices;
            internal RenderTexture TexProbeOcclusion;
            internal int width;
            internal int height;
            internal int depth;

            internal void Cleanup()
            {
                ReleaseRT(ref TexL0_L1rx);
                ReleaseRT(ref TexL1_G_ry);
                ReleaseRT(ref TexL1_B_rz);
                ReleaseRT(ref TexL2_0);
                ReleaseRT(ref TexL2_1);
                ReleaseRT(ref TexL2_2);
                ReleaseRT(ref TexL2_3);
                ReleaseRT(ref TexValidity);
                ReleaseRT(ref TexSkyOcclusion);
                ReleaseRT(ref TexSkyShadingDirectionIndices);
                ReleaseRT(ref TexProbeOcclusion);
                width = height = depth = 0;
            }

            private static void ReleaseRT(ref RenderTexture rt)
            {
                if (rt != null)
                {
                    rt.Release();
                    CoreUtils.Destroy(rt);
                    rt = null;
                }
            }
        }

        private DataLocation m_Pool;
        private readonly Stack<BrickChunkAlloc> m_FreeList = new Stack<BrickChunkAlloc>();
        private BrickChunkAlloc m_NextFreeChunk;
        private int m_AvailableChunkCount;
        private int m_TotalChunkCount;
        private ProbeVolumeSHBands m_SHBands;
        private bool m_ContainsValidity;
        private bool m_MultiLayerValidity;
        private bool m_ContainsProbeOcclusion;
        private bool m_ContainsSkyOcclusion;
        private bool m_ContainsSkyShadingDirection;
        private int m_EstimatedVMemCost;

        private const int kMaxBatchChunks = 128;

        private struct PendingChunkCopy
        {
            public BrickChunkAlloc dst;
            public NativeArray<byte> bytes;
            public int startByteOffset;
            public int chunkByteSize;
        }

        private sealed class ChannelUploadBatch
        {
            public readonly GraphicsFormat stagingFormat;
            public readonly int bytesPerTexel;
            public readonly string name;
            public readonly List<PendingChunkCopy> ops = new List<PendingChunkCopy>(64);
            public readonly List<Texture3D> stagingPool = new List<Texture3D>(4);
            public readonly List<byte[]> scratchBuffers = new List<byte[]>(4);
            public int poolCursor;
            public int lastFlushFrame = -1;

            public ChannelUploadBatch(GraphicsFormat format, int bpp, string batchName)
            {
                stagingFormat = format;
                bytesPerTexel = bpp;
                name = batchName;
            }

            public void Queue(BrickChunkAlloc dst, NativeArray<byte> bytes, int startByteOffset, int chunkByteSize)
            {
                int expectedBytes = kChunkProbeCountPerDim * kBrickProbeCountPerDim * kBrickProbeCountPerDim * bytesPerTexel;
                if (!bytes.IsCreated || startByteOffset < 0 || chunkByteSize < expectedBytes || (long)startByteOffset + expectedBytes > bytes.Length)
                    return;
                ops.Add(new PendingChunkCopy
                {
                    dst = dst,
                    bytes = bytes,
                    startByteOffset = startByteOffset,
                    chunkByteSize = chunkByteSize,
                });
            }

            public unsafe void Flush(RenderTexture destPool)
            {
                int totalOps = ops.Count;
                if (totalOps == 0 || destPool == null)
                {
                    ops.Clear();
                    return;
                }

                int currentFrame = Time.frameCount;
                if (currentFrame != lastFlushFrame)
                {
                    poolCursor = 0;
                    lastFlushFrame = currentFrame;
                }

                int sliceBytes = kChunkProbeCountPerDim * kBrickProbeCountPerDim * bytesPerTexel;
                int offset = 0;
                while (offset < totalOps)
                {
                    int batchCount = Math.Min(kMaxBatchChunks, totalOps - offset);
                    int stagingHeight = batchCount * kBrickProbeCountPerDim;
                    int totalBytes = batchCount * sliceBytes * kBrickProbeCountPerDim;

                    // Acquire a distinct Texture3D for every sub-batch within the same frame so
                    // Texture3D.Apply() never overwrites an earlier pending Graphics.CopyTexture.
                    Texture3D staging = AcquireStaging(stagingHeight);
                    byte[] packed = AcquireScratch(totalBytes);

                    fixed (byte* dstBase = packed)
                    {
                        for (int i = 0; i < batchCount; i++)
                        {
                            var op = ops[offset + i];
                            byte* srcBase = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(op.bytes) + op.startByteOffset;
                            for (int z = 0; z < kBrickProbeCountPerDim; z++)
                            {
                                byte* srcSlice = srcBase + z * sliceBytes;
                                byte* dstSlice = dstBase + (z * batchCount + i) * sliceBytes;
                                UnsafeUtility.MemCpy(dstSlice, srcSlice, sliceBytes);
                            }
                        }
                    }

                    staging.SetPixelData(packed, 0, 0);
                    staging.Apply(false, false);

                    for (int i = 0; i < batchCount; i++)
                    {
                        var dst = ops[offset + i].dst;
                        int srcY = i * kBrickProbeCountPerDim;
                        for (int z = 0; z < kBrickProbeCountPerDim; z++)
                        {
                            Graphics.CopyTexture(
                                staging, z, 0, 0, srcY, kChunkProbeCountPerDim, kBrickProbeCountPerDim,
                                destPool, dst.z + z, 0, dst.x, dst.y);
                        }
                    }

                    offset += batchCount;
                }

                ops.Clear();
            }

            private Texture3D AcquireStaging(int requiredHeight)
            {
                while (stagingPool.Count <= poolCursor)
                    stagingPool.Add(null);

                var tex = stagingPool[poolCursor];
                if (tex == null || tex.height != requiredHeight || tex.graphicsFormat != stagingFormat)
                {
                    if (tex != null)
                        CoreUtils.Destroy(tex);
                    tex = new Texture3D(kChunkProbeCountPerDim, requiredHeight, kBrickProbeCountPerDim, stagingFormat, TextureCreationFlags.None)
                    {
                        name = name,
                        filterMode = FilterMode.Point,
                        wrapMode = TextureWrapMode.Clamp,
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    stagingPool[poolCursor] = tex;
                }
                poolCursor++;
                return tex;
            }

            private byte[] AcquireScratch(int totalBytes)
            {
                int slot = poolCursor - 1;
                while (scratchBuffers.Count <= slot)
                    scratchBuffers.Add(null);
                var buf = scratchBuffers[slot];
                if (buf == null || buf.Length != totalBytes)
                {
                    buf = new byte[totalBytes];
                    scratchBuffers[slot] = buf;
                }
                return buf;
            }

            public void Cleanup()
            {
                ops.Clear();
                for (int i = 0; i < stagingPool.Count; i++)
                {
                    if (stagingPool[i] != null)
                        CoreUtils.Destroy(stagingPool[i]);
                }
                stagingPool.Clear();
                scratchBuffers.Clear();
                poolCursor = 0;
                lastFlushFrame = -1;
            }
        }

        // Batched per-channel staging uploaders so multiple chunks uploaded in the same frame never overwrite each other.
        private readonly ChannelUploadBatch m_BatchL0 = new ChannelUploadBatch(GraphicsFormat.R16G16B16A16_SFloat, 8, "APV_Staging_L0");
        private readonly ChannelUploadBatch m_BatchL1G = new ChannelUploadBatch(GraphicsFormat.R8G8B8A8_UNorm, 4, "APV_Staging_L1G");
        private readonly ChannelUploadBatch m_BatchL1B = new ChannelUploadBatch(GraphicsFormat.R8G8B8A8_UNorm, 4, "APV_Staging_L1B");
        private readonly ChannelUploadBatch m_BatchL2_0 = new ChannelUploadBatch(GraphicsFormat.R8G8B8A8_UNorm, 4, "APV_Staging_L2_0");
        private readonly ChannelUploadBatch m_BatchL2_1 = new ChannelUploadBatch(GraphicsFormat.R8G8B8A8_UNorm, 4, "APV_Staging_L2_1");
        private readonly ChannelUploadBatch m_BatchL2_2 = new ChannelUploadBatch(GraphicsFormat.R8G8B8A8_UNorm, 4, "APV_Staging_L2_2");
        private readonly ChannelUploadBatch m_BatchL2_3 = new ChannelUploadBatch(GraphicsFormat.R8G8B8A8_UNorm, 4, "APV_Staging_L2_3");
        private readonly ChannelUploadBatch m_BatchValidityR8 = new ChannelUploadBatch(GraphicsFormat.R8_UNorm, 1, "APV_Staging_ValR8");
        private readonly ChannelUploadBatch m_BatchValidityR32 = new ChannelUploadBatch(GraphicsFormat.R32_SFloat, 4, "APV_Staging_ValR32");
        private readonly ChannelUploadBatch m_BatchSkyOcc = new ChannelUploadBatch(GraphicsFormat.R16G16B16A16_SFloat, 8, "APV_Staging_SkyOcc");
        private readonly ChannelUploadBatch m_BatchSkyDir = new ChannelUploadBatch(GraphicsFormat.R8_UNorm, 1, "APV_Staging_SkyDir");
        private readonly ChannelUploadBatch m_BatchProbeOcc = new ChannelUploadBatch(GraphicsFormat.R8G8B8A8_UNorm, 4, "APV_Staging_ProbeOcc");
        private bool m_InUploadBatch;

        internal int estimatedVMemCost => m_EstimatedVMemCost;
        internal int availableChunkCount => m_AvailableChunkCount;
        internal int totalChunkCount => m_TotalChunkCount;
        internal Vector3Int poolDimensions => new Vector3Int(m_Pool.width, m_Pool.height, m_Pool.depth);
        internal DataLocation pool => m_Pool;

        internal ProbeBrickPool(
            ProbeVolumeTextureMemoryBudget memoryBudget,
            ProbeVolumeSHBands shBands,
            bool allocateValidityData = true,
            bool allocateRenderingLayerData = false,
            bool allocateSkyOcclusion = false,
            bool allocateSkyShadingData = false,
            bool allocateProbeOcclusionData = false)
        {
            m_SHBands = shBands;
            m_ContainsValidity = allocateValidityData;
            m_MultiLayerValidity = allocateRenderingLayerData;
            m_ContainsSkyOcclusion = allocateSkyOcclusion;
            m_ContainsSkyShadingDirection = allocateSkyShadingData;
            m_ContainsProbeOcclusion = allocateProbeOcclusionData;

            DerivePoolSizeFromBudget(memoryBudget, out int width, out int height, out int depth);
            m_Pool.width = width;
            m_Pool.height = height;
            m_Pool.depth = depth;

            int chunksX = width / kChunkProbeCountPerDim;
            int chunksY = height / kBrickProbeCountPerDim;
            int chunksZ = depth / kBrickProbeCountPerDim;
            m_TotalChunkCount = chunksX * chunksY * chunksZ;
            m_AvailableChunkCount = m_TotalChunkCount;
            m_NextFreeChunk = new BrickChunkAlloc { x = 0, y = 0, z = 0 };

            m_Pool.TexL0_L1rx = Create3DRT(width, height, depth, GraphicsFormat.R16G16B16A16_SFloat, "APV_L0_L1Rx");
            m_Pool.TexL1_G_ry = Create3DRT(width, height, depth, GraphicsFormat.R8G8B8A8_UNorm, "APV_L1G_L1Ry");
            m_Pool.TexL1_B_rz = Create3DRT(width, height, depth, GraphicsFormat.R8G8B8A8_UNorm, "APV_L1B_L1Rz");

            if (shBands == ProbeVolumeSHBands.SphericalHarmonicsL2)
            {
                m_Pool.TexL2_0 = Create3DRT(width, height, depth, GraphicsFormat.R8G8B8A8_UNorm, "APV_L2_0");
                m_Pool.TexL2_1 = Create3DRT(width, height, depth, GraphicsFormat.R8G8B8A8_UNorm, "APV_L2_1");
                m_Pool.TexL2_2 = Create3DRT(width, height, depth, GraphicsFormat.R8G8B8A8_UNorm, "APV_L2_2");
                m_Pool.TexL2_3 = Create3DRT(width, height, depth, GraphicsFormat.R8G8B8A8_UNorm, "APV_L2_3");
            }

            if (m_ContainsValidity)
            {
                var fmt = m_MultiLayerValidity ? GraphicsFormat.R32_SFloat : GraphicsFormat.R8_UNorm;
                m_Pool.TexValidity = Create3DRT(width, height, depth, fmt, "APV_Validity");
            }

            if (m_ContainsSkyOcclusion)
                m_Pool.TexSkyOcclusion = Create3DRT(width, height, depth, GraphicsFormat.R16G16B16A16_SFloat, "APV_SkyOcclusion");

            if (m_ContainsSkyShadingDirection)
                m_Pool.TexSkyShadingDirectionIndices = Create3DRT(width, height, depth, GraphicsFormat.R8_UNorm, "APV_SkyShadingDir");

            if (m_ContainsProbeOcclusion)
                m_Pool.TexProbeOcclusion = Create3DRT(width, height, depth, GraphicsFormat.R8G8B8A8_UNorm, "APV_ProbeOcclusion");

            RecomputeVMemCost();
        }

        internal void EnsureOptionalTextures(bool multiLayerValidity, bool skyOcclusion, bool skyShadingDir, bool probeOcclusion)
        {
            if (m_ContainsValidity && multiLayerValidity != m_MultiLayerValidity)
            {
                m_MultiLayerValidity = multiLayerValidity;
                if (m_Pool.TexValidity != null)
                {
                    m_Pool.TexValidity.Release();
                    CoreUtils.Destroy(m_Pool.TexValidity);
                }
                var fmt = m_MultiLayerValidity ? GraphicsFormat.R32_SFloat : GraphicsFormat.R8_UNorm;
                m_Pool.TexValidity = Create3DRT(m_Pool.width, m_Pool.height, m_Pool.depth, fmt, "APV_Validity");
            }

            if (skyOcclusion && m_Pool.TexSkyOcclusion == null)
            {
                m_ContainsSkyOcclusion = true;
                m_Pool.TexSkyOcclusion = Create3DRT(m_Pool.width, m_Pool.height, m_Pool.depth, GraphicsFormat.R16G16B16A16_SFloat, "APV_SkyOcclusion");
            }

            if (skyShadingDir && m_Pool.TexSkyShadingDirectionIndices == null)
            {
                m_ContainsSkyShadingDirection = true;
                m_Pool.TexSkyShadingDirectionIndices = Create3DRT(m_Pool.width, m_Pool.height, m_Pool.depth, GraphicsFormat.R8_UNorm, "APV_SkyShadingDir");
            }

            if (probeOcclusion && m_Pool.TexProbeOcclusion == null)
            {
                m_ContainsProbeOcclusion = true;
                m_Pool.TexProbeOcclusion = Create3DRT(m_Pool.width, m_Pool.height, m_Pool.depth, GraphicsFormat.R8G8B8A8_UNorm, "APV_ProbeOcclusion");
            }

            RecomputeVMemCost();
        }

        private static void DerivePoolSizeFromBudget(ProbeVolumeTextureMemoryBudget budget, out int width, out int height, out int depth)
        {
            width = kMaxPoolWidth; // 2048 = 4 chunks along X
            switch (budget)
            {
                case ProbeVolumeTextureMemoryBudget.MemoryBudgetHigh:
                    height = 64;
                    depth = 64; // 4 * 16 * 16 = 1024 chunks
                    break;
                case ProbeVolumeTextureMemoryBudget.MemoryBudgetMedium:
                    height = 64;
                    depth = 32; // 4 * 16 * 8 = 512 chunks
                    break;
                case ProbeVolumeTextureMemoryBudget.MemoryBudgetLow:
                default:
                    height = 32;
                    depth = 32; // 4 * 8 * 8 = 256 chunks
                    break;
            }
        }

        private static RenderTexture Create3DRT(int width, int height, int depth, GraphicsFormat format, string name)
        {
            var desc = new RenderTextureDescriptor(width, height, format, 0)
            {
                dimension = TextureDimension.Tex3D,
                volumeDepth = depth,
                useMipMap = false,
                autoGenerateMips = false,
                enableRandomWrite = false,
                msaaSamples = 1,
            };
            var rt = new RenderTexture(desc)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            rt.Create();
            return rt;
        }

        private void RecomputeVMemCost()
        {
            long voxels = (long)m_Pool.width * m_Pool.height * m_Pool.depth;
            long bytesPerVoxel = 8 + 4 + 4; // L0_L1Rx (8B) + L1G (4B) + L1B (4B)
            if (m_SHBands == ProbeVolumeSHBands.SphericalHarmonicsL2)
                bytesPerVoxel += 16; // 4 x 4B
            if (m_Pool.TexValidity != null)
                bytesPerVoxel += m_MultiLayerValidity ? 4 : 1;
            if (m_Pool.TexSkyOcclusion != null)
                bytesPerVoxel += 8;
            if (m_Pool.TexSkyShadingDirectionIndices != null)
                bytesPerVoxel += 1;
            if (m_Pool.TexProbeOcclusion != null)
                bytesPerVoxel += 4;

            long total = voxels * bytesPerVoxel;
            m_EstimatedVMemCost = total > int.MaxValue ? int.MaxValue : (int)total;
        }

        internal bool Allocate(int numberOfBrickChunks, List<BrickChunkAlloc> outAllocations)
        {
            if (numberOfBrickChunks <= 0)
                return true;
            if (numberOfBrickChunks > m_AvailableChunkCount)
                return false;

            while (numberOfBrickChunks > 0)
            {
                BrickChunkAlloc alloc;
                if (m_FreeList.Count > 0)
                {
                    alloc = m_FreeList.Pop();
                }
                else
                {
                    alloc = m_NextFreeChunk;
                    AdvanceNextFreeChunk();
                }
                outAllocations.Add(alloc);
                m_AvailableChunkCount--;
                numberOfBrickChunks--;
            }
            return true;
        }

        private void AdvanceNextFreeChunk()
        {
            m_NextFreeChunk.x += kChunkProbeCountPerDim;
            if (m_NextFreeChunk.x >= m_Pool.width)
            {
                m_NextFreeChunk.x = 0;
                m_NextFreeChunk.y += kBrickProbeCountPerDim;
                if (m_NextFreeChunk.y >= m_Pool.height)
                {
                    m_NextFreeChunk.y = 0;
                    m_NextFreeChunk.z += kBrickProbeCountPerDim;
                }
            }
        }

        internal void Deallocate(List<BrickChunkAlloc> allocations)
        {
            if (allocations == null)
                return;
            for (int i = 0; i < allocations.Count; i++)
            {
                m_FreeList.Push(allocations[i]);
                m_AvailableChunkCount++;
            }
        }

        internal void Clear()
        {
            m_FreeList.Clear();
            m_NextFreeChunk = new BrickChunkAlloc { x = 0, y = 0, z = 0 };
            m_AvailableChunkCount = m_TotalChunkCount;
        }

        internal void BeginUploadBatch()
        {
            m_InUploadBatch = true;
        }

        internal void EndUploadBatch()
        {
            m_InUploadBatch = false;
            FlushPendingUploads();
        }

        internal void FlushPendingUploads()
        {
            m_BatchL0.Flush(m_Pool.TexL0_L1rx);
            m_BatchL1G.Flush(m_Pool.TexL1_G_ry);
            m_BatchL1B.Flush(m_Pool.TexL1_B_rz);
            if (m_SHBands == ProbeVolumeSHBands.SphericalHarmonicsL2)
            {
                m_BatchL2_0.Flush(m_Pool.TexL2_0);
                m_BatchL2_1.Flush(m_Pool.TexL2_1);
                m_BatchL2_2.Flush(m_Pool.TexL2_2);
                m_BatchL2_3.Flush(m_Pool.TexL2_3);
            }
            if (m_Pool.TexValidity != null)
            {
                if (m_MultiLayerValidity)
                    m_BatchValidityR32.Flush(m_Pool.TexValidity);
                else
                    m_BatchValidityR8.Flush(m_Pool.TexValidity);
            }
            m_BatchSkyOcc.Flush(m_Pool.TexSkyOcclusion);
            m_BatchSkyDir.Flush(m_Pool.TexSkyShadingDirectionIndices);
            m_BatchProbeOcc.Flush(m_Pool.TexProbeOcclusion);
        }

        internal void UploadSHChunks(
            List<BrickChunkAlloc> destChunks,
            int shChunkCount,
            NativeArray<byte> shData,
            int shCellBaseOffset,
            int l0ChunkSize,
            int l1ChunkSize,
            NativeArray<byte> optionalL2Data,
            int l2CellBaseOffset,
            int l2ChunkSize,
            NativeArray<byte> sharedData,
            int sharedCellBaseOffset,
            int validityChunkSize,
            int skyOccChunkSize,
            int skyShadingDirChunkSize,
            NativeArray<byte> probeOccData,
            int probeOccBaseOffset,
            int probeOccChunkSize)
        {
            int count = Math.Min(shChunkCount, destChunks.Count);
            if (count <= 0)
                return;

            // Planar per-cell layout (SPEC_V8_3D.md 2.1.2):
            // CellData: [L0 x shChunkCount] [L1G x shChunkCount] [L1B x shChunkCount]
            int l0Base = shCellBaseOffset;
            int l1GBase = l0Base + l0ChunkSize * shChunkCount;
            int l1BBase = l1GBase + l1ChunkSize * shChunkCount;

            for (int c = 0; c < count; c++)
            {
                var dst = destChunks[c];
                if (shData.IsCreated)
                {
                    m_BatchL0.Queue(dst, shData, l0Base + c * l0ChunkSize, l0ChunkSize);
                    m_BatchL1G.Queue(dst, shData, l1GBase + c * l1ChunkSize, l1ChunkSize);
                    m_BatchL1B.Queue(dst, shData, l1BBase + c * l1ChunkSize, l1ChunkSize);
                }

                if (m_SHBands == ProbeVolumeSHBands.SphericalHarmonicsL2 && optionalL2Data.IsCreated && l2ChunkSize > 0)
                {
                    int l2_0Base = l2CellBaseOffset;
                    int l2_1Base = l2_0Base + l2ChunkSize * shChunkCount;
                    int l2_2Base = l2_1Base + l2ChunkSize * shChunkCount;
                    int l2_3Base = l2_2Base + l2ChunkSize * shChunkCount;
                    m_BatchL2_0.Queue(dst, optionalL2Data, l2_0Base + c * l2ChunkSize, l2ChunkSize);
                    m_BatchL2_1.Queue(dst, optionalL2Data, l2_1Base + c * l2ChunkSize, l2ChunkSize);
                    m_BatchL2_2.Queue(dst, optionalL2Data, l2_2Base + c * l2ChunkSize, l2ChunkSize);
                    m_BatchL2_3.Queue(dst, optionalL2Data, l2_3Base + c * l2ChunkSize, l2ChunkSize);
                }

                if (sharedData.IsCreated)
                {
                    int cursor = sharedCellBaseOffset;
                    if (validityChunkSize > 0 && m_Pool.TexValidity != null)
                    {
                        if (m_MultiLayerValidity)
                            m_BatchValidityR32.Queue(dst, sharedData, cursor + c * validityChunkSize, validityChunkSize);
                        else
                            m_BatchValidityR8.Queue(dst, sharedData, cursor + c * validityChunkSize, validityChunkSize);
                        cursor += validityChunkSize * shChunkCount;
                    }
                    if (skyOccChunkSize > 0 && m_Pool.TexSkyOcclusion != null)
                    {
                        m_BatchSkyOcc.Queue(dst, sharedData, cursor + c * skyOccChunkSize, skyOccChunkSize);
                        cursor += skyOccChunkSize * shChunkCount;
                    }
                    if (skyShadingDirChunkSize > 0 && m_Pool.TexSkyShadingDirectionIndices != null)
                    {
                        m_BatchSkyDir.Queue(dst, sharedData, cursor + c * skyShadingDirChunkSize, skyShadingDirChunkSize);
                    }
                }

                if (probeOccData.IsCreated && probeOccChunkSize > 0 && m_Pool.TexProbeOcclusion != null)
                {
                    m_BatchProbeOcc.Queue(dst, probeOccData, probeOccBaseOffset + c * probeOccChunkSize, probeOccChunkSize);
                }
            }

            if (!m_InUploadBatch)
                FlushPendingUploads();
        }

        internal void Cleanup()
        {
            m_Pool.Cleanup();
            m_FreeList.Clear();
            m_AvailableChunkCount = 0;
            m_TotalChunkCount = 0;
            m_EstimatedVMemCost = 0;
            m_InUploadBatch = false;

            m_BatchL0.Cleanup();
            m_BatchL1G.Cleanup();
            m_BatchL1B.Cleanup();
            m_BatchL2_0.Cleanup();
            m_BatchL2_1.Cleanup();
            m_BatchL2_2.Cleanup();
            m_BatchL2_3.Cleanup();
            m_BatchValidityR8.Cleanup();
            m_BatchValidityR32.Cleanup();
            m_BatchSkyOcc.Cleanup();
            m_BatchSkyDir.Cleanup();
            m_BatchProbeOcc.Cleanup();
        }
    }
}
