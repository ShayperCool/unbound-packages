using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections
{
    internal unsafe struct NativeListDisposeJob<T> : IJob where T : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        public UnsafeList<T>* Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        public AtomicSafetyHandle Safety;
#endif

        public void Execute()
        {
            if (Data != null)
                UnsafeList<T>.Destroy(Data);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsDefaultValue(in Safety) && !AtomicSafetyHandle.IsTempMemoryHandle(Safety))
                AtomicSafetyHandle.Release(Safety);
#endif
        }
    }

    [NativeContainer]
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct NativeList<T> : INativeDisposable, INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        public const int MaxCapacity = int.MaxValue;

        [NativeDisableUnsafePtrRestriction]
        internal UnsafeList<T>* m_ListData;

#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeList(AllocatorManager.AllocatorHandle allocator)
            : this(1, allocator)
        {
        }

        public NativeList(int initialCapacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_ListData = UnsafeList<T>.Create(initialCapacity, allocator, NativeArrayOptions.UninitializedMemory);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
            AtomicSafetyHandle.SetBumpSecondaryVersionOnScheduleWrite(m_Safety, true);
#endif
        }

        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                CheckRead();
                CheckIndexInRange(index);
                return (*m_ListData)[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                CheckWrite();
                CheckIndexInRange(index);
                (*m_ListData)[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T ElementAt(int index)
        {
            CheckWrite();
            CheckIndexInRange(index);
            return ref m_ListData->ElementAt(index);
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckIndexInRange(int index)
        {
            if ((uint)index >= (uint)m_ListData->m_length)
                ThrowIndexOutOfRange(index, m_ListData->m_length);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowIndexOutOfRange(int index, int length)
            => throw new IndexOutOfRangeException($"Index {index} is out of range of '{length}' Length.");

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                CheckRead();
                return m_ListData != null ? m_ListData->Length : 0;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                CheckWriteAndBumpSecondaryVersion();
                m_ListData->Resize(value, NativeArrayOptions.ClearMemory);
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                CheckRead();
                return m_ListData != null ? m_ListData->Capacity : 0;
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                CheckWriteAndBumpSecondaryVersion();
                m_ListData->Capacity = value;
            }
        }

        public bool IsEmpty
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => !IsCreated || Length == 0;
        }

        public bool IsCreated
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_ListData != null;
        }

        public UnsafeList<T>* GetUnsafeList() => m_ListData;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddNoResize(T value)
        {
            CheckWrite();
            CheckNoResizeHasCapacity(1);
            m_ListData->AddNoResize(value);
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckNoResizeHasCapacity(int count)
        {
            if (m_ListData->m_length + count > m_ListData->m_capacity)
                ThrowCapacityExceeded(count, m_ListData->m_length, m_ListData->m_capacity);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowCapacityExceeded(int count, int length, int capacity)
            => throw new InvalidOperationException($"NativeList capacity ({capacity}) exceeded by adding {count} to length {length}.");

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in T value)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->Add(in value);
        }

        public void AddRangeNoResize(void* ptr, int count)
        {
            CheckWrite();
            m_ListData->AddRangeNoResize(ptr, count);
        }

        public void AddRangeNoResize(NativeList<T> list)
        {
            CheckWrite();
            list.CheckRead();
            m_ListData->AddRangeNoResize(*list.m_ListData);
        }

        public void AddRange(NativeArray<T> array) => AddRange(array.GetUnsafeReadOnlyPtr(), array.Length);

        public void AddRange(void* ptr, int count)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->AddRange(ptr, count);
        }

        public void AddReplicate(in T value, int count)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->AddReplicate(in value, count);
        }

        public void InsertRangeWithBeginEnd(int begin, int end)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->InsertRangeWithBeginEnd(begin, end);
        }

        public void InsertRange(int index, int count)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->InsertRange(index, count);
        }

        public void RemoveAt(int index)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->RemoveAt(index);
        }

        public void RemoveAtSwapBack(int index)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->RemoveAtSwapBack(index);
        }

        public void RemoveRange(int index, int count)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->RemoveRange(index, count);
        }

        public void RemoveRangeSwapBack(int index, int count)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->RemoveRangeSwapBack(index, count);
        }

        public void Resize(int length, NativeArrayOptions options)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->Resize(length, options);
        }

        public void ResizeUninitialized(int length)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->Resize(length, NativeArrayOptions.UninitializedMemory);
        }

        public void SetCapacity(int capacity)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->SetCapacity(capacity);
        }

        public void TrimExcess()
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->TrimExcess();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear()
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->Clear();
        }

        public void CopyFrom(in NativeArray<T> other)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->CopyFrom(in other);
        }

        public void CopyFrom(in UnsafeList<T> other)
        {
            CheckWriteAndBumpSecondaryVersion();
            m_ListData->CopyFrom(in other);
        }

        public void CopyFrom(in NativeList<T> other)
        {
            CheckWriteAndBumpSecondaryVersion();
            other.CheckRead();
            m_ListData->CopyFrom(in *other.m_ListData);
        }

        public NativeArray<T> ToArray(AllocatorManager.AllocatorHandle allocator)
        {
            CheckRead();
            var result = CollectionHelper.CreateNativeArray<T>(m_ListData->Length, allocator, NativeArrayOptions.UninitializedMemory);
            if (m_ListData->Length > 0)
                UnsafeUtility.MemCpy(result.GetUnsafePtr(), m_ListData->Ptr, (long)m_ListData->Length * sizeof(T));
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public NativeArray<T> AsArray()
        {
            CheckRead();
            var arr = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<T>(m_ListData->Ptr, m_ListData->Length, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var safety = m_Safety;
            AtomicSafetyHandle.UseSecondaryVersion(ref safety);
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref arr, safety);
#endif
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public NativeArray<T> AsDeferredJobArray()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckExistsAndThrow(in m_Safety);
#endif
            // Tag pointer with lowest bit = 1 pointing to UnsafeList<T>* so JobSystem.PatchDeferred resolves it on start
            byte* taggedPtr = (byte*)m_ListData + 1;
            var arr = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<T>(taggedPtr, 0, Allocator.Invalid);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref arr, m_Safety);
#endif
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public NativeArray<T>.ReadOnly AsReadOnly() => AsArray().AsReadOnly();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public NativeArray<T>.ReadOnly AsParallelReader() => AsArray().AsReadOnly();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ParallelWriter AsParallelWriter()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ParallelWriter(m_ListData, m_Safety);
#else
            return new ParallelWriter(m_ListData);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator NativeArray<T>(NativeList<T> nativeList) => nativeList.AsArray();

        public NativeArray<T>.Enumerator GetEnumerator() => AsArray().GetEnumerator();
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose()
        {
            if (m_ListData == null) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            UnsafeList<T>.Destroy(m_ListData);
            m_ListData = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_ListData == null) return inputDeps;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var safety = m_Safety;
            m_Safety = default;
            var jobHandle = new NativeListDisposeJob<T> { Data = m_ListData, Safety = safety }.Schedule(inputDeps);
#else
            var jobHandle = new NativeListDisposeJob<T> { Data = m_ListData }.Schedule(inputDeps);
#endif
            m_ListData = null;
            return jobHandle;
        }

        public void Dispose<U>(ref U allocator) where U : unmanaged, AllocatorManager.IAllocator
        {
            if (m_ListData == null) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
                AtomicSafetyHandle.Release(m_Safety);
            m_Safety = default;
#endif
            m_ListData->Dispose(ref allocator);
            AllocatorManager.Free(allocator.Handle, m_ListData, 1);
            m_ListData = null;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CheckWriteAndBumpSecondaryVersion()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndBumpSecondaryVersion(m_Safety);
#endif
        }

        [NativeContainer]
        [NativeContainerIsAtomicWriteOnly]
        public struct ParallelWriter
        {
            [NativeDisableUnsafePtrRestriction]
            public UnsafeList<T>* ListData;

#if ENABLE_UNITY_COLLECTIONS_CHECKS
            internal AtomicSafetyHandle m_Safety;
            internal ParallelWriter(UnsafeList<T>* listData, AtomicSafetyHandle safety)
            {
                ListData = listData;
                m_Safety = safety;
            }
#else
            internal ParallelWriter(UnsafeList<T>* listData)
            {
                ListData = listData;
            }
#endif

            public void* Ptr => ListData->Ptr;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void AddNoResize(T value)
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
                ListData->AsParallelWriter().AddNoResize(value);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void AddRangeNoResize(void* ptr, int count)
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
                ListData->AsParallelWriter().AddRangeNoResize(ptr, count);
            }

            public void AddRangeNoResize(UnsafeList<T> list)
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
                ListData->AsParallelWriter().AddRangeNoResize(list);
            }

            public void AddRangeNoResize(NativeList<T> list)
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
                list.CheckRead();
