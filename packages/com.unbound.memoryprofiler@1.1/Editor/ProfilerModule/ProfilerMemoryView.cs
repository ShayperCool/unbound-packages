// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System.ComponentModel;

namespace Unity.MemoryProfiler.Editor.MemoryProfilerModule
{
    /// <summary>
    /// Display mode for the Profiler Window's Memory module details view.
    /// Retained for SemVer public API backwards compatibility.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public enum ProfilerMemoryView
    {
        Simple = 0,
        Detailed = 1
    }
}
