using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections
{
    public static unsafe class CollectionHelper
    {
        public const int CacheLineSize = 64;

        public struct DummyJob : IJob
        {
            public void Execute() { }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Log2Floor(int value)
        {
            if (value <= 0) return -1;
            return 31 - BitMath.LeadingZeroCount((uint)value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Log2Ceil(int value)
        {
            if (value <= 1) return 0;
            return 32 - BitMath.LeadingZeroCount((uint)(value - 1));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Align(int size, int alignmentPowerOfTwo)
        {
            if (alignmentPowerOfTwo == 0) return size;
            return (size + alignmentPowerOfTwo - 1) & ~(alignmentPowerOfTwo - 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long Align(long size, int alignmentPowerOfTwo)
        {
            if (alignmentPowerOfTwo == 0) return size;
            long mask = (long)alignmentPowerOfTwo - 1;
            return (size + mask) & ~mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong Align(ulong size, ulong alignmentPowerOfTwo)
        {
            if (alignmentPowerOfTwo == 0) return size;
            return (size + alignmentPowerOfTwo - 1) & ~(alignmentPowerOfTwo - 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsAligned(void* p, int alignmentPowerOfTwo)
            => ((ulong)p & ((ulong)alignmentPowerOfTwo - 1)) == 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsAligned(ulong offset, int alignmentPowerOfTwo)
            => (offset & ((ulong)alignmentPowerOfTwo - 1)) == 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsPowerOfTwo(int value)
            => value > 0 && (value & (value - 1)) == 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint Hash(void* ptr, int bytes)
        {
            // Reverse DJB2 hash matching Unity 6000.0.71f1 (0xDFFB5485 on 256-byte ramp)
            byte* data = (byte*)ptr;
            uint hash = 5381u;
            while (bytes > 0)
            {
                hash = ((hash << 5) + hash) + data[--bytes];
            }
            return hash;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        public static void CheckReflectionDataCorrect<T>(IntPtr reflectionData)
        {
            if (reflectionData == IntPtr.Zero)
                throw new InvalidOperationException($"Reflection data for job type {typeof(T)} was not initialized.");
        }

        public static NativeArray<T> ConvertExistingDataToNativeArray<T>(
            void* dataPointer,
            int length,
            AllocatorManager.AllocatorHandle allocator,
            bool setTempMemoryHandle = false) where T : unmanaged
        {
            var array = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<T>(dataPointer, length, allocator.ToAllocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (setTempMemoryHandle)
                NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref array, AtomicSafetyHandle.GetTempMemoryHandle());
            else
                NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref array, AtomicSafetyHandle.GetTempUnsafePtrSliceHandle());
#endif
            return array;
        }

        public static NativeArray<T> ConvertExistingNativeListToNativeArray<T>(
            ref NativeList<T> nativeList,
            int length,
            AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            void* ptr = nativeList.GetUnsafePtr();
            return ConvertExistingDataToNativeArray<T>(ptr, length, allocator, setTempMemoryHandle: allocator.ToAllocator == Allocator.Temp);
        }

        public static NativeArray<T> CreateNativeArray<T>(
            int length,
            AllocatorManager.AllocatorHandle allocator,
            NativeArrayOptions options = NativeArrayOptions.ClearMemory) where T : unmanaged
        {
            if (!allocator.IsCustomAllocator)
                return new NativeArray<T>(length, allocator.ToAllocator, options);

            void* ptr = AllocatorManager.Allocate<T>(allocator, length);
            if (options == NativeArrayOptions.ClearMemory && length > 0)
                UnsafeUtility.MemClear(ptr, (long)length * sizeof(T));
            return ConvertExistingDataToNativeArray<T>(ptr, length, allocator, setTempMemoryHandle: false);
        }

        public static NativeArray<T> CreateNativeArray<T>(
            T[] array,
            AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            var na = CreateNativeArray<T>(array.Length, allocator, NativeArrayOptions.UninitializedMemory);
            na.CopyFrom(array);
            return na;
        }

        public static NativeArray<T> CreateNativeArray<T>(
            NativeArray<T> array,
            AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            var na = CreateNativeArray<T>(array.Length, allocator, NativeArrayOptions.UninitializedMemory);
            na.CopyFrom(array);
            return na;
        }

        public static NativeArray<T> CreateNativeArray<T, U>(
            int length,
            ref U allocator,
            NativeArrayOptions options = NativeArrayOptions.ClearMemory)
            where T : unmanaged
            where U : unmanaged, AllocatorManager.IAllocator
        {
            if (!allocator.IsCustomAllocator)
                return new NativeArray<T>(length, allocator.ToAllocator, options);

            void* ptr = allocator.Allocate(sizeof(T), UnsafeUtility.AlignOf<T>(), length);
            if (options == NativeArrayOptions.ClearMemory && length > 0)
                UnsafeUtility.MemClear(ptr, (long)length * sizeof(T));
            return ConvertExistingDataToNativeArray<T>(ptr, length, allocator.Handle, setTempMemoryHandle: false);
        }

        public static NativeArray<T> CreateNativeArray<T, U>(
            T[] array,
            ref U allocator)
            where T : unmanaged
            where U : unmanaged, AllocatorManager.IAllocator
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            var na = CreateNativeArray<T, U>(array.Length, ref allocator, NativeArrayOptions.UninitializedMemory);
            na.CopyFrom(array);
            return na;
        }

        public static NativeParallelMultiHashMap<TKey, TValue> CreateNativeParallelMultiHashMap<TKey, TValue, U>(
            int length,
            ref U allocator)
            where TKey : unmanaged, IEquatable<TKey>
            where TValue : unmanaged
            where U : unmanaged, AllocatorManager.IAllocator
        {
            return new NativeParallelMultiHashMap<TKey, TValue>(length, allocator.Handle);
        }

        public static void DisposeNativeArray<T>(NativeArray<T> nativeArray, AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            if (!nativeArray.IsCreated) return;
            if (!allocator.IsCustomAllocator)
            {
                nativeArray.Dispose();
                return;
            }
            void* ptr = NativeArrayUnsafeUtility.GetUnsafeBufferPointerWithoutChecks(nativeArray);
            AllocatorManager.Free(allocator, ptr, sizeof(T), UnsafeUtility.AlignOf<T>(), nativeArray.Length);
        }

        public static void Dispose<T>(NativeArray<T> nativeArray) where T : unmanaged
        {
            if (!nativeArray.IsCreated) return;
            nativeArray.Dispose();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int CeilPow2(int x)
        {
            if (x <= 1) return 1;
            x--;
            x |= x >> 1;
            x |= x >> 2;
            x |= x >> 4;
            x |= x >> 8;
            x |= x >> 16;
            return x + 1;
        }
    }
}
