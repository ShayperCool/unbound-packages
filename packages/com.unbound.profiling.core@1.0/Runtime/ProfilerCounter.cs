using System;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

namespace Unity.Profiling
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct ProfilerCounter<T> where T : unmanaged
    {
#if ENABLE_PROFILER
        [NativeDisableUnsafePtrRestriction]
        readonly IntPtr m_Ptr;
#endif

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounter(ProfilerCategory category, string name, ProfilerMarkerDataUnit dataUnit)
        {
            byte dataType = ProfilerUtility.GetProfilerMarkerDataType<T>();
#if ENABLE_PROFILER
            m_Ptr = ProfilerUnsafeUtility.CreateMarker(name, category, MarkerFlags.Counter, 1);
            if (m_Ptr != IntPtr.Zero)
                ProfilerUnsafeUtility.SetMarkerMetadata(m_Ptr, 0, string.Empty, dataType, (byte)dataUnit);
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sample(T value)
        {
#if ENABLE_PROFILER
            if (m_Ptr == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = ProfilerUtility.GetProfilerMarkerDataType<T>(),
                    Size = (uint)sizeof(T),
                    Ptr = &value,
                };
                ProfilerUnsafeUtility.SingleSampleWithMetadata(m_Ptr, 1, &data);
            }
#endif
        }
    }
}
