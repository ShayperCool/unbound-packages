using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Unity.Collections.LowLevel.Unsafe
{
    public static unsafe class UnsafeUtilityExtensions
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void* AddressOf<T>(in T value) where T : unmanaged
        {
            fixed (T* ptr = &value)
                return ptr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref T AsRef<T>(in T value) where T : unmanaged
        {
            fixed (T* ptr = &value)
                return ref *ptr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T ReadArrayElementBoundsChecked<T>(void* source, int index, int capacity) where T : unmanaged
        {
            CheckIndexRange(index, capacity);
            return UnsafeUtility.ReadArrayElement<T>(source, index);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteArrayElementBoundsChecked<T>(void* destination, int index, T value, int capacity) where T : unmanaged
        {
            CheckIndexRange(index, capacity);
            UnsafeUtility.WriteArrayElement(destination, index, value);
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private static void CheckIndexRange(int index, int capacity)
        {
            if ((uint)index >= (uint)capacity)
                throw new IndexOutOfRangeException($"Index {index} is out of range of '{capacity}' Capacity.");
        }
    }

    public unsafe struct UnsafeAtomicCounter32
    {
        [NativeDisableUnsafePtrRestriction]
        public int* Counter;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UnsafeAtomicCounter32(void* ptr)
        {
            Counter = (int*)ptr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Reset(int value = 0)
        {
            Volatile.Write(ref *Counter, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Add(int value)
        {
            return Interlocked.Add(ref *Counter, value) - value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Sub(int value)
        {
            return Add(-value);
        }

        public int AddSat(int value, int max = int.MaxValue)
        {
            int oldVal;
            int newVal;
            do
            {
                oldVal = Volatile.Read(ref *Counter);
                long sum = (long)oldVal + value;
                if (sum >= max) newVal = max;
                else if (sum <= int.MinValue) newVal = int.MinValue;
                else newVal = (int)sum;
            } while (Interlocked.CompareExchange(ref *Counter, newVal, oldVal) != oldVal);
            return oldVal;
        }

        public int SubSat(int value, int min = int.MinValue)
        {
            int oldVal;
            int newVal;
            do
            {
                oldVal = Volatile.Read(ref *Counter);
                long diff = (long)oldVal - value;
                if (diff <= min) newVal = min;
                else if (diff >= int.MaxValue) newVal = int.MaxValue;
                else newVal = (int)diff;
            } while (Interlocked.CompareExchange(ref *Counter, newVal, oldVal) != oldVal);
            return oldVal;
        }
    }

    public unsafe struct UnsafeAtomicCounter64
    {
        [NativeDisableUnsafePtrRestriction]
        public long* Counter;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public UnsafeAtomicCounter64(void* ptr)
        {
            Counter = (long*)ptr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Reset(long value = 0)
        {
            Volatile.Write(ref *Counter, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Add(long value)
        {
            return Interlocked.Add(ref *Counter, value) - value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Sub(long value)
        {
            return Add(-value);
        }

        private static long SaturatingAdd64(long a, long b)
        {
            if (b > 0 && a > long.MaxValue - b) return long.MaxValue;
            if (b < 0 && a < long.MinValue - b) return long.MinValue;
            return a + b;
        }

        private static long SaturatingSub64(long a, long b)
        {
            if (b < 0 && a > long.MaxValue + b) return long.MaxValue;
            if (b > 0 && a < long.MinValue + b) return long.MinValue;
            return a - b;
        }

        public long AddSat(long value, long max = long.MaxValue)
        {
            long oldVal;
            long newVal;
            do
            {
                oldVal = Volatile.Read(ref *Counter);
                long sum = SaturatingAdd64(oldVal, value);
                newVal = sum >= max ? max : sum;
            } while (Interlocked.CompareExchange(ref *Counter, newVal, oldVal) != oldVal);
            return oldVal;
        }

        public long SubSat(long value, long min = long.MinValue)
        {
            long oldVal;
            long newVal;
            do
            {
                oldVal = Volatile.Read(ref *Counter);
                long diff = SaturatingSub64(oldVal, value);
                newVal = diff <= min ? min : diff;
            } while (Interlocked.CompareExchange(ref *Counter, newVal, oldVal) != oldVal);
            return oldVal;
        }
    }

    public unsafe struct UnsafeScratchAllocator
    {
        [NativeDisableUnsafePtrRestriction]
        private void* m_Pointer;
        private int m_LengthInBytes;
        private readonly int m_CapacityInBytes;

        public UnsafeScratchAllocator(void* ptr, int capacityInBytes)
        {
            m_Pointer = ptr;
            m_LengthInBytes = 0;
            m_CapacityInBytes = capacityInBytes;
        }

        public void* Allocate(int sizeInBytes, int alignmentInBytes)
        {
            if (sizeInBytes == 0) return null;
            int align = Math.Max(1, alignmentInBytes);
            ulong baseAddr = (ulong)m_Pointer + (ulong)m_LengthInBytes;
            ulong alignedAddr = CollectionHelper.Align(baseAddr, (ulong)align);
            int newLength = (int)(alignedAddr - (ulong)m_Pointer) + sizeInBytes;
            if (newLength > m_CapacityInBytes)
                throw new InvalidOperationException($"UnsafeScratchAllocator capacity exceeded ({newLength} > {m_CapacityInBytes}).");
            m_LengthInBytes = newLength;
            return (void*)alignedAddr;
        }

        public void* Allocate<T>(int count = 1) where T : unmanaged
            => Allocate(sizeof(T) * count, UnsafeUtility.AlignOf<T>());
    }
}
