// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.IO;
using System.Text;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.MemoryProfiler.Editor.Format.QueriedSnapshot
{
    /// <summary>
    /// Logical chapter indices in Unity's QueriedSnapshot (.snap) binary container format.
    /// </summary>
    internal enum EntryType : ushort
    {
        Metadata_Version = 0,
        Metadata_RecordDate = 1,
        Metadata_UserMetadata = 2,
        Metadata_CaptureFlags = 3,
        Metadata_VirtualMachineInformation = 4,

        NativeTypes_Name = 5,
        NativeTypes_NativeBaseTypeArrayIndex = 6,

        NativeObjects_NativeTypeArrayIndex = 7,
        NativeObjects_HideFlags = 8,
        NativeObjects_Flags = 9,
        NativeObjects_InstanceId = 10,
        NativeObjects_Name = 11,
        NativeObjects_NativeObjectAddress = 12,
        NativeObjects_Size = 13,
        NativeObjects_RootReferenceId = 14,

        GCHandles_Target = 15,
        Connections_From = 16,
        Connections_To = 17,

        ManagedHeapSections_StartAddress = 18,
        ManagedHeapSections_Bytes = 19,
        ManagedStacks_StartAddress = 20,
        ManagedStacks_Bytes = 21,

        TypeDescriptions_Flags = 22,
        TypeDescriptions_Name = 23,
        TypeDescriptions_Assembly = 24,
        TypeDescriptions_FieldIndices = 25,
        TypeDescriptions_StaticFieldBytes = 26,
        TypeDescriptions_BaseOrElementTypeIndex = 27,
        TypeDescriptions_Size = 28,
        TypeDescriptions_TypeInfoAddress = 29,
        TypeDescriptions_TypeIndex = 30,

        FieldDescriptions_Offset = 31,
        FieldDescriptions_TypeIndex = 32,
        FieldDescriptions_Name = 33,
        FieldDescriptions_IsStatic = 34,

        NativeRootReferences_Id = 35,
        NativeRootReferences_AreaName = 36,
        NativeRootReferences_ObjectName = 37,
        NativeRootReferences_AccumulatedSize = 38,

        NativeAllocations_MemoryRegionIndex = 39,
        NativeAllocations_RootReferenceId = 40,
        NativeAllocations_AllocationSiteId = 41,
        NativeAllocations_Address = 42,
        NativeAllocations_Size = 43,
        NativeAllocations_OverheadSize = 44,
        NativeAllocations_PaddingSize = 45,

        NativeMemoryRegions_Name = 46,
        NativeMemoryRegions_ParentIndex = 47,
        NativeMemoryRegions_AddressBase = 48,
        NativeMemoryRegions_AddressSize = 49,
        NativeMemoryRegions_FirstAllocationIndex = 50,
        NativeMemoryRegions_NumAllocations = 51,

        NativeMemoryLabels_Name = 52,
        NativeAllocationSites_Id = 53,
        NativeAllocationSites_MemoryLabelIndex = 54,
        NativeAllocationSites_CallstackSymbols = 55,

        NativeCallstackSymbol_Symbol = 56,
        NativeCallstackSymbol_ReadableStackTrace = 57,

        NativeObjects_GCHandleIndex = 58,
        ProfileTarget_Info = 59,
        ProfileTarget_MemoryStats = 60,
        NativeMemoryLabels_Size = 61,

        Scenes_Name = 62,
        Scenes_Path = 63,
        Scenes_AssetPath = 64,
        Scenes_BuildIndex = 65,
        Scenes_RootIdCount = 66,
        Scenes_RootIdOffsets = 67,
        Scenes_RootIds = 68,

        NativeMemoryLabels_AllocatorIdentifier = 69,
        NativeGfxResourceReferences_Id = 70,
        NativeGfxResourceReferences_Size = 71,
        NativeGfxResourceReferences_RootId = 72,
        NativeAllocatorInfo_Name = 73,
        NativeAllocatorInfo_Identifier = 74,
        NativeAllocatorInfo_UsedSize = 75,
        NativeAllocatorInfo_ReservedSize = 76,
        NativeAllocatorInfo_OverheadSize = 77,
        NativeAllocatorInfo_PeakUsedSize = 78,
        NativeAllocatorInfo_AllocationCount = 79,
        NativeAllocatorInfo_Flags = 80,
        NativeMemoryRegions_AllocatorIdentifier = 81,

        ObjectMetaData_Index = 82,
        ObjectMetaData_Data = 83,

        SystemMemoryRegions_Address = 84,
        SystemMemoryRegions_Size = 85,
        SystemMemoryRegions_Resident = 86,
        SystemMemoryRegions_Type = 87,
        SystemMemoryRegions_Name = 88,
        SystemMemoryResidentPages_Address = 89,
        SystemMemoryResidentPages_FirstPageIndex = 90,
        SystemMemoryResidentPages_LastPageIndex = 91,
        SystemMemoryResidentPages_PageStates = 92,
        SystemMemoryResidentPages_PageSize = 93,

        Count = 94
    }

    internal enum ChapterFormat : ushort
    {
        Invalid = 0,
        SingleValue = 1,
        ConstantSizeArray = 2,
        DynamicSizeArray = 3
    }

    internal sealed class BlockDescriptor
    {
        public ulong ChunkSize;
        public ulong TotalBytes;
        public long[] ChunkFileOffsets;
    }

    internal struct ChapterHeaderInfo
    {
        public bool Exists;
        public ulong FileOffset;
        public ChapterFormat Format;
        public uint BlockIndex;
        public uint EntrySize;
        public uint EntryCount;
        public ulong ByteOffsetInBlock;
        public ulong DynamicOffsetsFilePos;
    }

    /// <summary>
    /// Random-access clean-room reader for Unity QueriedSnapshot (.snap) container files.
    /// Supports chunked interleaved block storage and SingleValue, ConstantSizeArray,
    /// and DynamicSizeArray chapter encodings.
    /// </summary>
    internal sealed class QueriedSnapshotFileReader : IDisposable
    {
        public const uint HeaderSignature = 0xAEABCDCDu;
        public const uint DirectorySignature = 0xCDCDAEABu;
        public const uint FooterSignature = 0xABCDCDAEu;
        public const uint SectionVersion = 0x20170724u;

        FileStream m_Stream;
        BinaryReader m_Reader;
        ulong m_DirectoryOffset;
        ulong m_BlockSectionOffset;
        ulong[] m_ChapterOffsets;
        ulong[] m_BlockHeaderOffsets;
        BlockDescriptor[] m_CachedBlocks;
        ChapterHeaderInfo[] m_CachedChapters;
        bool m_Disposed;

        public string FilePath { get; }
        public long FileLength { get; }
        public int ChapterTableLength => m_ChapterOffsets?.Length ?? 0;
        public uint BlockCount => (uint)(m_BlockHeaderOffsets?.Length ?? 0);

        public QueriedSnapshotFileReader(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("Snapshot path must not be empty.", nameof(filePath));
            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Snapshot file not found: '{filePath}'.", filePath);

            FilePath = filePath;
            m_Stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.RandomAccess);
            FileLength = m_Stream.Length;
            m_Reader = new BinaryReader(m_Stream, Encoding.UTF8, leaveOpen: true);

            try
            {
                ParseContainerDirectory();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        void ParseContainerDirectory()
        {
            if (FileLength < 36L)
                throw new InvalidDataException($"Snapshot '{FilePath}' is truncated ({FileLength} bytes).");

            m_Stream.Seek(0L, SeekOrigin.Begin);
            uint headerMagic = m_Reader.ReadUInt32();
            if (headerMagic != HeaderSignature)
                throw new InvalidDataException($"Invalid .snap header magic 0x{headerMagic:X8} (expected 0x{HeaderSignature:X8}).");

            m_Stream.Seek(-12L, SeekOrigin.End);
            m_DirectoryOffset = m_Reader.ReadUInt64();
            uint footerMagic = m_Reader.ReadUInt32();
            if (footerMagic != FooterSignature)
                throw new InvalidDataException($"Invalid .snap footer magic 0x{footerMagic:X8} (expected 0x{FooterSignature:X8}).");

            if (m_DirectoryOffset < 4UL || m_DirectoryOffset >= (ulong)(FileLength - 12L))
                throw new InvalidDataException($"Invalid .snap directory offset {m_DirectoryOffset}.");

            m_Stream.Seek((long)m_DirectoryOffset, SeekOrigin.Begin);
            uint dirMagic = m_Reader.ReadUInt32();
            uint chapterVer = m_Reader.ReadUInt32();
            m_BlockSectionOffset = m_Reader.ReadUInt64();
            uint declaredChapterCount = m_Reader.ReadUInt32();

            if (dirMagic != DirectorySignature)
                throw new InvalidDataException($"Invalid .snap directory magic 0x{dirMagic:X8} (expected 0x{DirectorySignature:X8}).");
            if (chapterVer != SectionVersion)
                throw new InvalidDataException($"Unsupported .snap chapter section version 0x{chapterVer:X8}.");
            if (m_BlockSectionOffset < 4UL || m_BlockSectionOffset >= m_DirectoryOffset)
                throw new InvalidDataException($"Invalid .snap block section offset {m_BlockSectionOffset}.");

            long chapterBytesAvail = (FileLength - 12L) - m_Stream.Position;
            uint maxChapters = (uint)(chapterBytesAvail / 8L);
            uint chapterCount = Math.Min(declaredChapterCount, maxChapters);
            if (chapterCount < 4u || chapterCount > 4096u)
                throw new InvalidDataException($"Unexpected chapter count ({declaredChapterCount}).");

            m_ChapterOffsets = new ulong[chapterCount];
            m_CachedChapters = new ChapterHeaderInfo[chapterCount];
            for (uint i = 0; i < chapterCount; i++)
                m_ChapterOffsets[i] = m_Reader.ReadUInt64();

            // Block Directory
            m_Stream.Seek((long)m_BlockSectionOffset, SeekOrigin.Begin);
            uint blockVer = m_Reader.ReadUInt32();
            uint blockCount = m_Reader.ReadUInt32();
            if (blockVer != SectionVersion)
                throw new InvalidDataException($"Unsupported .snap block section version 0x{blockVer:X8}.");
            if (blockCount > 1000000u)
                throw new InvalidDataException($"Implausible block count ({blockCount}).");

            m_BlockHeaderOffsets = new ulong[blockCount];
            m_CachedBlocks = new BlockDescriptor[blockCount];
            for (uint i = 0; i < blockCount; i++)
                m_BlockHeaderOffsets[i] = m_Reader.ReadUInt64();
        }

        public bool HasChapter(EntryType entryType)
        {
            int idx = (int)entryType;
            return idx >= 0 && idx < m_ChapterOffsets.Length && m_ChapterOffsets[idx] != 0UL;
        }

        public ulong GetChapterOffset(EntryType entryType)
        {
            int idx = (int)entryType;
            if (idx < 0 || idx >= m_ChapterOffsets.Length)
                return 0UL;
            return m_ChapterOffsets[idx];
        }

        public BlockDescriptor GetBlockDescriptor(uint blockIndex)
        {
            if (blockIndex >= m_BlockHeaderOffsets.Length)
                throw new ArgumentOutOfRangeException(nameof(blockIndex));

            var cached = m_CachedBlocks[blockIndex];
            if (cached != null)
                return cached;

            ulong hdrOffset = m_BlockHeaderOffsets[blockIndex];
            if (hdrOffset < 4UL || hdrOffset >= (ulong)FileLength)
                throw new InvalidDataException($"Invalid block header offset {hdrOffset} for block {blockIndex}.");

            m_Stream.Seek((long)hdrOffset, SeekOrigin.Begin);
            ulong chunkSize = m_Reader.ReadUInt64();
            ulong totalBytes = m_Reader.ReadUInt64();
            ulong chunkCount = (chunkSize > 0UL && totalBytes > 0UL)
                ? (totalBytes + chunkSize - 1UL) / chunkSize
                : 0UL;

            if (chunkCount > 10000000UL)
                throw new InvalidDataException($"Implausible chunk count ({chunkCount}) in block {blockIndex}.");

            long[] offsets = new long[chunkCount];
            for (ulong i = 0; i < chunkCount; i++)
                offsets[i] = m_Reader.ReadInt64();

            cached = new BlockDescriptor
            {
                ChunkSize = chunkSize,
                TotalBytes = totalBytes,
                ChunkFileOffsets = offsets
            };
            m_CachedBlocks[blockIndex] = cached;
            return cached;
        }

        public int ReadBlockSlice(uint blockIndex, ulong byteOffset, byte[] destination, int destOffset, int count)
        {
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));
            if (count <= 0)
                return 0;

            var block = GetBlockDescriptor(blockIndex);
            if (byteOffset >= block.TotalBytes || block.ChunkSize == 0UL || block.ChunkFileOffsets.Length == 0)
                return 0;

            ulong available = block.TotalBytes - byteOffset;
            int toRead = (int)Math.Min((ulong)count, available);
            int totalRead = 0;

            while (totalRead < toRead)
            {
                ulong pos = byteOffset + (ulong)totalRead;
                ulong chunkIdx = pos / block.ChunkSize;
                ulong offsetInChunk = pos % block.ChunkSize;
                if (chunkIdx >= (ulong)block.ChunkFileOffsets.Length)
                    break;

                ulong remainingInChunk = block.ChunkSize - offsetInChunk;
                int step = (int)Math.Min((ulong)(toRead - totalRead), remainingInChunk);
                long filePos = block.ChunkFileOffsets[chunkIdx] + (long)offsetInChunk;
                if (filePos < 0L || filePos + step > FileLength)
                    break;

                m_Stream.Seek(filePos, SeekOrigin.Begin);
                int read = m_Stream.Read(destination, destOffset + totalRead, step);
                if (read <= 0)
                    break;
                totalRead += read;
            }

            return totalRead;
        }

        public ChapterHeaderInfo GetChapterHeader(EntryType entryType)
        {
            int idx = (int)entryType;
            if (idx < 0 || idx >= m_ChapterOffsets.Length || m_ChapterOffsets[idx] == 0UL)
                return default;

            if (m_CachedChapters[idx].Exists)
                return m_CachedChapters[idx];

            ulong offset = m_ChapterOffsets[idx];
            if (offset < 4UL || offset + 10UL > (ulong)FileLength)
                return default;

            m_Stream.Seek((long)offset, SeekOrigin.Begin);
            ushort rawFormat = m_Reader.ReadUInt16();
            uint blockIndex = m_Reader.ReadUInt32();

            var info = new ChapterHeaderInfo
            {
                Exists = true,
                FileOffset = offset,
                Format = rawFormat <= 3 ? (ChapterFormat)rawFormat : ChapterFormat.Invalid,
                BlockIndex = blockIndex
            };

            switch (info.Format)
            {
                case ChapterFormat.SingleValue:
                    info.EntrySize = m_Reader.ReadUInt32();
                    info.ByteOffsetInBlock = m_Reader.ReadUInt64();
                    info.EntryCount = 1u;
                    break;
                case ChapterFormat.ConstantSizeArray:
                    info.EntrySize = m_Reader.ReadUInt32();
                    info.EntryCount = m_Reader.ReadUInt32();
                    info.ByteOffsetInBlock = 0UL;
                    break;
                case ChapterFormat.DynamicSizeArray:
                    info.EntryCount = m_Reader.ReadUInt32();
                    info.DynamicOffsetsFilePos = (ulong)m_Stream.Position;
                    break;
                default:
                    info.Exists = false;
                    break;
            }

            m_CachedChapters[idx] = info;
            return info;
        }

        public bool TryReadSingleUInt32(EntryType entryType, out uint value)
        {
            value = 0u;
            var ch = GetChapterHeader(entryType);
            if (!ch.Exists || ch.Format != ChapterFormat.SingleValue || ch.BlockIndex >= BlockCount || ch.EntrySize < 4u)
                return false;

            var buf = new byte[4];
            if (ReadBlockSlice(ch.BlockIndex, ch.ByteOffsetInBlock, buf, 0, 4) != 4)
                return false;
            value = BitConverter.ToUInt32(buf, 0);
            return true;
        }

        public bool TryReadSingleUInt64(EntryType entryType, out ulong value)
        {
            value = 0UL;
            var ch = GetChapterHeader(entryType);
            if (!ch.Exists || ch.Format != ChapterFormat.SingleValue || ch.BlockIndex >= BlockCount || ch.EntrySize < 8u)
                return false;

            var buf = new byte[8];
            if (ReadBlockSlice(ch.BlockIndex, ch.ByteOffsetInBlock, buf, 0, 8) != 8)
                return false;
            value = BitConverter.ToUInt64(buf, 0);
            return true;
        }

        public bool TryReadSingleValueBytes(EntryType entryType, out byte[] payload, int maxBytes = 16 * 1024 * 1024)
        {
            payload = Array.Empty<byte>();
            var ch = GetChapterHeader(entryType);
            if (!ch.Exists || ch.Format != ChapterFormat.SingleValue || ch.BlockIndex >= BlockCount || ch.EntrySize == 0u)
                return false;

            int len = (int)Math.Min(ch.EntrySize, (uint)maxBytes);
            payload = new byte[len];
            int read = ReadBlockSlice(ch.BlockIndex, ch.ByteOffsetInBlock, payload, 0, len);
            if (read != len)
                Array.Resize(ref payload, read);
            return read > 0;
        }

        public unsafe bool TryReadFixedArray<T>(EntryType entryType, out T[] result, int maxElements = 2000000) where T : unmanaged
        {
            result = Array.Empty<T>();
            var ch = GetChapterHeader(entryType);
            if (!ch.Exists || ch.Format != ChapterFormat.ConstantSizeArray || ch.BlockIndex >= BlockCount || ch.EntryCount == 0u)
                return false;

            int elemSize = UnsafeUtility.SizeOf<T>();
            if (ch.EntrySize != (uint)elemSize)
                return false;

            int count = (int)Math.Min(ch.EntryCount, (uint)maxElements);
            if (count <= 0)
                return false;

            byte[] raw = new byte[count * elemSize];
            int read = ReadBlockSlice(ch.BlockIndex, ch.ByteOffsetInBlock, raw, 0, raw.Length);
            int actualCount = read / elemSize;
            if (actualCount <= 0)
                return false;

            result = new T[actualCount];
            fixed (byte* src = raw)
            fixed (T* dst = result)
            {
                UnsafeUtility.MemCpy(dst, src, (long)actualCount * elemSize);
            }
            return true;
        }

        /// <summary>
        /// Reads UTF-8 strings from a DynamicSizeArray chapter using its exact offset table.
        /// </summary>
        public bool TryReadStringList(EntryType entryType, out string[] strings, int maxStrings = 500000)
        {
            strings = Array.Empty<string>();
            var ch = GetChapterHeader(entryType);
            if (!ch.Exists || ch.Format != ChapterFormat.DynamicSizeArray || ch.BlockIndex >= BlockCount || ch.EntryCount == 0u)
                return false;

            int count = (int)Math.Min(ch.EntryCount, (uint)maxStrings);
            long offsetsTableBytes = (long)(count + 1) * 8L;
            if ((long)ch.DynamicOffsetsFilePos + offsetsTableBytes > FileLength)
                return false;

            ulong[] sliceOffsets = new ulong[count + 1];
            m_Stream.Seek((long)ch.DynamicOffsetsFilePos, SeekOrigin.Begin);
            for (int i = 0; i <= count; i++)
                sliceOffsets[i] = m_Reader.ReadUInt64();

            ulong startByte = sliceOffsets[0];
            ulong endByte = sliceOffsets[count];
            if (endByte < startByte || endByte - startByte > 64UL * 1024UL * 1024UL)
                return false;

            int totalBytes = (int)(endByte - startByte);
            byte[] payload = new byte[totalBytes];
            int read = ReadBlockSlice(ch.BlockIndex, startByte, payload, 0, totalBytes);

            strings = new string[count];
            for (int i = 0; i < count; i++)
            {
                ulong a = sliceOffsets[i] - startByte;
                ulong b = sliceOffsets[i + 1] - startByte;
                if (b <= a || a >= (ulong)read)
                {
                    strings[i] = string.Empty;
                    continue;
                }
                int len = (int)Math.Min(b - a, (ulong)read - a);
                while (len > 0 && payload[(int)a + len - 1] == 0)
                    len--;
                strings[i] = len > 0 ? Encoding.UTF8.GetString(payload, (int)a, len) : string.Empty;
            }
            return true;
        }

        /// <summary>
        /// Reads the dynamic slice byte-offset table for a DynamicSizeArray chapter so callers
        /// can stream or selectively read individual entries without copying the whole block.
        /// </summary>
        public bool TryReadDynamicSliceTable(EntryType entryType, out uint blockIndex, out ulong[] sliceOffsets, int maxEntries = 500000)
        {
            blockIndex = 0u;
            sliceOffsets = Array.Empty<ulong>();
            var ch = GetChapterHeader(entryType);
            if (!ch.Exists || ch.Format != ChapterFormat.DynamicSizeArray || ch.BlockIndex >= BlockCount || ch.EntryCount == 0u)
                return false;

            int count = (int)Math.Min(ch.EntryCount, (uint)maxEntries);
            long offsetsTableBytes = (long)(count + 1) * 8L;
            if ((long)ch.DynamicOffsetsFilePos + offsetsTableBytes > FileLength)
                return false;

            sliceOffsets = new ulong[count + 1];
            m_Stream.Seek((long)ch.DynamicOffsetsFilePos, SeekOrigin.Begin);
            for (int i = 0; i <= count; i++)
                sliceOffsets[i] = m_Reader.ReadUInt64();

            blockIndex = ch.BlockIndex;
            return true;
        }

        /// <summary>
        /// Reads a DynamicSizeArray of unmanaged element arrays (e.g., NativeAllocationSites_CallstackSymbols).
        /// </summary>
        public unsafe bool TryReadDynamicArrayOf<T>(EntryType entryType, out T[][] arrays, int maxEntries = 200000) where T : unmanaged
        {
            arrays = Array.Empty<T[]>();
            if (!TryReadDynamicSliceTable(entryType, out uint blockIndex, out ulong[] offsets, maxEntries))
                return false;

            int count = offsets.Length - 1;
            int elemSize = UnsafeUtility.SizeOf<T>();
            if (count <= 0 || elemSize <= 0)
                return false;

            ulong startByte = offsets[0];
            ulong endByte = offsets[count];
            if (endByte < startByte || endByte - startByte > 64UL * 1024UL * 1024UL)
                return false;

            int totalBytes = (int)(endByte - startByte);
            byte[] payload = new byte[totalBytes];
            int read = ReadBlockSlice(blockIndex, startByte, payload, 0, totalBytes);

            arrays = new T[count][];
            fixed (byte* basePtr = payload)
            {
                for (int i = 0; i < count; i++)
                {
                    ulong a = offsets[i] - startByte;
                    ulong b = offsets[i + 1] - startByte;
                    if (b <= a || a >= (ulong)read)
                    {
                        arrays[i] = Array.Empty<T>();
                        continue;
                    }
                    int sliceBytes = (int)Math.Min(b - a, (ulong)read - a);
                    int elemCount = sliceBytes / elemSize;
                    if (elemCount <= 0)
                    {
                        arrays[i] = Array.Empty<T>();
                        continue;
                    }
                    var arr = new T[elemCount];
                    fixed (T* dst = arr)
                    {
                        UnsafeUtility.MemCpy(dst, basePtr + (int)a, (long)elemCount * elemSize);
                    }
                    arrays[i] = arr;
                }
            }
            return true;
        }

        /// <summary>
        /// Extracts human-readable user metadata description from Metadata_UserMetadata chapter.
        /// Handles Unity's length-prefixed UTF-16LE string payload as well as UTF-8 fallbacks.
        /// </summary>
        public string ReadUserMetadataDescription()
        {
            if (!TryReadSingleValueBytes(EntryType.Metadata_UserMetadata, out byte[] raw, 4 * 1024 * 1024) || raw.Length < 4)
                return string.Empty;

            int charCount = BitConverter.ToInt32(raw, 0);
            if (charCount > 0 && 4L + (long)charCount * 2L <= raw.Length)
            {
                string utf16 = Encoding.Unicode.GetString(raw, 4, charCount * 2);
                if (LooksReadable(utf16))
                    return utf16;
            }

            if (charCount > 0 && 4L + charCount <= raw.Length)
            {
                string utf8 = Encoding.UTF8.GetString(raw, 4, charCount);
                if (LooksReadable(utf8))
                    return utf8;
            }

            string fallback = Encoding.UTF8.GetString(raw).Trim('\0');
            return LooksReadable(fallback) ? fallback : string.Empty;
        }

        static bool LooksReadable(string s)
        {
            if (string.IsNullOrEmpty(s))
                return false;
            int printable = 0;
            int sample = Math.Min(s.Length, 256);
            for (int i = 0; i < sample; i++)
            {
                char c = s[i];
                if (!char.IsControl(c) || c == '\n' || c == '\r' || c == '\t')
                    printable++;
            }
            return printable * 10 >= sample * 8;
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            m_Reader?.Dispose();
            m_Reader = null;
            m_Stream?.Dispose();
            m_Stream = null;
            m_CachedBlocks = null;
            m_CachedChapters = null;
        }
    }
}
