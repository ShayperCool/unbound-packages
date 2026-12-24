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
    public readonly struct ProfilerMarker<TP1> where TP1 : unmanaged
    {
#if ENABLE_PROFILER
        [NativeDisableUnsafePtrRestriction]
        readonly IntPtr m_Ptr;
#endif

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerMarker(string name, string param1Name)
            : this(ProfilerCategory.Scripts, name, param1Name)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerMarker(ProfilerCategory category, string name, string param1Name)
        {
            byte type1 = ProfilerUtility.GetProfilerMarkerDataType<TP1>();
#if ENABLE_PROFILER
            m_Ptr = ProfilerUnsafeUtility.CreateMarker(name, category, MarkerFlags.Default, 1);
            if (m_Ptr != IntPtr.Zero)
                ProfilerUnsafeUtility.SetMarkerMetadata(m_Ptr, 0, param1Name, type1, (byte)ProfilerMarkerDataUnit.Undefined);
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Begin(TP1 p1)
        {
#if ENABLE_PROFILER
            if (m_Ptr == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData
                {
                    Type = ProfilerUtility.GetProfilerMarkerDataType<TP1>(),
                    Size = (uint)sizeof(TP1),
                    Ptr = &p1,
                };
                ProfilerUnsafeUtility.BeginSampleWithMetadata(m_Ptr, 1, &data);
            }
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void End()
        {
#if ENABLE_PROFILER
            if (m_Ptr != IntPtr.Zero)
                ProfilerUnsafeUtility.EndSample(m_Ptr);
#endif
        }

        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AutoScope Auto(TP1 p1)
        {
#if ENABLE_PROFILER
            Begin(p1);
            return new AutoScope(m_Ptr);
#else
            return default;
#endif
        }

        public readonly struct AutoScope : IDisposable
        {
#if ENABLE_PROFILER
            [NativeDisableUnsafePtrRestriction]
            readonly IntPtr m_Ptr;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            internal AutoScope(IntPtr ptr)
            {
                m_Ptr = ptr;
            }
#endif

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Dispose()
            {
#if ENABLE_PROFILER
                if (m_Ptr != IntPtr.Zero)
                    ProfilerUnsafeUtility.EndSample(m_Ptr);
#endif
            }
        }
    }
}