#endif
                ListData->AsParallelWriter().AddRangeNoResize(*list.m_ListData);
            }
        }
    }

    public static unsafe class NativeListExtensions
    {
        public static int IndexOf<T, U>(this NativeList<T> list, U value)
            where T : unmanaged, IEquatable<U>
        {
            list.CheckRead();
            return list.m_ListData->IndexOf(value);
        }

        public static bool Contains<T, U>(this NativeList<T> list, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf(list, value) != -1;

        public static bool ArraysEqual<T>(this NativeList<T> container, in NativeArray<T> other)
            where T : unmanaged, IEquatable<T>
            => container.AsArray().ArraysEqual(other);

        public static bool ArraysEqual<T>(this NativeArray<T> container, in NativeList<T> other)
            where T : unmanaged, IEquatable<T>
            => container.ArraysEqual(other.AsArray());

        public static bool ArraysEqual<T>(this NativeList<T> container, in NativeList<T> other)
            where T : unmanaged, IEquatable<T>
            => container.AsArray().ArraysEqual(other.AsArray());

        public static bool ArraysEqual<T>(this NativeList<T> container, in UnsafeList<T> other)
            where T : unmanaged, IEquatable<T>
        {
            container.CheckRead();
            return container.m_ListData->ArraysEqual(in other);
        }
    }

    public static unsafe class NativeArrayExtensions
    {
        public struct NativeArrayStaticId<T> where T : unmanaged { }

        public static int IndexOf<T, U>(void* ptr, int length, U value)
            where T : unmanaged, IEquatable<U>
        {
            T* p = (T*)ptr;
            for (int i = 0; i < length; i++)
                if (p[i].Equals(value)) return i;
            return -1;
        }

        public static bool Contains<T, U>(void* ptr, int length, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf<T, U>(ptr, length, value) != -1;

        public static int IndexOf<T, U>(this NativeArray<T> array, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf<T, U>(array.GetUnsafeReadOnlyPtr(), array.Length, value);

        public static bool Contains<T, U>(this NativeArray<T> array, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf<T, U>(array.GetUnsafeReadOnlyPtr(), array.Length, value) != -1;

        public static int IndexOf<T, U>(this NativeArray<T>.ReadOnly array, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf<T, U>(array.GetUnsafeReadOnlyPtr(), array.Length, value);

        public static bool Contains<T, U>(this NativeArray<T>.ReadOnly array, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf<T, U>(array.GetUnsafeReadOnlyPtr(), array.Length, value) != -1;

        public static bool ArraysEqual<T>(this NativeArray<T> container, NativeArray<T> other)
            where T : unmanaged, IEquatable<T>
        {
            if (container.Length != other.Length) return false;
            T* a = (T*)container.GetUnsafeReadOnlyPtr();
            T* b = (T*)other.GetUnsafeReadOnlyPtr();
            for (int i = 0; i < container.Length; i++)
                if (!a[i].Equals(b[i])) return false;
            return true;
        }

        public static NativeArray<U> Reinterpret<T, U>(this NativeArray<T> array)
            where T : unmanaged
            where U : unmanaged
            => array.Reinterpret<U>(UnsafeUtility.SizeOf<T>());

        public static void CopyFrom<T>(this ref NativeArray<T> container, NativeList<T> other)
            where T : unmanaged
        {
            container.CopyFrom(other.AsArray());
        }

        public static void CopyFrom<T>(this ref NativeArray<T> container, in NativeHashSet<T> other)
            where T : unmanaged, IEquatable<T>
        {
            int idx = 0;
            foreach (var item in other)
                container[idx++] = item;
        }

        public static void CopyFrom<T>(this ref NativeArray<T> container, in UnsafeHashSet<T> other)
            where T : unmanaged, IEquatable<T>
        {
            int idx = 0;
            foreach (var item in other)
                container[idx++] = item;
        }
    }

    public static class ListExtensions
    {
        public static void RemoveAtSwapBack<T>(this List<T> list, int index)
        {
            int last = list.Count - 1;
            list[index] = list[last];
            list.RemoveAt(last);
        }

        public static bool RemoveSwapBack<T>(this List<T> list, T value)
        {
            int idx = list.IndexOf(value);
            if (idx < 0) return false;
            list.RemoveAtSwapBack(idx);
            return true;
        }

        public static bool RemoveSwapBack<T>(this List<T> list, Predicate<T> matcher)
        {
            int idx = list.FindIndex(matcher);
            if (idx < 0) return false;
            list.RemoveAtSwapBack(idx);
            return true;
        }

        public static NativeArray<T> ToNativeArray<T>(this List<T> list, AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            var result = CollectionHelper.CreateNativeArray<T>(list.Count, allocator, NativeArrayOptions.UninitializedMemory);
            for (int i = 0; i < list.Count; i++)
                result[i] = list[i];
            return result;
        }

        public static NativeList<T> ToNativeList<T>(this List<T> list, AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            var result = new NativeList<T>(list.Count, allocator);
            for (int i = 0; i < list.Count; i++)
            {
                T v = list[i];
                result.Add(in v);
            }
            return result;
        }
    }
}

namespace Unity.Collections.LowLevel.Unsafe
{
    public static unsafe class NativeListUnsafeUtility
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T* GetUnsafePtr<T>(this NativeList<T> list) where T : unmanaged
        {
            list.CheckWrite();
            return list.m_ListData->Ptr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T* GetUnsafeReadOnlyPtr<T>(this NativeList<T> list) where T : unmanaged
        {
            list.CheckRead();
            return list.m_ListData->Ptr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void* GetInternalListDataPtrUnchecked<T>(ref NativeList<T> list) where T : unmanaged
            => list.m_ListData;
    }
}
