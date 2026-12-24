// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Unity.MemoryProfiler.Editor.Format.QueriedSnapshot;
using Unity.Profiling.Memory;

namespace Unity.MemoryProfiler.Editor
{
    internal enum MemoryTableMode
    {
        Allocated = 0,
        Resident = 1,
        AllocatedAndResident = 2
    }

    internal enum RootBindingStrength
    {
        Unrooted = 0,
        GCHandle = 1,
        StaticField = 2,
        NativeRoot = 3,
        Asset = 4,
        SceneOrPersistent = 5
    }

    internal sealed class SnapshotMetadataInfo
    {
        public uint FormatVersion;
        public DateTime RecordDateUtc;
        public string UserDescription = string.Empty;
        public CaptureFlags CaptureFlags;
        public string SessionKey = string.Empty;
        public long FileSizeBytes;
        public uint PointerSize = 8u;
        public uint ObjectHeaderSize = 16u;
    }

    internal sealed class NativeObjectEntry
    {
        public int Index;
        public int TypeIndex;
        public string TypeName = string.Empty;
        public string Name = string.Empty;
        public int InstanceId;
        public ulong NativeAddress;
        public MemorySize Size;
        public long RootReferenceId;
        public int GCHandleIndex = -1;
        public uint HideFlags;
        public uint Flags;
        public bool IsAsset;
        public bool IsDontDestroyOnLoad;
    }

    internal sealed class ManagedObjectEntry
    {
        public int Index;
        public int GCHandleIndex = -1;
        public int TypeIndex = -1;
        public string TypeName = string.Empty;
        public ulong Address;
        public MemorySize Size;
        public int NativeObjectIndex = -1;
        public bool IsLeakedManagedShell;
    }

    internal sealed class NativeAllocationEntry
    {
        public int Index;
        public int RegionIndex;
        public long RootReferenceId;
        public long AllocationSiteId;
        public ulong Address;
        public MemorySize Size;
        public ulong OverheadSize;
        public ulong PaddingSize;
        public string AreaName = string.Empty;
        public string LabelName = string.Empty;
    }

    internal sealed class NativeAllocatorEntry
    {
        public string Name = string.Empty;
        public uint Identifier;
        public ulong UsedSize;
        public ulong ReservedSize;
        public ulong OverheadSize;
        public ulong PeakUsedSize;
        public ulong AllocationCount;
    }

    internal sealed class SystemMemoryRegionEntry
    {
        public ulong Address;
        public ulong CommittedSize;
        public ulong ResidentSize;
        public uint RegionType;
        public string Name = string.Empty;
    }

#pragma warning disable CS0618
    internal sealed class AnalysisTableRow : UI.IComparableItemData
#pragma warning restore CS0618
    {
        public string Category = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string TypeName = string.Empty;
        public int ItemCount = 1;
        public MemorySize Size;
        public ulong Address;
        public int InstanceId;
        public CachedSnapshot.SourceIndex SourceIndex;
        public string Notes = string.Empty;
        public bool IsLeakedShell;

#pragma warning disable CS0618
        ulong UI.IComparableItemData.Size => Size.Committed;
#pragma warning restore CS0618
    }

    internal sealed class ReferencePathResult
    {
        public RootBindingStrength RootStrength;
        public string RootLabel = string.Empty;
        public readonly List<CachedSnapshot.SourceIndex> NativePath = new List<CachedSnapshot.SourceIndex>();
        public readonly List<CachedSnapshot.SourceIndex> ManagedPath = new List<CachedSnapshot.SourceIndex>();
    }

    internal sealed class ImpactAnalysisResult
    {
        public MemorySize SelfSize;
        public MemorySize ReferencedImpactSize;
        public MemorySize TotalImpactSize => SelfSize + ReferencedImpactSize;
        public bool IsAssetLifetime;
        public int DirectReferenceCount;
    }

    internal sealed class SnapshotIssueItem
    {
        public string Severity = "Info";
        public string Title = string.Empty;
        public string Description = string.Empty;
        public MemorySize AffectedSize;
        public int AffectedCount;
    }

    /// <summary>
    /// Indexed, analyzed representation of a loaded .snap file supporting Unity Objects,
    /// All Of Memory, Memory Map, References, Shortest Path To Root, Impact, and Diff views.
    /// </summary>
    internal sealed class CachedSnapshot : IDisposable
    {
        internal enum SourceKind : byte
        {
            None = 0,
            NativeObject = 1,
            ManagedObject = 2,
            NativeAllocation = 3,
            NativeRegion = 4,
            GfxResource = 5,
            SystemRegion = 6
        }

        internal readonly struct SourceIndex : IEquatable<SourceIndex>
        {
            public readonly SourceKind Kind;
            public readonly int Index;

            public static readonly SourceIndex Invalid = new SourceIndex(SourceKind.None, -1);

            public bool Valid => Kind != SourceKind.None && Index >= 0;

            public SourceIndex(SourceKind kind, int index)
            {
                Kind = kind;
                Index = index;
            }

            public bool Equals(SourceIndex other) => Kind == other.Kind && Index == other.Index;
            public override bool Equals(object obj) => obj is SourceIndex other && Equals(other);
            public override int GetHashCode() => ((int)Kind * 397) ^ Index;
            public static bool operator ==(SourceIndex a, SourceIndex b) => a.Equals(b);
            public static bool operator !=(SourceIndex a, SourceIndex b) => !a.Equals(b);
        }

        struct HeapSectionDescriptor : IComparable<HeapSectionDescriptor>
        {
            public ulong StartAddress;
            public ulong ByteLength;
            public ulong SliceOffsetInBlock;

            public int CompareTo(HeapSectionDescriptor other) => StartAddress.CompareTo(other.StartAddress);
        }

        struct AllocationSiteDescriptor
        {
            public int MemoryLabelIndex;
            public ulong[] SymbolAddresses;
        }

        QueriedSnapshotFileReader m_Reader;
        DynamicArray<int> m_ConnectionFromBuffer;
        DynamicArray<int> m_ConnectionToBuffer;
        bool m_Disposed;

        public string FilePath { get; }
        public string FileName { get; }
        public SnapshotMetadataInfo Metadata { get; } = new SnapshotMetadataInfo();

