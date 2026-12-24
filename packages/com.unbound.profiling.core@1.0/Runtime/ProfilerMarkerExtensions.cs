using System;
using System.Diagnostics;
using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

namespace Unity.Profiling
{
    public static class ProfilerMarkerExtension
    {
        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Begin(this ProfilerMarker marker, int metadata)
        {
#if ENABLE_PROFILER
            IntPtr handle = marker.Handle;
            if (handle == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = (byte)ProfilerMarkerDataType.Int32,
                    Size = sizeof(int),
                    Ptr = &metadata,
                };
                ProfilerUnsafeUtility.BeginSampleWithMetadata(handle, 1, &data);
            }
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Begin(this ProfilerMarker marker, uint metadata)
        {
#if ENABLE_PROFILER
            IntPtr handle = marker.Handle;
            if (handle == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = (byte)ProfilerMarkerDataType.UInt32,
                    Size = sizeof(uint),
                    Ptr = &metadata,
                };
                ProfilerUnsafeUtility.BeginSampleWithMetadata(handle, 1, &data);
            }
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Begin(this ProfilerMarker marker, long metadata)
        {
#if ENABLE_PROFILER
            IntPtr handle = marker.Handle;
            if (handle == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = (byte)ProfilerMarkerDataType.Int64,
                    Size = sizeof(long),
                    Ptr = &metadata,
                };
                ProfilerUnsafeUtility.BeginSampleWithMetadata(handle, 1, &data);
            }
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Begin(this ProfilerMarker marker, ulong metadata)
        {
#if ENABLE_PROFILER
            IntPtr handle = marker.Handle;
            if (handle == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = (byte)ProfilerMarkerDataType.UInt64,
                    Size = sizeof(ulong),
                    Ptr = &metadata,
                };
                ProfilerUnsafeUtility.BeginSampleWithMetadata(handle, 1, &data);
            }
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Begin(this ProfilerMarker marker, float metadata)
        {
#if ENABLE_PROFILER
            IntPtr handle = marker.Handle;
            if (handle == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = (byte)ProfilerMarkerDataType.Float,
                    Size = sizeof(float),
                    Ptr = &metadata,
                };
                ProfilerUnsafeUtility.BeginSampleWithMetadata(handle, 1, &data);
            }
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Begin(this ProfilerMarker marker, double metadata)
        {
#if ENABLE_PROFILER
            IntPtr handle = marker.Handle;
            if (handle == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = (byte)ProfilerMarkerDataType.Double,
                    Size = sizeof(double),
                    Ptr = &metadata,
                };
                ProfilerUnsafeUtility.BeginSampleWithMetadata(handle, 1, &data);
            }
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Begin(this ProfilerMarker marker, string metadata)
        {
#if ENABLE_PROFILER
            uint size = (uint)(metadata.Length + 1) * sizeof(char);
            IntPtr handle = marker.Handle;
            if (handle == IntPtr.Zero)
                return;

            unsafe
            {
                fixed (char* ptr = metadata)
                {
                    var data = new ProfilerMarkerData
                    {
                        Type = (byte)ProfilerMarkerDataType.String16,
                        Size = size,
                        Ptr = ptr,
                    };
                    ProfilerUnsafeUtility.BeginSampleWithMetadata(handle, 1, &data);
                }
            }
#endif
        }
    }
}
