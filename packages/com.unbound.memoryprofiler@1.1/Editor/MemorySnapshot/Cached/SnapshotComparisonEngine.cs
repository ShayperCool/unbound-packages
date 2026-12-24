// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Collections.Generic;

namespace Unity.MemoryProfiler.Editor
{
    internal enum SnapshotDiffStatus
    {
        Same = 0,
        Added = 1,
        Removed = 2,
        Modified = 3
    }

#pragma warning disable CS0618
    internal sealed class SnapshotComparisonRow : UI.IComparableItemData
#pragma warning restore CS0618
    {
        public string Name { get; set; } = string.Empty;
        public string TypeName = string.Empty;
        public int CountA;
        public int CountB;
        public int CountDelta => CountB - CountA;
        public MemorySize SizeA;
        public MemorySize SizeB;
        public long CommittedDelta => (long)SizeB.Committed - (long)SizeA.Committed;
        public long ResidentDelta => (long)SizeB.Resident - (long)SizeA.Resident;
        public SnapshotDiffStatus Status;

#pragma warning disable CS0618
        ulong UI.IComparableItemData.Size => SizeB.Committed >= SizeA.Committed
            ? SizeB.Committed - SizeA.Committed
            : SizeA.Committed - SizeB.Committed;
#pragma warning restore CS0618
    }

    internal sealed class SnapshotComparisonResult
    {
        public CachedSnapshot SnapshotA;
        public CachedSnapshot SnapshotB;
        public bool SameSession;
        public readonly List<SnapshotComparisonRow> Rows = new List<SnapshotComparisonRow>();
        public long TotalCommittedDelta;
        public long TotalResidentDelta;
    }

    /// <summary>
    /// Compares two loaded snapshots across Native Objects, Managed Objects, and Native Allocations,
    /// matching by InstanceID within the same session or by (TypeName, Name) grouping across sessions.
    /// </summary>
    internal static class SnapshotComparisonEngine
    {
        public static SnapshotComparisonResult Compare(CachedSnapshot snapshotA, CachedSnapshot snapshotB, bool matchByInstanceIdIfSameSession = true, string searchFilter = null)
        {
            var result = new SnapshotComparisonResult
            {
                SnapshotA = snapshotA,
                SnapshotB = snapshotB
            };

            if (snapshotA == null || snapshotB == null)
                return result;

            result.SameSession = !string.IsNullOrEmpty(snapshotA.Metadata.SessionKey)
                && string.Equals(snapshotA.Metadata.SessionKey, snapshotB.Metadata.SessionKey, StringComparison.Ordinal);

            bool useInstanceId = matchByInstanceIdIfSameSession && result.SameSession;
            var map = new Dictionary<string, SnapshotComparisonRow>(StringComparer.Ordinal);

            AccumulateSnapshot(snapshotA, isA: true, useInstanceId, map);
            AccumulateSnapshot(snapshotB, isA: false, useInstanceId, map);

            foreach (var row in map.Values)
            {
                if (!string.IsNullOrEmpty(searchFilter)
                    && !StringTools.ContainsIgnoreCase(row.Name, searchFilter)
                    && !StringTools.ContainsIgnoreCase(row.TypeName, searchFilter))
                {
                    continue;
                }

                if (row.CountA == 0 && row.CountB > 0)
                    row.Status = SnapshotDiffStatus.Added;
                else if (row.CountA > 0 && row.CountB == 0)
                    row.Status = SnapshotDiffStatus.Removed;
                else if (row.CommittedDelta == 0L && row.ResidentDelta == 0L && row.CountDelta == 0)
                    row.Status = SnapshotDiffStatus.Same;
                else
                    row.Status = SnapshotDiffStatus.Modified;

                result.Rows.Add(row);
            }

            result.Rows.Sort((x, y) => UnsignedAbs(y.CommittedDelta).CompareTo(UnsignedAbs(x.CommittedDelta)));
            result.TotalCommittedDelta = (long)snapshotB.TotalMemory.Committed - (long)snapshotA.TotalMemory.Committed;
            result.TotalResidentDelta = (long)snapshotB.TotalMemory.Resident - (long)snapshotA.TotalMemory.Resident;
            return result;
        }

        static ulong UnsignedAbs(long value)
        {
            if (value == long.MinValue)
                return (ulong)long.MaxValue + 1UL;
            return (ulong)(value < 0L ? -value : value);
        }

        static void AccumulateSnapshot(CachedSnapshot snap, bool isA, bool useInstanceId, Dictionary<string, SnapshotComparisonRow> map)
        {
            bool truncate = MemoryProfilerSettings.MemoryProfilerTruncateTypes;

            for (int i = 0; i < snap.NativeObjects.Count; i++)
            {
                var obj = snap.NativeObjects[i];
                string typeDisplay = StringTools.TruncateTypeName(obj.TypeName, truncate);
                string key = (useInstanceId && obj.InstanceId != 0)
                    ? $"N:ID:{obj.InstanceId}"
                    : $"N:{typeDisplay}::{obj.Name}";
                AddSample(map, key, obj.Name, typeDisplay, obj.Size, isA);
            }

            for (int i = 0; i < snap.ManagedObjects.Count; i++)
            {
                var obj = snap.ManagedObjects[i];
                string typeDisplay = StringTools.TruncateTypeName(obj.TypeName, truncate);
                string key = $"M:{typeDisplay}";
                AddSample(map, key, typeDisplay, "Managed", obj.Size, isA);
            }

            for (int i = 0; i < snap.NativeAllocations.Count; i++)
            {
                var alloc = snap.NativeAllocations[i];
                string groupName = string.IsNullOrEmpty(alloc.LabelName) ? alloc.AreaName : $"{alloc.AreaName}/{alloc.LabelName}";
                string key = $"A:{groupName}";
                AddSample(map, key, groupName, "Native Allocation", alloc.Size, isA);
            }
        }

        static void AddSample(Dictionary<string, SnapshotComparisonRow> map, string key, string name, string typeDisplay, MemorySize size, bool isA)
        {
            if (!map.TryGetValue(key, out var row))
            {
                row = new SnapshotComparisonRow
                {
                    Name = name,
                    TypeName = typeDisplay
                };
                map[key] = row;
            }

            if (isA)
            {
                row.CountA++;
                row.SizeA += size;
            }
            else
            {
                row.CountB++;
                row.SizeB += size;
            }
        }
    }
}
