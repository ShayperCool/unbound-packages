using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;

namespace Unity.Profiling
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct ProfilerCounterValue<T> where T : unmanaged
    {
#if ENABLE_PROFILER
        [NativeDisableUnsafePtrRestriction]
        readonly unsafe T* m_Value;
#endif

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(string name)
            : this(ProfilerCategory.Scripts, name, ProfilerMarkerDataUnit.Undefined, ProfilerCounterOptions.FlushOnEndOfFrame)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(string name, ProfilerMarkerDataUnit dataUnit)
            : this(ProfilerCategory.Scripts, name, dataUnit, ProfilerCounterOptions.FlushOnEndOfFrame)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(string name, ProfilerMarkerDataUnit dataUnit, ProfilerCounterOptions counterOptions)
            : this(ProfilerCategory.Scripts, name, dataUnit, counterOptions)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(ProfilerCategory category, string name, ProfilerMarkerDataUnit dataUnit)
            : this(category, name, dataUnit, ProfilerCounterOptions.FlushOnEndOfFrame)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ProfilerCounterValue(ProfilerCategory category, string name, ProfilerMarkerDataUnit dataUnit, ProfilerCounterOptions counterOptions)
        {
            byte dataType = ProfilerUtility.GetProfilerMarkerDataType<T>();
#if ENABLE_PROFILER
            unsafe
            {
                m_Value = (T*)ProfilerUnsafeUtility.CreateCounterValue(
                    out _,
                    name,
                    category,
                    MarkerFlags.Default,
                    dataType,
                    (byte)dataUnit,
                    sizeof(T),
                    counterOptions);
            }
#endif
        }

        public T Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
#if ENABLE_PROFILER
                unsafe
                {
                    return *m_Value;
                }
#else
                return default;
#endif
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
#if ENABLE_PROFILER
                unsafe
                {
                    *m_Value = value;
                }
#endif
            }
        }

        [Conditional("ENABLE_PROFILER")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Sample()
        {
#if ENABLE_PROFILER
            unsafe
            {
                if (m_Value != null)
                    ProfilerUnsafeUtility.FlushCounterValue(m_Value);
            }
#endif
        }
    }
}
