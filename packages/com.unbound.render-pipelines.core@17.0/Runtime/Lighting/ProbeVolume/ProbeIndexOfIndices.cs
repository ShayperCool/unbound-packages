// Clean-room global indirection buffer (_APVResCellIndices) for APV.
// Matches SPEC_V8_3D.md Section 2.1.3 exact 3-uint bit packing per indirection entry.
using System;
using Unity.Mathematics;
using UnityEngine;

namespace UnityEngine.Rendering
{
    internal sealed class ProbeGlobalIndirection
    {
        internal const int kEntryMaxSubdivLevel = 3;
        internal const int kEntrySizeInMinBricks = 27; // 3^3
        private const uint kInvalidEntry = 0xFFFFFFFFu;

        private ComputeBuffer m_IndexOfIndicesBuffer;
        private uint3[] m_IndexOfIndicesData;
        private Vector3Int m_EntriesCount;
        private Vector3Int m_EntryMin;
        private Vector3Int m_EntryMax;
        private int m_CellSizeInMinBricks;
        private int m_EntrySizeInMinBricks;
        private int m_EntriesPerCellDimension;
        private bool m_NeedUpdateComputeBuffer;
        private int m_EstimatedVMemCost;

        internal ComputeBuffer indexOfIndicesBuffer => m_IndexOfIndicesBuffer;
        internal Vector3Int entriesCount => m_EntriesCount;
        internal Vector3Int entryMin => m_EntryMin;
        internal Vector3Int entryMax => m_EntryMax;
        internal int entrySizeInMinBricks => m_EntrySizeInMinBricks;
        internal int entriesPerCellDimension => m_EntriesPerCellDimension;
        internal int estimatedVMemCost => m_EstimatedVMemCost;

        internal ProbeGlobalIndirection(Vector3Int cellMin, Vector3Int cellMax, int cellSizeInMinBricks)
        {
            m_CellSizeInMinBricks = Math.Max(cellSizeInMinBricks, 1);
            m_EntrySizeInMinBricks = Math.Min(kEntrySizeInMinBricks, m_CellSizeInMinBricks);
            m_EntriesPerCellDimension = Math.Max(1, m_CellSizeInMinBricks / m_EntrySizeInMinBricks);

            m_EntryMin = cellMin * m_EntriesPerCellDimension;
            m_EntryMax = (cellMax + Vector3Int.one) * m_EntriesPerCellDimension - Vector3Int.one;
            m_EntriesCount = m_EntryMax - m_EntryMin + Vector3Int.one;
            m_EntriesCount = new Vector3Int(
                Math.Max(1, m_EntriesCount.x),
                Math.Max(1, m_EntriesCount.y),
                Math.Max(1, m_EntriesCount.z));

            int totalEntries = m_EntriesCount.x * m_EntriesCount.y * m_EntriesCount.z;
            m_IndexOfIndicesData = new uint3[totalEntries];
            for (int i = 0; i < totalEntries; i++)
                m_IndexOfIndicesData[i] = new uint3(kInvalidEntry, 0u, 0u);

            m_IndexOfIndicesBuffer = new ComputeBuffer(totalEntries, sizeof(uint) * 3, ComputeBufferType.Structured);
            m_IndexOfIndicesBuffer.name = "APV_GlobalIndirectionBuffer";
            m_IndexOfIndicesBuffer.SetData(m_IndexOfIndicesData);
            m_EstimatedVMemCost = totalEntries * sizeof(uint) * 3;
            m_NeedUpdateComputeBuffer = false;
        }

        private static int FloorDiv(int a, int b)
        {
            int q = a / b;
            int r = a - q * b;
            if (r != 0 && ((a ^ b) < 0))
                q--;
            return q;
        }

        private int GetFlatIndex(Vector3Int entryPos)
        {
            Vector3Int rel = entryPos - m_EntryMin;
            if (rel.x < 0 || rel.y < 0 || rel.z < 0 ||
                rel.x >= m_EntriesCount.x || rel.y >= m_EntriesCount.y || rel.z >= m_EntriesCount.z)
                return -1;
            return rel.x + rel.y * m_EntriesCount.x + rel.z * (m_EntriesCount.x * m_EntriesCount.y);
        }

        internal void UpdateEntry(ProbeReferenceVolume.IndirectionEntryInfo info, int firstChunkIndex)
        {
            if (info == null || m_IndexOfIndicesData == null)
                return;

            Vector3Int entryPos = new Vector3Int(
                FloorDiv(info.positionInBricks.x, m_EntrySizeInMinBricks),
                FloorDiv(info.positionInBricks.y, m_EntrySizeInMinBricks),
                FloorDiv(info.positionInBricks.z, m_EntrySizeInMinBricks));

            int flat = GetFlatIndex(entryPos);
            if (flat < 0)
                return;

            int step = ProbeBrickIndex.Pow3(info.minSubdiv);
            uint minX = (uint)Math.Max(0, info.minBrickPos.x / step);
            uint minY = (uint)Math.Max(0, info.minBrickPos.y / step);
            uint minZ = (uint)Math.Max(0, info.minBrickPos.z / step);
            uint sizeX = (uint)Math.Max(0, (info.maxBrickPosPlusOne.x / step) - (int)minX);
            uint sizeY = (uint)Math.Max(0, (info.maxBrickPosPlusOne.y / step) - (int)minY);
            uint sizeZ = (uint)Math.Max(0, (info.maxBrickPosPlusOne.z / step) - (int)minZ);

            uint metaX = ((uint)firstChunkIndex & 0x1FFFFFFFu) | (((uint)info.minSubdiv & 0x7u) << 29);
            uint metaY = (minX & 0x3FFu) | ((minY & 0x3FFu) << 10) | ((minZ & 0x3FFu) << 20);
            uint metaZ = (sizeX & 0x3FFu) | ((sizeY & 0x3FFu) << 10) | ((sizeZ & 0x3FFu) << 20);

            m_IndexOfIndicesData[flat] = new uint3(metaX, metaY, metaZ);
            m_NeedUpdateComputeBuffer = true;
        }

        internal void MarkEntryUnloaded(ProbeReferenceVolume.IndirectionEntryInfo info)
        {
            if (info == null || m_IndexOfIndicesData == null)
                return;

            Vector3Int entryPos = new Vector3Int(
                FloorDiv(info.positionInBricks.x, m_EntrySizeInMinBricks),
                FloorDiv(info.positionInBricks.y, m_EntrySizeInMinBricks),
                FloorDiv(info.positionInBricks.z, m_EntrySizeInMinBricks));

            int flat = GetFlatIndex(entryPos);
            if (flat < 0)
                return;

            m_IndexOfIndicesData[flat] = new uint3(kInvalidEntry, 0u, 0u);
            m_NeedUpdateComputeBuffer = true;
        }

        internal void FlushBuffer()
        {
            if (!m_NeedUpdateComputeBuffer || m_IndexOfIndicesBuffer == null)
                return;
            m_IndexOfIndicesBuffer.SetData(m_IndexOfIndicesData);
            m_NeedUpdateComputeBuffer = false;
        }

        internal void Cleanup()
        {
            CoreUtils.SafeRelease(m_IndexOfIndicesBuffer);
            m_IndexOfIndicesBuffer = null;
            m_IndexOfIndicesData = null;
            m_EstimatedVMemCost = 0;
            m_NeedUpdateComputeBuffer = false;
        }
    }
}