        public readonly List<string> NativeTypeNames = new List<string>();
        public readonly List<NativeObjectEntry> NativeObjects = new List<NativeObjectEntry>();
        public readonly List<ManagedObjectEntry> ManagedObjects = new List<ManagedObjectEntry>();
        public readonly List<NativeAllocationEntry> NativeAllocations = new List<NativeAllocationEntry>();
        public readonly List<NativeAllocatorEntry> NativeAllocators = new List<NativeAllocatorEntry>();
        public readonly List<SystemMemoryRegionEntry> SystemMemoryRegions = new List<SystemMemoryRegionEntry>();
        public readonly List<string> CallstackSymbols = new List<string>();
        public readonly List<SnapshotIssueItem> TopIssues = new List<SnapshotIssueItem>();

        public MemorySize TotalMemory { get; private set; }
        public MemorySize NativeMemory { get; private set; }
        public MemorySize ManagedMemory { get; private set; }
        public MemorySize GraphicsMemory { get; private set; }
        public MemorySize AudioMemory { get; private set; }
        public MemorySize ExecutablesAndMappedMemory { get; private set; }
        public MemorySize UntrackedOrReservedMemory { get; private set; }
        public int LeakedManagedShellCount { get; private set; }

        readonly Dictionary<SourceIndex, List<SourceIndex>> m_OutgoingRefs = new Dictionary<SourceIndex, List<SourceIndex>>();
        readonly Dictionary<SourceIndex, List<SourceIndex>> m_IncomingRefs = new Dictionary<SourceIndex, List<SourceIndex>>();
        readonly Dictionary<int, int> m_InstanceIdToNativeIndex = new Dictionary<int, int>();
        readonly Dictionary<long, AllocationSiteDescriptor> m_AllocationSitesById = new Dictionary<long, AllocationSiteDescriptor>();
        readonly Dictionary<ulong, string> m_SymbolAddressToTrace = new Dictionary<ulong, string>();

