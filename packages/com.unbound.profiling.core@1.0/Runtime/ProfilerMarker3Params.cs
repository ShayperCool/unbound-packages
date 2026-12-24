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
    public readonly struct ProfilerMarker<TP1, TP2, TP3>
        where TP1 : unmanaged
        where TP2 : unmanaged
        where TP3 : unmanaged
    {
#if ENABLE_PROFILER
        [NativeDisableUnsafePtrRestriction]
        readonly IntPtr m_Ptr;
#endif

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerMarker(string name, string param1Name, string param2Name, string param3Name)
            : this(ProfilerCategory.Scripts, name, param1Name, param2Name, param3Name)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerMarker(ProfilerCategory category, string name, string param1Name, string param2Name, string param3Name)
        {
            byte type1 = ProfilerUtility.GetProfilerMarkerDataType<TP1>();
            byte type2 = ProfilerUtility.GetProfilerMarkerDataType<TP2>();
            byte type3 = ProfilerUtility.GetProfilerMarkerDataType<TP3>();
#if ENABLE_PROFILER
            m_Ptr = ProfilerUnsafeUtility.CreateMarker(name, category, MarkerFlags.Default, 3);
            if (m_Ptr != IntPtr.Zero)
            {
                ProfilerUnsafeUtility.SetMarkerMetadata(m_Ptr, 0, param1Name, type1, (byte)ProfilerMarkerDataUnit.Undefined);
                ProfilerUnsafeUtility.SetMarkerMetadata(m_Ptr, 1, param2Name, type2, (byte)ProfilerMarkerDataUnit.Undefined);
                ProfilerUnsafeUtility.SetMarkerMetadata(m_Ptr, 2, param3Name, type3, (byte)ProfilerMarkerDataUnit.Undefined);
            }
#endif
        }

        [Conditional("ENABLE_PROFILER")]
        [Pure]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Begin(TP1 p1, TP2 p2, TP3 p3)
        {
#if ENABLE_PROFILER
            if (m_Ptr == IntPtr.Zero)
                return;

            unsafe
            {
                var data = new ProfilerMarkerData3
                {
                    Data0 = new ProfilerMarkerData
                    {
                        Type = ProfilerUtility.GetProfilerMarkerDataType<TP1>(),
                        Size = (uint)sizeof(TP1),
                        Ptr = &p1,
                    },
                    Data1 = new ProfilerMarkerData
                    {
                        Type = ProfilerUtility.GetProfilerMarkerDataType<TP2>(),
                        Size = (uint)sizeof(TP2),
                        Ptr = &p2,
                    },
                    Data2 = new ProfilerMarkerData
                    {
                        Type = ProfilerUtility.GetProfilerMarkerDataType<TP3>(),
                        Size = (uint)sizeof(TP3),
                        Ptr = &p3,
                    },
                };
                ProfilerUnsafeUtility.BeginSampleWithMetadata(m_Ptr, 3, &data);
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public AutoScope Auto(TP1 p1, TP2 p2, TP3 p3)
        {
#if ENABLE_PROFILER
            Begin(p1, p2, p3);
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
