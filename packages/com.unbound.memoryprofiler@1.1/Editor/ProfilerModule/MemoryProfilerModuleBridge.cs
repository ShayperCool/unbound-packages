// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using Unity.Profiling.Editor;
using UnityEditor;

#if MEMORY_PROFILER_MODULE_BINDING_USES_CORRECT_NAMESPACE
namespace Unity.MemoryProfiler.MemoryProfilerModule.Editor
#else
namespace Unity.MemoryProfiler.Editor.MemoryProfilerModule
#endif
{
    /// <summary>
    /// Reflection hook discovered automatically by Unity's built-in ProfilerWindow Memory module
    /// to override its details pane with the Memory Profiler package controller.
    /// </summary>
    internal static class MemoryProfilerModuleBridge
    {
        public static Func<ProfilerWindow, ProfilerModuleViewController> CreateDetailsViewController { get; set; }
    }
}