        public CachedSnapshot(string filePath)
        {
            FilePath = filePath;
            FileName = Path.GetFileName(filePath);
            m_Reader = new QueriedSnapshotFileReader(filePath);
            m_ConnectionFromBuffer = new DynamicArray<int>(64);
            m_ConnectionToBuffer = new DynamicArray<int>(64);

            try
            {
                LoadFromReader();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        void LoadFromReader()
        {
            Metadata.FileSizeBytes = m_Reader.FileLength;

            if (m_Reader.TryReadSingleUInt32(EntryType.Metadata_Version, out uint fmtVer))
                Metadata.FormatVersion = fmtVer;

            if (m_Reader.TryReadSingleUInt64(EntryType.Metadata_RecordDate, out ulong ticks)
                && ticks > 0UL
                && ticks <= (ulong)DateTime.MaxValue.Ticks)
            {
                Metadata.RecordDateUtc = new DateTime((long)ticks, DateTimeKind.Utc);
            }
            else
            {
                Metadata.RecordDateUtc = File.GetLastWriteTimeUtc(FilePath);
            }

            Metadata.UserDescription = m_Reader.ReadUserMetadataDescription();

            if (m_Reader.TryReadSingleUInt32(EntryType.Metadata_CaptureFlags, out uint flags))
                Metadata.CaptureFlags = (CaptureFlags)flags;

            if (m_Reader.TryReadSingleValueBytes(EntryType.Metadata_VirtualMachineInformation, out byte[] vmBytes, 64)
                && vmBytes.Length >= 8)
            {
                uint ptrSize = BitConverter.ToUInt32(vmBytes, 0);
                uint hdrSize = BitConverter.ToUInt32(vmBytes, 4);
                if (ptrSize == 4u || ptrSize == 8u)
                    Metadata.PointerSize = ptrSize;
                if (hdrSize >= 8u && hdrSize <= 64u)
                    Metadata.ObjectHeaderSize = hdrSize;
            }

            Metadata.SessionKey = DeriveSessionKeyFromTargetInfo();

            LoadNativeTypesAndObjects();
            LoadManagedObjectsAndConnections();
            LoadNativeAllocationsAndCallstacks();
            LoadSystemMemoryRegions();
            ComputeSummaryTotals();
            DetectLeakedManagedShellsAndTopIssues();
        }

        string DeriveSessionKeyFromTargetInfo()
        {
            // ProfileTarget_Info contains Unity's process/session target descriptor (including SessionGUID).
            // Never derive SessionKey from UserDescription because unrelated sessions share default productName.
            if (m_Reader.TryReadSingleValueBytes(EntryType.ProfileTarget_Info, out byte[] targetBytes, 65536)
                && targetBytes.Length > 0)
            {
                using (var sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(targetBytes);
                    return BitConverter.ToString(hash, 0, 16);
                }
            }
            return string.Empty;
        }

        void LoadNativeTypesAndObjects()
        {
            if (m_Reader.TryReadStringList(EntryType.NativeTypes_Name, out string[] typeNames))
                NativeTypeNames.AddRange(typeNames);

            m_Reader.TryReadFixedArray(EntryType.NativeObjects_NativeTypeArrayIndex, out int[] objTypeIdx);
            m_Reader.TryReadFixedArray(EntryType.NativeObjects_InstanceId, out int[] instanceIds);
            m_Reader.TryReadFixedArray(EntryType.NativeObjects_Size, out ulong[] sizes);
            m_Reader.TryReadFixedArray(EntryType.NativeObjects_NativeObjectAddress, out ulong[] addresses);
            m_Reader.TryReadFixedArray(EntryType.NativeObjects_RootReferenceId, out long[] rootRefIds);
            m_Reader.TryReadFixedArray(EntryType.NativeObjects_GCHandleIndex, out int[] gcHandles);
            m_Reader.TryReadFixedArray(EntryType.NativeObjects_HideFlags, out uint[] hideFlags);
            m_Reader.TryReadFixedArray(EntryType.NativeObjects_Flags, out uint[] flags);
            m_Reader.TryReadStringList(EntryType.NativeObjects_Name, out string[] names);

            int count = Math.Max(instanceIds.Length, Math.Max(sizes.Length, objTypeIdx.Length));
            for (int i = 0; i < count; i++)
            {
                int tIdx = i < objTypeIdx.Length ? objTypeIdx[i] : -1;
                string typeName = (tIdx >= 0 && tIdx < NativeTypeNames.Count) ? NativeTypeNames[tIdx] : "UnityObject";
                ulong sz = i < sizes.Length ? sizes[i] : 0UL;
                int instId = i < instanceIds.Length ? instanceIds[i] : 0;
                uint objFlags = i < flags.Length ? flags[i] : 0u;
                uint objHide = i < hideFlags.Length ? hideFlags[i] : 0u;

                var entry = new NativeObjectEntry
                {
                    Index = i,
                    TypeIndex = tIdx,
                    TypeName = typeName,
                    Name = (i < names.Length && !string.IsNullOrEmpty(names[i])) ? names[i] : $"<{typeName}>",
                    InstanceId = instId,
                    NativeAddress = i < addresses.Length ? addresses[i] : 0UL,
                    Size = new MemorySize(sz, sz),
                    RootReferenceId = i < rootRefIds.Length ? rootRefIds[i] : 0L,
                    GCHandleIndex = i < gcHandles.Length ? gcHandles[i] : -1,
                    HideFlags = objHide,
                    Flags = objFlags,
                    IsAsset = (objFlags & 1u) != 0u || IsLikelyAssetType(typeName),
                    IsDontDestroyOnLoad = (objFlags & 2u) != 0u
                };
                NativeObjects.Add(entry);
                if (instId != 0 && !m_InstanceIdToNativeIndex.ContainsKey(instId))
                    m_InstanceIdToNativeIndex[instId] = i;
            }
        }

        void LoadManagedObjectsAndConnections()
        {
            m_Reader.TryReadStringList(EntryType.TypeDescriptions_Name, out string[] managedTypeNames);
            m_Reader.TryReadFixedArray(EntryType.TypeDescriptions_Size, out int[] managedTypeSizes);
            m_Reader.TryReadFixedArray(EntryType.TypeDescriptions_TypeInfoAddress, out ulong[] typeInfoAddresses);
            m_Reader.TryReadFixedArray(EntryType.GCHandles_Target, out ulong[] gcTargets);

            // Map TypeInfoAddress -> type table index for accurate managed header resolution.
            var typeInfoToIndex = new Dictionary<ulong, int>(typeInfoAddresses.Length);
            for (int i = 0; i < typeInfoAddresses.Length; i++)
            {
                ulong ti = typeInfoAddresses[i];
                if (ti != 0UL && !typeInfoToIndex.ContainsKey(ti))
                    typeInfoToIndex[ti] = i;
            }

            // Index managed heap sections by start address for O(log S) header lookup without copying the whole heap.
            var heapSections = new List<HeapSectionDescriptor>();
            uint heapBlockIndex = 0u;
            if (m_Reader.TryReadFixedArray(EntryType.ManagedHeapSections_StartAddress, out ulong[] sectionStarts)
                && m_Reader.TryReadDynamicSliceTable(EntryType.ManagedHeapSections_Bytes, out heapBlockIndex, out ulong[] sectionSlices))
            {
                int secCount = Math.Min(sectionStarts.Length, sectionSlices.Length - 1);
                for (int s = 0; s < secCount; s++)
                {
                    ulong len = sectionSlices[s + 1] > sectionSlices[s] ? sectionSlices[s + 1] - sectionSlices[s] : 0UL;
                    if (sectionStarts[s] != 0UL && len > 0UL)
                    {
                        heapSections.Add(new HeapSectionDescriptor
                        {
                            StartAddress = sectionStarts[s],
                            ByteLength = len,
                            SliceOffsetInBlock = sectionSlices[s]
                        });
                    }
                }
                heapSections.Sort();
            }

            // Preserve exact GCHandleIndex -> ManagedObjects index mapping (never shift indices on addr == 0).
            var gcHandleToManagedIdx = new Dictionary<int, int>(gcTargets.Length);
            byte[] headerScratch = new byte[16];
            int ptrSize = (int)Metadata.PointerSize;

            for (int gcIdx = 0; gcIdx < gcTargets.Length; gcIdx++)
            {
                ulong addr = gcTargets[gcIdx];
                if (addr == 0UL)
                    continue;

                int resolvedTypeIdx = -1;
                if (heapSections.Count > 0 && TryReadHeapPointer(heapBlockIndex, heapSections, addr, ptrSize, headerScratch, out ulong headerWord))
                {
                    if (typeInfoToIndex.TryGetValue(headerWord, out int directIdx))
                    {
                        resolvedTypeIdx = directIdx;
                    }
                    else if (headerWord != 0UL && TryReadHeapPointer(heapBlockIndex, heapSections, headerWord, ptrSize, headerScratch, out ulong vtableClassWord)
                        && typeInfoToIndex.TryGetValue(vtableClassWord, out int indirectIdx))
                    {
                        resolvedTypeIdx = indirectIdx;
                    }
                }

                string typeName = (resolvedTypeIdx >= 0 && resolvedTypeIdx < managedTypeNames.Length && !string.IsNullOrEmpty(managedTypeNames[resolvedTypeIdx]))
                    ? managedTypeNames[resolvedTypeIdx]
                    : "System.Object";
                ulong sz = (resolvedTypeIdx >= 0 && resolvedTypeIdx < managedTypeSizes.Length && managedTypeSizes[resolvedTypeIdx] > 0)
                    ? (ulong)managedTypeSizes[resolvedTypeIdx]
                    : Math.Max(Metadata.ObjectHeaderSize, 16u);

                int managedIdx = ManagedObjects.Count;
                gcHandleToManagedIdx[gcIdx] = managedIdx;
                ManagedObjects.Add(new ManagedObjectEntry
                {
                    Index = managedIdx,
                    GCHandleIndex = gcIdx,
                    TypeIndex = resolvedTypeIdx,
                    TypeName = typeName,
                    Address = addr,
                    Size = new MemorySize(sz, sz)
                });
            }

            // Link native objects to managed objects via the unshifted gcHandleToManagedIdx map.
            for (int i = 0; i < NativeObjects.Count; i++)
            {
                int gcIdx = NativeObjects[i].GCHandleIndex;
                if (gcIdx >= 0 && gcHandleToManagedIdx.TryGetValue(gcIdx, out int managedIdx))
                {
                    var managed = ManagedObjects[managedIdx];
                    managed.NativeObjectIndex = i;
                    // If VM vtable indirection lived outside the captured managed heap sections, adopt the native wrapper type name.
                    if (managed.TypeIndex < 0 && !string.IsNullOrEmpty(NativeObjects[i].TypeName))
                        managed.TypeName = "UnityEngine." + NativeObjects[i].TypeName;

                    AddReferenceEdge(
                        new SourceIndex(SourceKind.ManagedObject, managedIdx),
                        new SourceIndex(SourceKind.NativeObject, i));
                }
            }

            // Load object-to-object connections into unmanaged dynamic buffers.
            if (m_Reader.TryReadFixedArray(EntryType.Connections_From, out int[] fromArr)
                && m_Reader.TryReadFixedArray(EntryType.Connections_To, out int[] toArr))
            {
                int connCount = Math.Min(fromArr.Length, toArr.Length);
                for (int i = 0; i < connCount; i++)
                {
                    m_ConnectionFromBuffer.Add(fromArr[i]);
                    m_ConnectionToBuffer.Add(toArr[i]);

                    SourceIndex src = ResolveConnectionNode(fromArr[i], gcHandleToManagedIdx);
                    SourceIndex dst = ResolveConnectionNode(toArr[i], gcHandleToManagedIdx);
                    if (src.Valid && dst.Valid)
                        AddReferenceEdge(src, dst);
                }
            }
        }

        bool TryReadHeapPointer(uint heapBlockIndex, List<HeapSectionDescriptor> sortedSections, ulong address, int ptrSize, byte[] scratch, out ulong value)
        {
            value = 0UL;
            int lo = 0;
            int hi = sortedSections.Count - 1;
            int found = -1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                var sec = sortedSections[mid];
                if (address < sec.StartAddress)
                {
                    hi = mid - 1;
                }
                else if (address >= sec.StartAddress + sec.ByteLength)
                {
                    lo = mid + 1;
                }
                else
                {
                    found = mid;
                    break;
                }
            }

            if (found < 0)
                return false;

            var section = sortedSections[found];
            ulong relOffset = address - section.StartAddress;
            if (relOffset + (ulong)ptrSize > section.ByteLength)
                return false;

            if (m_Reader.ReadBlockSlice(heapBlockIndex, section.SliceOffsetInBlock + relOffset, scratch, 0, ptrSize) != ptrSize)
                return false;

            value = ptrSize == 4 ? BitConverter.ToUInt32(scratch, 0) : BitConverter.ToUInt64(scratch, 0);
            return true;
        }

        SourceIndex ResolveConnectionNode(int rawIndex, Dictionary<int, int> gcHandleToManagedIdx)
        {
            if (rawIndex < 0)
                return SourceIndex.Invalid;
            if (rawIndex < NativeObjects.Count)
                return new SourceIndex(SourceKind.NativeObject, rawIndex);
            int gcIdx = rawIndex - NativeObjects.Count;
            if (gcHandleToManagedIdx.TryGetValue(gcIdx, out int managedIdx))
                return new SourceIndex(SourceKind.ManagedObject, managedIdx);
            return SourceIndex.Invalid;
        }

        void AddReferenceEdge(SourceIndex from, SourceIndex to)
        {
            if (!m_OutgoingRefs.TryGetValue(from, out var outs))
            {
                outs = new List<SourceIndex>(4);
                m_OutgoingRefs[from] = outs;
            }
            outs.Add(to);

            if (!m_IncomingRefs.TryGetValue(to, out var ins))
            {
                ins = new List<SourceIndex>(4);
                m_IncomingRefs[to] = ins;
            }
            ins.Add(from);
        }

        void LoadNativeAllocationsAndCallstacks()
        {
            m_Reader.TryReadStringList(EntryType.NativeMemoryLabels_Name, out string[] labelNames);
            m_Reader.TryReadStringList(EntryType.NativeMemoryRegions_Name, out string[] regionNames);

            // Root references lookup: RootReferenceId -> AreaName
            m_Reader.TryReadFixedArray(EntryType.NativeRootReferences_Id, out long[] rootRefIdsTable);
            m_Reader.TryReadStringList(EntryType.NativeRootReferences_AreaName, out string[] rootAreaNames);
            var rootIdToArea = new Dictionary<long, string>(rootRefIdsTable.Length);
            for (int i = 0; i < rootRefIdsTable.Length; i++)
            {
                string area = i < rootAreaNames.Length ? rootAreaNames[i] : string.Empty;
                if (!string.IsNullOrEmpty(area) && !rootIdToArea.ContainsKey(rootRefIdsTable[i]))
                    rootIdToArea[rootRefIdsTable[i]] = area;
            }

            // Callstack symbols lookup: SymbolAddress -> ReadableStackTrace
            m_Reader.TryReadFixedArray(EntryType.NativeCallstackSymbol_Symbol, out ulong[] symbolAddrs);
            m_Reader.TryReadStringList(EntryType.NativeCallstackSymbol_ReadableStackTrace, out string[] readableTraces);
            CallstackSymbols.AddRange(readableTraces);
            int symCount = Math.Min(symbolAddrs.Length, readableTraces.Length);
            for (int i = 0; i < symCount; i++)
            {
                if (!m_SymbolAddressToTrace.ContainsKey(symbolAddrs[i]))
                    m_SymbolAddressToTrace[symbolAddrs[i]] = readableTraces[i];
            }

            // Allocation sites lookup: AllocationSiteId -> (MemoryLabelIndex, CallstackSymbolAddresses[])
            m_Reader.TryReadFixedArray(EntryType.NativeAllocationSites_Id, out long[] siteIdsTable);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocationSites_MemoryLabelIndex, out int[] siteLabelIndices);
            m_Reader.TryReadDynamicArrayOf(EntryType.NativeAllocationSites_CallstackSymbols, out ulong[][] siteSymbolArrays);
            for (int i = 0; i < siteIdsTable.Length; i++)
            {
                long sid = siteIdsTable[i];
                if (!m_AllocationSitesById.ContainsKey(sid))
                {
                    m_AllocationSitesById[sid] = new AllocationSiteDescriptor
                    {
                        MemoryLabelIndex = i < siteLabelIndices.Length ? siteLabelIndices[i] : -1,
                        SymbolAddresses = i < siteSymbolArrays.Length ? siteSymbolArrays[i] : Array.Empty<ulong>()
                    };
                }
            }

            m_Reader.TryReadFixedArray(EntryType.NativeAllocations_Address, out ulong[] allocAddrs);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocations_Size, out ulong[] allocSizes);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocations_OverheadSize, out ulong[] overheadSizes);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocations_PaddingSize, out ulong[] paddingSizes);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocations_RootReferenceId, out long[] rootIds);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocations_AllocationSiteId, out long[] siteIds);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocations_MemoryRegionIndex, out int[] regionIdx);

            int allocCount = Math.Min(allocSizes.Length, 250000);
            for (int i = 0; i < allocCount; i++)
            {
                ulong sz = allocSizes[i];
                ulong ovh = i < overheadSizes.Length ? overheadSizes[i] : 0UL;
                ulong pad = i < paddingSizes.Length ? paddingSizes[i] : 0UL;
                int reg = i < regionIdx.Length ? regionIdx[i] : -1;
                long rootId = i < rootIds.Length ? rootIds[i] : 0L;
                long siteId = i < siteIds.Length ? siteIds[i] : -1L;

                // Resolve label via AllocationSiteId -> MemoryLabelIndex -> NativeMemoryLabels_Name
                string label = "Unrooted";
                if (m_AllocationSitesById.TryGetValue(siteId, out var siteDesc)
                    && siteDesc.MemoryLabelIndex >= 0
                    && siteDesc.MemoryLabelIndex < labelNames.Length
                    && !string.IsNullOrEmpty(labelNames[siteDesc.MemoryLabelIndex]))
                {
                    label = labelNames[siteDesc.MemoryLabelIndex];
                }

                // Resolve area via RootReferenceId -> NativeRootReferences_AreaName, fallback to NativeMemoryRegions_Name[reg]
                string area;
                if (rootId != 0L && rootIdToArea.TryGetValue(rootId, out string rootArea))
                {
                    area = rootArea;
                }
                else if (reg >= 0 && reg < regionNames.Length && !string.IsNullOrEmpty(regionNames[reg]))
                {
                    area = regionNames[reg];
                }
                else
                {
                    area = "Unrooted";
                }

                NativeAllocations.Add(new NativeAllocationEntry
                {
                    Index = i,
                    RegionIndex = reg,
                    RootReferenceId = rootId,
                    AllocationSiteId = siteId,
                    Address = i < allocAddrs.Length ? allocAddrs[i] : 0UL,
                    Size = new MemorySize(sz + ovh + pad, sz),
                    OverheadSize = ovh,
                    PaddingSize = pad,
                    AreaName = area,
                    LabelName = label
                });
            }

            // Allocator breakdown (Format v14+)
            m_Reader.TryReadStringList(EntryType.NativeAllocatorInfo_Name, out string[] allocNames);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocatorInfo_UsedSize, out ulong[] usedSizes);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocatorInfo_ReservedSize, out ulong[] reservedSizes);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocatorInfo_OverheadSize, out ulong[] allocOverheads);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocatorInfo_PeakUsedSize, out ulong[] peakSizes);
            m_Reader.TryReadFixedArray(EntryType.NativeAllocatorInfo_AllocationCount, out ulong[] allocCounts);

            int allocatorCount = Math.Max(allocNames.Length, usedSizes.Length);
            for (int i = 0; i < allocatorCount; i++)
            {
                NativeAllocators.Add(new NativeAllocatorEntry
                {
                    Name = i < allocNames.Length ? allocNames[i] : $"Allocator_{i}",
                    Identifier = (uint)i,
                    UsedSize = i < usedSizes.Length ? usedSizes[i] : 0UL,
                    ReservedSize = i < reservedSizes.Length ? reservedSizes[i] : 0UL,
                    OverheadSize = i < allocOverheads.Length ? allocOverheads[i] : 0UL,
                    PeakUsedSize = i < peakSizes.Length ? peakSizes[i] : 0UL,
                    AllocationCount = i < allocCounts.Length ? allocCounts[i] : 0UL
                });
            }
        }

        /// <summary>
        /// Resolves a native allocation's readable callstack frames via AllocationSiteId -> CallstackSymbols -> Symbol table.
        /// </summary>
        public void ResolveAllocationSiteCallstack(long siteId, ulong fallbackAddress, string fallbackLabel, bool includeAddress, StringBuilder destination)
        {
            if (destination == null)
                return;

            if (m_AllocationSitesById.TryGetValue(siteId, out var site)
                && site.SymbolAddresses != null
                && site.SymbolAddresses.Length > 0)
            {
                int frameLimit = Math.Min(site.SymbolAddresses.Length, 16);
                for (int i = 0; i < frameLimit; i++)
                {
                    if (i > 0)
                        destination.Append(" <- ");
                    ulong symAddr = site.SymbolAddresses[i];
                    if (m_SymbolAddressToTrace.TryGetValue(symAddr, out string readable) && !string.IsNullOrEmpty(readable))
                        destination.Append(CallstacksUtility.FormatCallstackFrame(readable, symAddr, includeAddress));
                    else
                        destination.Append(CallstacksUtility.FormatCallstackFrame(fallbackLabel, symAddr, true));
                }
                return;
            }

            destination.Append(CallstacksUtility.FormatCallstackFrame(fallbackLabel, fallbackAddress, includeAddress));
        }

        void LoadSystemMemoryRegions()
        {
            m_Reader.TryReadFixedArray(EntryType.SystemMemoryRegions_Address, out ulong[] addrs);
            m_Reader.TryReadFixedArray(EntryType.SystemMemoryRegions_Size, out ulong[] sizes);
            m_Reader.TryReadFixedArray(EntryType.SystemMemoryRegions_Resident, out ulong[] residents);
            m_Reader.TryReadFixedArray(EntryType.SystemMemoryRegions_Type, out uint[] types);
            m_Reader.TryReadStringList(EntryType.SystemMemoryRegions_Name, out string[] names);

            int count = Math.Max(addrs.Length, sizes.Length);
            for (int i = 0; i < count; i++)
            {
                SystemMemoryRegions.Add(new SystemMemoryRegionEntry
                {
                    Address = i < addrs.Length ? addrs[i] : 0UL,
                    CommittedSize = i < sizes.Length ? sizes[i] : 0UL,
                    ResidentSize = i < residents.Length ? residents[i] : 0UL,
                    RegionType = i < types.Length ? types[i] : 0u,
                    Name = i < names.Length ? names[i] : "Virtual Region"
                });
            }
        }

        void ComputeSummaryTotals()
        {
            ulong nativeC = 0UL, nativeR = 0UL;
            ulong gfxC = 0UL, gfxR = 0UL;
            ulong audioC = 0UL, audioR = 0UL;
            for (int i = 0; i < NativeObjects.Count; i++)
            {
                var obj = NativeObjects[i];
                if (IsGraphicsType(obj.TypeName))
                {
                    gfxC += obj.Size.Committed;
                    gfxR += obj.Size.Resident;
                }
                else if (IsAudioType(obj.TypeName))
                {
                    audioC += obj.Size.Committed;
                    audioR += obj.Size.Resident;
                }
                else
                {
                    nativeC += obj.Size.Committed;
                    nativeR += obj.Size.Resident;
                }
            }

            for (int i = 0; i < NativeAllocations.Count; i++)
            {
                nativeC += NativeAllocations[i].Size.Committed;
                nativeR += NativeAllocations[i].Size.Resident;
            }

            ulong managedC = 0UL, managedR = 0UL;
            for (int i = 0; i < ManagedObjects.Count; i++)
            {
                managedC += ManagedObjects[i].Size.Committed;
                managedR += ManagedObjects[i].Size.Resident;
            }

            ulong execC = 0UL, execR = 0UL;
            for (int i = 0; i < SystemMemoryRegions.Count; i++)
            {
                execC += SystemMemoryRegions[i].CommittedSize;
                execR += SystemMemoryRegions[i].ResidentSize;
            }

            ulong reservedExtra = 0UL;
            for (int i = 0; i < NativeAllocators.Count; i++)
            {
                if (NativeAllocators[i].ReservedSize > NativeAllocators[i].UsedSize)
                    reservedExtra += NativeAllocators[i].ReservedSize - NativeAllocators[i].UsedSize;
            }

            NativeMemory = new MemorySize(nativeC, nativeR);
            ManagedMemory = new MemorySize(managedC, managedR);
            GraphicsMemory = new MemorySize(gfxC, gfxR);
            AudioMemory = new MemorySize(audioC, audioR);
            ExecutablesAndMappedMemory = new MemorySize(execC, execR);
            UntrackedOrReservedMemory = new MemorySize(reservedExtra, 0UL);
            TotalMemory = NativeMemory + ManagedMemory + GraphicsMemory + AudioMemory + ExecutablesAndMappedMemory + UntrackedOrReservedMemory;
        }

        void DetectLeakedManagedShellsAndTopIssues()
        {
            TopIssues.Clear();
            int leakedShells = 0;
            ulong leakedBytes = 0UL;
            for (int i = 0; i < ManagedObjects.Count; i++)
            {
                var m = ManagedObjects[i];
                if (m.TypeIndex >= 0 && m.NativeObjectIndex < 0 && IsUnityObjectManagedType(m.TypeName))
                {
                    m.IsLeakedManagedShell = true;
                    leakedShells++;
                    leakedBytes += m.Size.Committed;
                }
            }
            LeakedManagedShellCount = leakedShells;

            if (leakedShells > 0)
            {
                TopIssues.Add(new SnapshotIssueItem
                {
                    Severity = "Warning",
                    Title = "Leaked Managed Shells",
                    Description = $"{leakedShells} managed UnityEngine.Object wrapper(s) remain alive after their native object was destroyed.",
                    AffectedCount = leakedShells,
                    AffectedSize = new MemorySize(leakedBytes, leakedBytes)
                });
            }

            var nameCounts = new Dictionary<string, (int count, ulong size)>(StringComparer.Ordinal);
            for (int i = 0; i < NativeObjects.Count; i++)
            {
                var n = NativeObjects[i];
                if (string.IsNullOrEmpty(n.Name) || n.Name[0] == '<')
                    continue;
                string key = n.TypeName + "::" + n.Name;
                if (nameCounts.TryGetValue(key, out var existing))
                    nameCounts[key] = (existing.count + 1, existing.size + n.Size.Committed);
                else
                    nameCounts[key] = (1, n.Size.Committed);
            }

            int duplicateGroups = 0;
            ulong duplicateBytes = 0UL;
            foreach (var kv in nameCounts)
            {
                if (kv.Value.count > 1)
                {
                    duplicateGroups++;
                    duplicateBytes += kv.Value.size;
                }
            }

            if (duplicateGroups > 0)
            {
                TopIssues.Add(new SnapshotIssueItem
                {
                    Severity = "Info",
                    Title = "Potential Duplicate Assets",
                    Description = $"{duplicateGroups} object name/type group(s) have multiple live instances.",
                    AffectedCount = duplicateGroups,
                    AffectedSize = new MemorySize(duplicateBytes, duplicateBytes)
                });
            }
        }

        public IReadOnlyList<SourceIndex> GetOutgoingReferences(SourceIndex item)
        {
            return m_OutgoingRefs.TryGetValue(item, out var list) ? (IReadOnlyList<SourceIndex>)list : Array.Empty<SourceIndex>();
        }

        public IReadOnlyList<SourceIndex> GetIncomingReferences(SourceIndex item)
        {
            return m_IncomingRefs.TryGetValue(item, out var list) ? (IReadOnlyList<SourceIndex>)list : Array.Empty<SourceIndex>();
        }

        public ReferencePathResult FindShortestPathToRoot(SourceIndex target)
        {
            var result = new ReferencePathResult();
            if (!target.Valid)
                return result;

            ComputeSingleShortestPath(target, result.NativePath, out RootBindingStrength strength, out string rootLabel);
            result.RootStrength = strength;
            result.RootLabel = rootLabel;

            if (target.Kind == SourceKind.NativeObject && target.Index < NativeObjects.Count)
            {
                var incoming = GetIncomingReferences(target);
                for (int i = 0; i < incoming.Count; i++)
                {
                    if (incoming[i].Kind == SourceKind.ManagedObject)
                    {
                        ComputeSingleShortestPath(incoming[i], result.ManagedPath, out _, out _);
                        break;
                    }
                }
            }

            return result;
        }

        void ComputeSingleShortestPath(SourceIndex start, List<SourceIndex> pathOut, out RootBindingStrength bestStrength, out string rootLabel)
        {
            pathOut.Clear();
            bestStrength = RootBindingStrength.Unrooted;
            rootLabel = "Unrooted";

            var visited = new HashSet<SourceIndex> { start };
            var parent = new Dictionary<SourceIndex, SourceIndex>();
            var queue = new Queue<SourceIndex>();
            queue.Enqueue(start);

            SourceIndex bestRoot = start;
            bestStrength = ClassifyRootStrength(start);
            rootLabel = FormatNodeLabel(start);

            const int maxVisited = 4096;
            while (queue.Count > 0 && visited.Count < maxVisited)
            {
                SourceIndex cur = queue.Dequeue();
                var incoming = GetIncomingReferences(cur);
                if (incoming.Count == 0)
                {
                    var s = ClassifyRootStrength(cur);
                    if (s > bestStrength || (s == bestStrength && bestRoot == start && cur != start))
                    {
                        bestStrength = s;
                        bestRoot = cur;
                        rootLabel = FormatNodeLabel(cur);
                    }
                    continue;
                }

                for (int i = 0; i < incoming.Count; i++)
                {
                    var prev = incoming[i];
                    if (visited.Add(prev))
                    {
                        parent[prev] = cur;
                        var s = ClassifyRootStrength(prev);
                        if (s > bestStrength)
                        {
                            bestStrength = s;
                            bestRoot = prev;
                            rootLabel = FormatNodeLabel(prev);
                        }
                        queue.Enqueue(prev);
                    }
                }
            }

            SourceIndex cursor = bestRoot;
            int guard = 0;
            while (guard++ < 128)
            {
                pathOut.Add(cursor);
                if (cursor == start || !parent.TryGetValue(cursor, out SourceIndex next))
                    break;
                cursor = next;
            }
        }

        RootBindingStrength ClassifyRootStrength(SourceIndex node)
        {
            if (node.Kind == SourceKind.NativeObject && node.Index < NativeObjects.Count)
            {
                var n = NativeObjects[node.Index];
                if (n.IsDontDestroyOnLoad) return RootBindingStrength.SceneOrPersistent;
                if (n.IsAsset) return RootBindingStrength.Asset;
                if (n.RootReferenceId != 0L) return RootBindingStrength.NativeRoot;
            }
            if (node.Kind == SourceKind.ManagedObject && node.Index < ManagedObjects.Count)
            {
                return RootBindingStrength.GCHandle;
            }
            return RootBindingStrength.Unrooted;
        }

        public ImpactAnalysisResult ComputeImpact(SourceIndex item)
        {
            var res = new ImpactAnalysisResult();
            if (!item.Valid)
                return res;

            res.SelfSize = GetNodeSize(item);
            if (item.Kind == SourceKind.NativeObject && item.Index < NativeObjects.Count)
                res.IsAssetLifetime = NativeObjects[item.Index].IsAsset;

            var outgoing = GetOutgoingReferences(item);
            res.DirectReferenceCount = outgoing.Count;
            ulong propCommitted = 0UL;
            ulong propResident = 0UL;
            for (int i = 0; i < outgoing.Count; i++)
            {
                var child = outgoing[i];
                var childSize = GetNodeSize(child);
                int inDegree = Math.Max(1, GetIncomingReferences(child).Count);
                propCommitted += childSize.Committed / (ulong)inDegree;
                propResident += childSize.Resident / (ulong)inDegree;
            }
            res.ReferencedImpactSize = new MemorySize(propCommitted, propResident);
            return res;
        }

        public MemorySize GetNodeSize(SourceIndex node)
        {
            if (node.Kind == SourceKind.NativeObject && node.Index >= 0 && node.Index < NativeObjects.Count)
                return NativeObjects[node.Index].Size;
            if (node.Kind == SourceKind.ManagedObject && node.Index >= 0 && node.Index < ManagedObjects.Count)
                return ManagedObjects[node.Index].Size;
            if (node.Kind == SourceKind.NativeAllocation && node.Index >= 0 && node.Index < NativeAllocations.Count)
                return NativeAllocations[node.Index].Size;
            return MemorySize.Zero;
        }

        public string FormatNodeLabel(SourceIndex node)
        {
            bool truncate = MemoryProfilerSettings.MemoryProfilerTruncateTypes;
            if (node.Kind == SourceKind.NativeObject && node.Index >= 0 && node.Index < NativeObjects.Count)
            {
                var n = NativeObjects[node.Index];
                return $"{n.Name} ({StringTools.TruncateTypeName(n.TypeName, truncate)})";
            }
            if (node.Kind == SourceKind.ManagedObject && node.Index >= 0 && node.Index < ManagedObjects.Count)
            {
                var m = ManagedObjects[node.Index];
                return $"{StringTools.TruncateTypeName(m.TypeName, truncate)} @ {StringTools.FormatHexAddress(m.Address)}";
            }
            if (node.Kind == SourceKind.NativeAllocation && node.Index >= 0 && node.Index < NativeAllocations.Count)
            {
                var a = NativeAllocations[node.Index];
                return $"{a.AreaName}/{a.LabelName} @ {StringTools.FormatHexAddress(a.Address)}";
            }
            return "<Unknown>";
        }

        public List<AnalysisTableRow> BuildUnityObjectsRows(bool grouped, string searchFilter)
        {
            bool truncate = MemoryProfilerSettings.MemoryProfilerTruncateTypes;
            var rows = new List<AnalysisTableRow>();

            if (!grouped)
            {
                for (int i = 0; i < NativeObjects.Count; i++)
                {
                    var obj = NativeObjects[i];
                    string typeDisplay = StringTools.TruncateTypeName(obj.TypeName, truncate);
                    if (!MatchesFilter(obj.Name, typeDisplay, obj.NativeAddress, searchFilter))
                        continue;

                    rows.Add(new AnalysisTableRow
                    {
                        Category = "Unity Objects",
                        Name = obj.Name,
                        TypeName = typeDisplay,
                        ItemCount = 1,
                        Size = obj.Size,
                        Address = obj.NativeAddress,
                        InstanceId = obj.InstanceId,
                        SourceIndex = new SourceIndex(SourceKind.NativeObject, i),
                        Notes = obj.IsAsset ? "Asset" : "Scene/Runtime"
                    });
                }
            }
            else
            {
                var groups = new Dictionary<string, AnalysisTableRow>(StringComparer.Ordinal);
                for (int i = 0; i < NativeObjects.Count; i++)
                {
                    var obj = NativeObjects[i];
                    string typeDisplay = StringTools.TruncateTypeName(obj.TypeName, truncate);
                    if (!MatchesFilter(obj.Name, typeDisplay, obj.NativeAddress, searchFilter))
                        continue;

                    if (!groups.TryGetValue(typeDisplay, out var row))
                    {
                        row = new AnalysisTableRow
                        {
                            Category = "Unity Objects",
                            Name = typeDisplay,
                            TypeName = typeDisplay,
                            ItemCount = 0,
                            Size = MemorySize.Zero,
                            SourceIndex = new SourceIndex(SourceKind.NativeObject, i)
                        };
                        groups[typeDisplay] = row;
                        rows.Add(row);
                    }
                    row.ItemCount++;
                    row.Size += obj.Size;
                }
            }

            rows.Sort((a, b) => b.Size.Committed.CompareTo(a.Size.Committed));
            return rows;
        }

        public List<AnalysisTableRow> BuildAllOfMemoryRows(bool showReservedBreakdown, string searchFilter)
        {
            var rows = new List<AnalysisTableRow>();
            AddCategoryRowIfMatch(rows, "Native", "Native Objects & Allocations", "Native", NativeObjects.Count + NativeAllocations.Count, NativeMemory, searchFilter);
            AddCategoryRowIfMatch(rows, "Managed", "Managed Heap Objects", "Managed", ManagedObjects.Count, ManagedMemory, searchFilter);
            AddCategoryRowIfMatch(rows, "Graphics", "Graphics Resources", "Graphics", 1, GraphicsMemory, searchFilter);
            AddCategoryRowIfMatch(rows, "Audio", "Audio Resources", "Audio", 1, AudioMemory, searchFilter);
            AddCategoryRowIfMatch(rows, "Executables & Mapped", "System & Mapped Regions", "OS", SystemMemoryRegions.Count, ExecutablesAndMappedMemory, searchFilter);

            if (showReservedBreakdown && NativeAllocators.Count > 0)
            {
                for (int i = 0; i < NativeAllocators.Count; i++)
                {
                    var a = NativeAllocators[i];
                    ulong unusedReserved = a.ReservedSize > a.UsedSize ? a.ReservedSize - a.UsedSize : 0UL;
                    AddCategoryRowIfMatch(rows, "Reserved", a.Name, "Allocator", (int)Math.Min(a.AllocationCount, int.MaxValue), new MemorySize(unusedReserved, 0UL), searchFilter);
                }
            }
            else
            {
                AddCategoryRowIfMatch(rows, "Untracked/Reserved", "Reserved Allocator Memory", "Unrooted", NativeAllocators.Count, UntrackedOrReservedMemory, searchFilter);
            }

            rows.Sort((a, b) => b.Size.Committed.CompareTo(a.Size.Committed));
            return rows;
        }

        public List<AnalysisTableRow> BuildMemoryMapRows(string searchFilter)
        {
            var rows = new List<AnalysisTableRow>();
            for (int i = 0; i < SystemMemoryRegions.Count; i++)
            {
                var r = SystemMemoryRegions[i];
                string typeStr = $"RegionType_{r.RegionType}";
                if (!MatchesFilter(r.Name, typeStr, r.Address, searchFilter))
                    continue;

                rows.Add(new AnalysisTableRow
                {
                    Category = "Memory Map",
                    Name = r.Name,
                    TypeName = typeStr,
                    ItemCount = 1,
                    Size = new MemorySize(r.CommittedSize, r.ResidentSize),
                    Address = r.Address,
                    SourceIndex = new SourceIndex(SourceKind.SystemRegion, i)
                });
            }
            rows.Sort((a, b) => b.Size.Committed.CompareTo(a.Size.Committed));
            return rows;
        }

        static void AddCategoryRowIfMatch(List<AnalysisTableRow> rows, string category, string name, string typeName, int count, MemorySize size, string filter)
        {
            if (!MatchesFilter(name, typeName, 0UL, filter) && !StringTools.ContainsIgnoreCase(category, filter))
                return;
            rows.Add(new AnalysisTableRow
            {
                Category = category,
                Name = name,
                TypeName = typeName,
                ItemCount = count,
                Size = size
            });
        }

        static bool MatchesFilter(string name, string typeName, ulong address, string filter)
        {
            if (string.IsNullOrEmpty(filter))
                return true;
            if (StringTools.ContainsIgnoreCase(name, filter))
                return true;
            if (StringTools.ContainsIgnoreCase(typeName, filter))
                return true;
            if (address != 0UL && StringTools.ContainsIgnoreCase(StringTools.FormatHexAddress(address), filter))
                return true;
            return false;
        }

        static bool IsGraphicsType(string typeName)
        {
            return !string.IsNullOrEmpty(typeName) && (
                typeName.IndexOf("Texture", StringComparison.OrdinalIgnoreCase) >= 0
                || typeName.IndexOf("Mesh", StringComparison.OrdinalIgnoreCase) >= 0
                || typeName.IndexOf("Shader", StringComparison.OrdinalIgnoreCase) >= 0
                || typeName.IndexOf("Material", StringComparison.OrdinalIgnoreCase) >= 0
                || typeName.IndexOf("ComputeBuffer", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        static bool IsAudioType(string typeName)
        {
            return !string.IsNullOrEmpty(typeName)
                && typeName.IndexOf("Audio", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool IsLikelyAssetType(string typeName)
        {
            return IsGraphicsType(typeName)
                || IsAudioType(typeName)
                || (!string.IsNullOrEmpty(typeName) && (
                    typeName.IndexOf("AnimationClip", StringComparison.OrdinalIgnoreCase) >= 0
                    || typeName.IndexOf("Font", StringComparison.OrdinalIgnoreCase) >= 0
                    || typeName.IndexOf("Sprite", StringComparison.OrdinalIgnoreCase) >= 0));
        }

        static bool IsUnityObjectManagedType(string typeName)
        {
            return !string.IsNullOrEmpty(typeName) && (
                typeName.StartsWith("UnityEngine.", StringComparison.Ordinal)
                || typeName.IndexOf("Behaviour", StringComparison.Ordinal) >= 0
                || typeName.IndexOf("ScriptableObject", StringComparison.Ordinal) >= 0);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            m_Reader?.Dispose();
            m_Reader = null;
            m_ConnectionFromBuffer.Dispose();
            m_ConnectionToBuffer.Dispose();
            m_OutgoingRefs.Clear();
            m_IncomingRefs.Clear();
            m_InstanceIdToNativeIndex.Clear();
            m_AllocationSitesById.Clear();
            m_SymbolAddressToTrace.Clear();
            NativeObjects.Clear();
            ManagedObjects.Clear();
            NativeAllocations.Clear();
            NativeAllocators.Clear();
            SystemMemoryRegions.Clear();
            CallstackSymbols.Clear();
        }
    }
}
