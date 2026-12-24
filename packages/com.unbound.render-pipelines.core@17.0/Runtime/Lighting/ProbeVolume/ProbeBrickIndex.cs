// Clean-room physical brick index allocator & buffer manager (_APVResIndex) for APV.
// Matches SPEC_V8_3D.md Section 2.1.3 (kIndexChunkSize = 243, coarsest-to-finest brick fill).
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace UnityEngine.Rendering
{
    internal partial class ProbeBrickIndex
    {
        internal const int kMaxSubdivisionLevels = 7;
        internal const int kIndexChunkSize = 243;
        internal const int kEmptyIndex = -1; // 0xFFFFFFFF

        [global::System.Serializable]
        internal partial class Brick
        {
            public global::UnityEngine.Vector3Int position;
            public int subdivisionLevel;
        }

        internal struct BrickStruct
        {
            public int x;
            public int y;
            public int z;
            public int subdivisionLevel;
        }

        internal struct CellIndexUpdateInfo
        {
            public int firstChunkIndex;
            public int numberOfChunks;
            public int minSubdivInCell;
            public Vector3Int minValidBrickIndexForCellAtMaxRes;
            public Vector3Int maxValidBrickIndexForCellAtMaxResPlusOne;
            public Vector3Int cellPositionInBricksAtMaxRes;
            public Vector3Int entryPositionInBricksAtMaxRes;

            internal int GetNumberOfChunks() => numberOfChunks;
        }

        private ComputeBuffer m_PhysicalIndexBuffer;
        private int[] m_PhysicalIndexBufferData;
        private bool[] m_ChunkUsed;
        private int m_TotalChunks;
        private int m_UsedChunks;
        private bool m_NeedUpdateIndexComputeBuffer;
        private int m_EstimatedVMemCost;

        internal ComputeBuffer physicalIndexBuffer => m_PhysicalIndexBuffer;
        internal int estimatedVMemCost => m_EstimatedVMemCost;

        internal ProbeBrickIndex(ProbeVolumeTextureMemoryBudget memoryBudget)
        {
            // Size physical index chunks generously for budget (e.g., 4096/8192/16384 chunks -> ~4/8/16 MB)
            switch (memoryBudget)
            {
                case ProbeVolumeTextureMemoryBudget.MemoryBudgetHigh:
                    m_TotalChunks = 16384;
                    break;
                case ProbeVolumeTextureMemoryBudget.MemoryBudgetMedium:
                    m_TotalChunks = 8192;
                    break;
                case ProbeVolumeTextureMemoryBudget.MemoryBudgetLow:
                default:
                    m_TotalChunks = 4096;
                    break;
            }

            int totalInts = m_TotalChunks * kIndexChunkSize;
            m_PhysicalIndexBufferData = new int[totalInts];
            for (int i = 0; i < totalInts; i++)
                m_PhysicalIndexBufferData[i] = kEmptyIndex;

            m_ChunkUsed = new bool[m_TotalChunks];
            m_PhysicalIndexBuffer = new ComputeBuffer(totalInts, sizeof(int), ComputeBufferType.Structured);
            m_PhysicalIndexBuffer.name = "APV_PhysicalIndexBuffer";
            m_PhysicalIndexBuffer.SetData(m_PhysicalIndexBufferData);
            m_EstimatedVMemCost = totalInts * sizeof(int);
            m_NeedUpdateIndexComputeBuffer = false;
        }

        internal static int Pow3(int exp)
        {
            switch (exp)
            {
                case 0: return 1;
                case 1: return 3;
                case 2: return 9;
                case 3: return 27;
                case 4: return 81;
                case 5: return 243;
                case 6: return 729;
                default: return exp < 0 ? 1 : (int)Mathf.Pow(3, exp);
            }
        }

        private static int FloorDiv(int a, int b)
        {
            int q = a / b;
            int r = a - q * b;
            if (r != 0 && ((a ^ b) < 0))
                q--;
            return q;
        }

        private static int CeilDiv(int a, int b)
        {
            int q = a / b;
            int r = a - q * b;
            if (r != 0 && ((a ^ b) >= 0))
                q++;
            return q;
        }

        internal bool AssignIndexChunksToCell(int chunksCount, out int firstChunkIndex)
        {
            firstChunkIndex = -1;
            if (chunksCount <= 0)
            {
                firstChunkIndex = 0;
                return true;
            }

            // Contiguous first-fit search over m_ChunkUsed
            int runStart = -1;
            int runLen = 0;
            for (int i = 0; i < m_TotalChunks; i++)
            {
                if (!m_ChunkUsed[i])
                {
                    if (runStart < 0) runStart = i;
                    runLen++;
                    if (runLen == chunksCount)
                    {
                        for (int k = runStart; k < runStart + chunksCount; k++)
                            m_ChunkUsed[k] = true;
                        m_UsedChunks += chunksCount;
                        firstChunkIndex = runStart;

                        // Clear newly allocated chunk region to empty (-1)
                        int startInt = firstChunkIndex * kIndexChunkSize;
                        int endInt = startInt + chunksCount * kIndexChunkSize;
                        for (int k = startInt; k < endInt; k++)
                            m_PhysicalIndexBufferData[k] = kEmptyIndex;

                        m_NeedUpdateIndexComputeBuffer = true;
                        return true;
                    }
                }
                else
                {
                    runStart = -1;
                    runLen = 0;
                }
            }
            return false;
        }

        internal void FreeChunks(int firstChunkIndex, int chunksCount)
        {
            if (firstChunkIndex < 0 || chunksCount <= 0)
                return;
            int end = Math.Min(firstChunkIndex + chunksCount, m_TotalChunks);
            for (int i = firstChunkIndex; i < end; i++)
            {
                if (m_ChunkUsed[i])
                {
                    m_ChunkUsed[i] = false;
                    m_UsedChunks--;
                }
            }
            int startInt = firstChunkIndex * kIndexChunkSize;
            int endInt = end * kIndexChunkSize;
            for (int k = startInt; k < endInt; k++)
                m_PhysicalIndexBufferData[k] = kEmptyIndex;
            m_NeedUpdateIndexComputeBuffer = true;
        }

        internal void AddBricks(
            NativeArray<byte> bricksBytes,
            int bricksBaseByteOffset,
            int bricksCount,
            List<ProbeBrickPool.BrickChunkAlloc> poolChunks,
            Vector3Int poolDim,
            int firstChunkIndex,
            int totalCellChunks,
            ProbeReferenceVolume.IndirectionEntryInfo[] entryInfos,
            int[] entryFirstChunks)
        {
            if (!bricksBytes.IsCreated || bricksCount <= 0 || bricksBaseByteOffset < 0 || entryInfos == null || entryInfos.Length == 0)
                return;

            unsafe
            {
                long requiredEnd = (long)bricksBaseByteOffset + (long)bricksCount * sizeof(BrickStruct);
                if (requiredEnd > bricksBytes.Length)
                    return;
            }

            int poolX = poolDim.x;
            int poolXY = poolDim.x * poolDim.y;

            // Find max subdivision level present in cell so we fill coarsest-to-finest (zero-alloc)
            int maxSubdiv = 0;
            unsafe
            {
                byte* basePtr = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(bricksBytes) + bricksBaseByteOffset;
                BrickStruct* bricks = (BrickStruct*)basePtr;

                for (int i = 0; i < bricksCount; i++)
                {
                    if (bricks[i].subdivisionLevel > maxSubdiv)
                        maxSubdiv = bricks[i].subdivisionLevel;
                }

                for (int targetSubdiv = maxSubdiv; targetSubdiv >= 0; targetSubdiv--)
                {
                    int brickSizeInMinBricks = Pow3(targetSubdiv);
                    for (int b = 0; b < bricksCount; b++)
                    {
                        if (bricks[b].subdivisionLevel != targetSubdiv)
                            continue;

                        int chunkIdx = b / ProbeBrickPool.kChunkSizeInBricks;
                        if ((uint)chunkIdx >= (uint)poolChunks.Count)
                            continue;

                        int brickInChunk = b - chunkIdx * ProbeBrickPool.kChunkSizeInBricks;
                        var alloc = poolChunks[chunkIdx];
                        int px = alloc.x + brickInChunk * ProbeBrickPool.kBrickProbeCountPerDim;
                        int py = alloc.y;
                        int pz = alloc.z;
                        int flatTexel = pz * poolXY + py * poolX + px;
                        int packedPoolIdx = ((targetSubdiv & 0xF) << 28) | (flatTexel & 0x0FFFFFFF);

                        int bx = bricks[b].x;
                        int by = bricks[b].y;
                        int bz = bricks[b].z;

                        for (int e = 0; e < entryInfos.Length; e++)
                        {
                            var info = entryInfos[e];
                            if (info == null)
                                continue;

                            int step = Pow3(info.minSubdiv);
                            int minLocalX = info.minBrickPos.x / step;
                            int minLocalY = info.minBrickPos.y / step;
                            int minLocalZ = info.minBrickPos.z / step;
                            int sizeX = (info.maxBrickPosPlusOne.x / step) - minLocalX;
                            int sizeY = (info.maxBrickPosPlusOne.y / step) - minLocalY;
                            int sizeZ = (info.maxBrickPosPlusOne.z / step) - minLocalZ;
                            if (sizeX <= 0 || sizeY <= 0 || sizeZ <= 0)
                                continue;

                            int relMinX = bx - info.positionInBricks.x;
                            int relMinY = by - info.positionInBricks.y;
                            int relMinZ = bz - info.positionInBricks.z;
                            int relMaxX = relMinX + brickSizeInMinBricks;
                            int relMaxY = relMinY + brickSizeInMinBricks;
                            int relMaxZ = relMinZ + brickSizeInMinBricks;

                            int lx0 = Math.Max(0, FloorDiv(relMinX, step) - minLocalX);
                            int ly0 = Math.Max(0, FloorDiv(relMinY, step) - minLocalY);
                            int lz0 = Math.Max(0, FloorDiv(relMinZ, step) - minLocalZ);
                            int lx1 = Math.Min(sizeX, CeilDiv(relMaxX, step) - minLocalX);
                            int ly1 = Math.Min(sizeY, CeilDiv(relMaxY, step) - minLocalY);
                            int lz1 = Math.Min(sizeZ, CeilDiv(relMaxZ, step) - minLocalZ);

                            if (lx0 >= lx1 || ly0 >= ly1 || lz0 >= lz1)
                                continue;

                            int entryBase = entryFirstChunks[e] * kIndexChunkSize;
                            int sliceXY = sizeX * sizeY;

                            for (int lz = lz0; lz < lz1; lz++)
                            {
                                int zOff = entryBase + lz * sliceXY;
                                for (int lx = lx0; lx < lx1; lx++)
                                {
                                    int xzOff = zOff + lx * sizeY;
                                    for (int ly = ly0; ly < ly1; ly++)
                                    {
                                        int idx = xzOff + ly;
                                        if ((uint)idx < (uint)m_PhysicalIndexBufferData.Length)
                                            m_PhysicalIndexBufferData[idx] = packedPoolIdx;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            m_NeedUpdateIndexComputeBuffer = true;
        }

        internal void FlushBuffer()
        {
            if (!m_NeedUpdateIndexComputeBuffer || m_PhysicalIndexBuffer == null)
                return;
            m_PhysicalIndexBuffer.SetData(m_PhysicalIndexBufferData);
            m_NeedUpdateIndexComputeBuffer = false;
        }

        internal void Clear()
        {
            if (m_PhysicalIndexBufferData != null)
            {
                for (int i = 0; i < m_PhysicalIndexBufferData.Length; i++)
                    m_PhysicalIndexBufferData[i] = kEmptyIndex;
            }
            if (m_ChunkUsed != null)
                Array.Clear(m_ChunkUsed, 0, m_ChunkUsed.Length);
            m_UsedChunks = 0;
            m_NeedUpdateIndexComputeBuffer = true;
            FlushBuffer();
        }

        internal void Cleanup()
        {
            CoreUtils.SafeRelease(m_PhysicalIndexBuffer);
            m_PhysicalIndexBuffer = null;
            m_PhysicalIndexBufferData = null;
            m_ChunkUsed = null;
            m_TotalChunks = 0;
            m_UsedChunks = 0;
            m_EstimatedVMemCost = 0;
            m_NeedUpdateIndexComputeBuffer = false;
        }
    }
}
