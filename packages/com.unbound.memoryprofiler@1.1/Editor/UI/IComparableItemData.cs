// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;

namespace Unity.MemoryProfiler.Editor.UI
{
    /// <summary>
    /// Represents a memory item with a display name and byte size for comparison and sorting.
    /// </summary>
    [Obsolete("Will be removed in a future release")]
    public interface IComparableItemData
    {
        string Name { get; }
        ulong Size { get; }
    }
}
