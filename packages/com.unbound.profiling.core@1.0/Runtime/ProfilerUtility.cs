using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

namespace Unity.Profiling
{
    internal static class ProfilerUtility
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte GetProfilerMarkerDataType<T>()
        {
            if (typeof(T) == typeof(int))
                return (byte)ProfilerMarkerDataType.Int32;
            if (typeof(T) == typeof(uint))
                return (byte)ProfilerMarkerDataType.UInt32;
            if (typeof(T) == typeof(long))
                return (byte)ProfilerMarkerDataType.Int64;
            if (typeof(T) == typeof(ulong))
                return (byte)ProfilerMarkerDataType.UInt64;
            if (typeof(T) == typeof(float))
                return (byte)ProfilerMarkerDataType.Float;
            if (typeof(T) == typeof(double))
                return (byte)ProfilerMarkerDataType.Double;

            return ThrowUnsupportedType<T>();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static byte ThrowUnsupportedType<T>()
        {
            throw new ArgumentException($"Type '{typeof(T)}' is not a supported profiler scalar type.");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ProfilerMarkerData2
    {
        public ProfilerMarkerData Data0;
        public ProfilerMarkerData Data1;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ProfilerMarkerData3
    {
        public ProfilerMarkerData Data0;
        public ProfilerMarkerData Data1;
        public ProfilerMarkerData Data2;
    }
}
