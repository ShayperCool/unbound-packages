using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections
{
    [NativeContainer]
    public unsafe struct NativeHashMap<TKey, TValue> : INativeDisposable, IEnumerable<KVPair<TKey, TValue>>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        public const int MaxCapacity = 536870912;

        internal UnsafeHashMap<TKey, TValue> m_Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeHashMap(int initialCapacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = new UnsafeHashMap<TKey, TValue>(initialCapacity, allocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_Data.IsCreated;
        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Data.IsEmpty; } }
        public int Count { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Data.Count; } }
        public int Capacity
        {
            get { CheckRead(); return m_Data.Capacity; }
            set { CheckWrite(); m_Data.Capacity = value; }
        }

        public TValue this[TKey key]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { CheckRead(); return m_Data[key]; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { CheckWrite(); m_Data[key] = value; }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(TKey key, TValue item) { CheckWrite(); m_Data.Add(key, item); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryAdd(TKey key, TValue item) { CheckWrite(); return m_Data.TryAdd(key, item); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetValue(TKey key, out TValue item) { CheckRead(); return m_Data.TryGetValue(key, out item); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ContainsKey(TKey key) { CheckRead(); return m_Data.ContainsKey(key); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Remove(TKey key) { CheckWrite(); return m_Data.Remove(key); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() { CheckWrite(); m_Data.Clear(); }

        public void TrimExcess() { CheckWrite(); m_Data.TrimExcess(); }
        public NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Data.GetKeyArray(allocator); }
        public NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Data.GetValueArray(allocator); }
        public NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Data.GetKeyValueArrays(allocator); }

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_Data.AsReadOnly(), m_Safety);
#else
            return new ReadOnly(m_Data.AsReadOnly());
#endif
        }

        public Enumerator GetEnumerator() { CheckRead(); return new Enumerator(m_Data.GetEnumerator()); }
        IEnumerator<KVPair<TKey, TValue>> IEnumerable<KVPair<TKey, TValue>>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose()
        {
            if (!IsCreated) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            m_Data.Dispose();
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (!IsCreated) return inputDeps;
            var job = new HashMapDisposeJob<TKey, TValue> { Data = m_Data.m_Data };
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckExistsAndThrow(in m_Safety);
                job.Safety = m_Safety;
            }
            m_Safety = default;
#endif
            m_Data.m_Data = null;
            return job.Schedule(inputDeps);
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public struct Enumerator : IEnumerator<KVPair<TKey, TValue>>
        {
            private UnsafeHashMap<TKey, TValue>.Enumerator m_Inner;
            internal Enumerator(UnsafeHashMap<TKey, TValue>.Enumerator inner) { m_Inner = inner; }
            public KVPair<TKey, TValue> Current => m_Inner.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public readonly struct ReadOnly : IEnumerable<KVPair<TKey, TValue>>
        {
            internal readonly UnsafeHashMap<TKey, TValue>.ReadOnly m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal ReadOnly(UnsafeHashMap<TKey, TValue>.ReadOnly inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ReadOnly(UnsafeHashMap<TKey, TValue>.ReadOnly inner) { m_Inner = inner; }
#endif
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly void CheckRead()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            }

            public bool IsCreated => m_Inner.IsCreated;
            public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.IsEmpty; } }
            public int Count { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.Count; } }
            public int Capacity { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.Capacity; } }
            public TValue this[TKey key] { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner[key]; } }
            public readonly bool TryGetValue(TKey key, out TValue item) { CheckRead(); return m_Inner.TryGetValue(key, out item); }
            public readonly bool ContainsKey(TKey key) { CheckRead(); return m_Inner.ContainsKey(key); }
            public readonly NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetKeyArray(allocator); }
            public readonly NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetValueArray(allocator); }
            public readonly NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetKeyValueArrays(allocator); }
            public readonly Enumerator GetEnumerator() { CheckRead(); return new Enumerator(m_Inner.GetEnumerator()); }
            IEnumerator<KVPair<TKey, TValue>> IEnumerable<KVPair<TKey, TValue>>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }

    [NativeContainer]
    public unsafe struct NativeHashSet<T> : INativeDisposable, IEnumerable<T>
        where T : unmanaged, IEquatable<T>
    {
        public const int MaxCapacity = 536870912;

        internal UnsafeHashSet<T> m_Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeHashSet(int initialCapacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = new UnsafeHashSet<T>(initialCapacity, allocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_Data.IsCreated;
        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Data.IsEmpty; } }
        public int Count { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Data.Count; } }
        public int Capacity { get { CheckRead(); return m_Data.Capacity; } set { CheckWrite(); m_Data.Capacity = value; } }

        public bool Add(T item) { CheckWrite(); return m_Data.Add(item); }
        public bool Contains(T item) { CheckRead(); return m_Data.Contains(item); }
        public bool Remove(T item) { CheckWrite(); return m_Data.Remove(item); }
        public void Clear() { CheckWrite(); m_Data.Clear(); }
        public void TrimExcess() { CheckWrite(); m_Data.TrimExcess(); }
        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Data.ToNativeArray(allocator); }

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_Data.AsReadOnly(), m_Safety);
#else
            return new ReadOnly(m_Data.AsReadOnly());
#endif
        }

        public Enumerator GetEnumerator() { CheckRead(); return new Enumerator(m_Data.GetEnumerator()); }
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose()
        {
            if (!IsCreated) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            m_Data.Dispose();
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (!IsCreated) return inputDeps;
            var job = new HashMapDisposeJob<T, byte> { Data = m_Data.m_Data.m_Data };
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckExistsAndThrow(in m_Safety);
                job.Safety = m_Safety;
            }
            m_Safety = default;
#endif
            m_Data.m_Data.m_Data = null;
            return job.Schedule(inputDeps);
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public struct Enumerator : IEnumerator<T>
        {
            private UnsafeHashSet<T>.Enumerator m_Inner;
            internal Enumerator(UnsafeHashSet<T>.Enumerator inner) { m_Inner = inner; }
            public T Current => m_Inner.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public readonly struct ReadOnly : IEnumerable<T>
        {
            internal readonly UnsafeHashSet<T>.ReadOnly m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal ReadOnly(UnsafeHashSet<T>.ReadOnly inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ReadOnly(UnsafeHashSet<T>.ReadOnly inner) { m_Inner = inner; }
#endif
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly void CheckRead()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            }

            public bool IsCreated => m_Inner.IsCreated;
            public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.IsEmpty; } }
            public int Count { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.Count; } }
            public int Capacity { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.Capacity; } }
            public readonly bool Contains(T item) { CheckRead(); return m_Inner.Contains(item); }
            public readonly NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.ToNativeArray(allocator); }
            public readonly Enumerator GetEnumerator() { CheckRead(); return new Enumerator(m_Inner.GetEnumerator()); }
            IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }

    [NativeContainer]
    public unsafe struct NativeParallelHashMap<TKey, TValue> : INativeDisposable, IEnumerable<KeyValue<TKey, TValue>>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        public const int MaxCapacity = 1073741823;

        internal UnsafeParallelHashMap<TKey, TValue> m_HashMapData;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeParallelHashMap(int capacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_HashMapData = new UnsafeParallelHashMap<TKey, TValue>(capacity, allocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_HashMapData.IsCreated;
        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_HashMapData.IsEmpty; } }
        public int Count() { CheckRead(); return m_HashMapData.Count(); }
        public int Capacity
        {
            get { CheckRead(); return m_HashMapData.Capacity; }
            set { CheckWrite(); m_HashMapData.Capacity = value; }
        }

        public TValue this[TKey key]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { CheckRead(); return m_HashMapData[key]; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { CheckWrite(); m_HashMapData[key] = value; }
        }

        public void Add(TKey key, TValue item) { CheckWrite(); m_HashMapData.Add(key, item); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryAdd(TKey key, TValue item) { CheckWrite(); return m_HashMapData.TryAdd(key, item); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetValue(TKey key, out TValue item) { CheckRead(); return m_HashMapData.TryGetValue(key, out item); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ContainsKey(TKey key) { CheckRead(); return m_HashMapData.ContainsKey(key); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Remove(TKey key) { CheckWrite(); return m_HashMapData.Remove(key); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() { CheckWrite(); m_HashMapData.Clear(); }
        public NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_HashMapData.GetKeyArray(allocator); }
        public NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_HashMapData.GetValueArray(allocator); }
        public NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_HashMapData.GetKeyValueArrays(allocator); }

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_HashMapData.AsReadOnly(), m_Safety);
#else
            return new ReadOnly(m_HashMapData.AsReadOnly());
#endif
        }

        public ParallelWriter AsParallelWriter()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ParallelWriter(m_HashMapData.AsParallelWriter(), m_Safety);
#else
            return new ParallelWriter(m_HashMapData.AsParallelWriter());
#endif
        }

        public Enumerator GetEnumerator() { CheckRead(); return new Enumerator(m_HashMapData.GetEnumerator()); }
        IEnumerator<KeyValue<TKey, TValue>> IEnumerable<KeyValue<TKey, TValue>>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose()
        {
            if (!IsCreated) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            m_HashMapData.Dispose();
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (!IsCreated) return inputDeps;
            var job = new HashMapDisposeJob<TKey, TValue> { Data = m_HashMapData.m_Data };
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckExistsAndThrow(in m_Safety);
                job.Safety = m_Safety;
            }
            m_Safety = default;
#endif
            m_HashMapData.m_Data = null;
            return job.Schedule(inputDeps);
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public struct Enumerator : IEnumerator<KeyValue<TKey, TValue>>
        {
            private UnsafeParallelHashMap<TKey, TValue>.Enumerator m_Inner;
            internal Enumerator(UnsafeParallelHashMap<TKey, TValue>.Enumerator inner) { m_Inner = inner; }
            public KeyValue<TKey, TValue> Current => m_Inner.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public readonly struct ReadOnly : IEnumerable<KeyValue<TKey, TValue>>
        {
            internal readonly UnsafeParallelHashMap<TKey, TValue>.ReadOnly m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal ReadOnly(UnsafeParallelHashMap<TKey, TValue>.ReadOnly inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ReadOnly(UnsafeParallelHashMap<TKey, TValue>.ReadOnly inner) { m_Inner = inner; }
#endif
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly void CheckRead()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            }

            public bool IsCreated => m_Inner.IsCreated;
            public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.IsEmpty; } }
            public int Capacity { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.Capacity; } }
            public readonly int Count() { CheckRead(); return m_Inner.Count(); }
            public TValue this[TKey key] { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner[key]; } }
            public readonly bool TryGetValue(TKey key, out TValue item) { CheckRead(); return m_Inner.TryGetValue(key, out item); }
            public readonly bool ContainsKey(TKey key) { CheckRead(); return m_Inner.ContainsKey(key); }
            public readonly NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetKeyArray(allocator); }
            public readonly NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetValueArray(allocator); }
            public readonly NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetKeyValueArrays(allocator); }
            public readonly Enumerator GetEnumerator() { CheckRead(); return new Enumerator(m_Inner.GetEnumerator()); }
            IEnumerator<KeyValue<TKey, TValue>> IEnumerable<KeyValue<TKey, TValue>>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        [NativeContainer]
        [NativeContainerIsAtomicWriteOnly]
        public struct ParallelWriter
        {
            private UnsafeParallelHashMap<TKey, TValue>.ParallelWriter m_Writer;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            internal AtomicSafetyHandle m_Safety;
            internal ParallelWriter(UnsafeParallelHashMap<TKey, TValue>.ParallelWriter writer, AtomicSafetyHandle safety) { m_Writer = writer; m_Safety = safety; }
#else
            internal ParallelWriter(UnsafeParallelHashMap<TKey, TValue>.ParallelWriter writer) { m_Writer = writer; }
#endif
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly void CheckWrite()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
            }

            public int Capacity => m_Writer.Capacity;
            public int ThreadIndex => m_Writer.ThreadIndex;
            public int m_ThreadIndex => m_Writer.ThreadIndex;

            public bool TryAdd(TKey key, TValue item) { CheckWrite(); return m_Writer.TryAdd(key, item); }
            public bool TryAdd(TKey key, TValue item, int threadIndexOverride) { CheckWrite(); return m_Writer.TryAdd(key, item, threadIndexOverride); }
        }
    }

    [NativeContainer]
    public unsafe struct NativeParallelHashSet<T> : INativeDisposable, IEnumerable<T>
        where T : unmanaged, IEquatable<T>
    {
        public const int MaxCapacity = 1073741823;

        internal UnsafeParallelHashSet<T> m_Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeParallelHashSet(int capacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = new UnsafeParallelHashSet<T>(capacity, allocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_Data.IsCreated;
        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Data.IsEmpty; } }
        public int Count() { CheckRead(); return m_Data.Count(); }
        public int Capacity { get { CheckRead(); return m_Data.Capacity; } set { CheckWrite(); m_Data.Capacity = value; } }

        public bool Add(T item) { CheckWrite(); return m_Data.Add(item); }
        public bool Contains(T item) { CheckRead(); return m_Data.Contains(item); }
        public bool Remove(T item) { CheckWrite(); return m_Data.Remove(item); }
        public void Clear() { CheckWrite(); m_Data.Clear(); }
        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Data.ToNativeArray(allocator); }

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_Data.AsReadOnly(), m_Safety);
#else
            return new ReadOnly(m_Data.AsReadOnly());
#endif
        }

        public ParallelWriter AsParallelWriter()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ParallelWriter(m_Data.AsParallelWriter(), m_Safety);
#else
            return new ParallelWriter(m_Data.AsParallelWriter());
#endif
        }

        public Enumerator GetEnumerator() { CheckRead(); return new Enumerator(m_Data.GetEnumerator()); }
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose()
        {
            if (!IsCreated) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            m_Data.Dispose();
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (!IsCreated) return inputDeps;
            var job = new HashMapDisposeJob<T, byte> { Data = m_Data.m_Data.m_Data };
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckExistsAndThrow(in m_Safety);
                job.Safety = m_Safety;
            }
            m_Safety = default;
#endif
            m_Data.m_Data.m_Data = null;
            return job.Schedule(inputDeps);
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public struct Enumerator : IEnumerator<T>
        {
            private UnsafeParallelHashSet<T>.Enumerator m_Inner;
            internal Enumerator(UnsafeParallelHashSet<T>.Enumerator inner) { m_Inner = inner; }
            public T Current => m_Inner.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public readonly struct ReadOnly : IEnumerable<T>
        {
            internal readonly UnsafeParallelHashSet<T>.ReadOnly m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal ReadOnly(UnsafeParallelHashSet<T>.ReadOnly inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ReadOnly(UnsafeParallelHashSet<T>.ReadOnly inner) { m_Inner = inner; }
#endif
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly void CheckRead()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            }

            public bool IsCreated => m_Inner.IsCreated;
            public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.IsEmpty; } }
            public int Capacity { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.Capacity; } }
            public readonly int Count() { CheckRead(); return m_Inner.Count(); }
            public readonly bool Contains(T item) { CheckRead(); return m_Inner.Contains(item); }
            public readonly NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.ToNativeArray(allocator); }
            public readonly Enumerator GetEnumerator() { CheckRead(); return new Enumerator(m_Inner.GetEnumerator()); }
            IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        [NativeContainer]
        [NativeContainerIsAtomicWriteOnly]
        public struct ParallelWriter
        {
            private UnsafeParallelHashSet<T>.ParallelWriter m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            internal AtomicSafetyHandle m_Safety;
            internal ParallelWriter(UnsafeParallelHashSet<T>.ParallelWriter inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ParallelWriter(UnsafeParallelHashSet<T>.ParallelWriter inner) { m_Inner = inner; }
#endif
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly void CheckWrite()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
            }

            public int Capacity => m_Inner.Capacity;
            public bool Add(T item) { CheckWrite(); return m_Inner.Add(item); }
            public bool Add(T item, int threadIndexOverride) { CheckWrite(); return m_Inner.Add(item, threadIndexOverride); }
        }
    }

    [NativeContainer]
    public unsafe struct NativeParallelMultiHashMap<TKey, TValue> : INativeDisposable, IEnumerable<KeyValue<TKey, TValue>>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        public const int MaxCapacity = 1073741823;

        internal UnsafeParallelMultiHashMap<TKey, TValue> m_MultiHashMapData;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeParallelMultiHashMap(int capacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_MultiHashMapData = new UnsafeParallelMultiHashMap<TKey, TValue>(capacity, allocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_MultiHashMapData.IsCreated;
        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_MultiHashMapData.IsEmpty; } }
        public readonly int Count() { CheckRead(); return m_MultiHashMapData.Count(); }
        public int Capacity { get { CheckRead(); return m_MultiHashMapData.Capacity; } set { CheckWrite(); m_MultiHashMapData.Capacity = value; } }

        public void Add(TKey key, TValue item) { CheckWrite(); m_MultiHashMapData.Add(key, item); }
        public void Clear() { CheckWrite(); m_MultiHashMapData.Clear(); }
        public bool ContainsKey(TKey key) { CheckRead(); return m_MultiHashMapData.ContainsKey(key); }
        public int CountValuesForKey(TKey key) { CheckRead(); return m_MultiHashMapData.CountValuesForKey(key); }
        public bool TryGetFirstValue(TKey key, out TValue item, out NativeParallelMultiHashMapIterator<TKey> it)
        { CheckRead(); return m_MultiHashMapData.TryGetFirstValue(key, out item, out it); }
        public bool TryGetNextValue(out TValue item, ref NativeParallelMultiHashMapIterator<TKey> it)
        { CheckRead(); return m_MultiHashMapData.TryGetNextValue(out item, ref it); }
        public bool SetValue(TValue item, NativeParallelMultiHashMapIterator<TKey> it)
        { CheckWrite(); return m_MultiHashMapData.SetValue(item, it); }
        public int Remove(TKey key) { CheckWrite(); return m_MultiHashMapData.Remove(key); }
        public void Remove(NativeParallelMultiHashMapIterator<TKey> it) { CheckWrite(); m_MultiHashMapData.Remove(it); }
        public NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_MultiHashMapData.GetKeyArray(allocator); }
        public NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_MultiHashMapData.GetValueArray(allocator); }
        public NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_MultiHashMapData.GetKeyValueArrays(allocator); }

        public Enumerator GetValuesForKey(TKey key) { CheckRead(); return new Enumerator(m_MultiHashMapData.GetValuesForKey(key)); }
        public KeyValueEnumerator GetEnumerator() { CheckRead(); return new KeyValueEnumerator(m_MultiHashMapData.GetEnumerator()); }
        IEnumerator<KeyValue<TKey, TValue>> IEnumerable<KeyValue<TKey, TValue>>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_MultiHashMapData.AsReadOnly(), m_Safety);
#else
            return new ReadOnly(m_MultiHashMapData.AsReadOnly());
#endif
        }

        public ParallelWriter AsParallelWriter()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ParallelWriter(m_MultiHashMapData.AsParallelWriter(), m_Safety);
#else
            return new ParallelWriter(m_MultiHashMapData.AsParallelWriter());
#endif
        }

        public void Dispose()
        {
            if (!IsCreated) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            m_MultiHashMapData.Dispose();
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (!IsCreated) return inputDeps;
            var job = new HashMapDisposeJob<TKey, TValue> { Data = m_MultiHashMapData.m_Data };
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckExistsAndThrow(in m_Safety);
                job.Safety = m_Safety;
            }
            m_Safety = default;
#endif
            m_MultiHashMapData.m_Data = null;
            return job.Schedule(inputDeps);
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public struct Enumerator : IEnumerator<TValue>
        {
            private UnsafeParallelMultiHashMap<TKey, TValue>.Enumerator m_Inner;
            internal Enumerator(UnsafeParallelMultiHashMap<TKey, TValue>.Enumerator inner) { m_Inner = inner; }
            public TValue Current => m_Inner.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
            public Enumerator GetEnumerator() => this;
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public struct KeyValueEnumerator : IEnumerator<KeyValue<TKey, TValue>>
        {
            private UnsafeParallelMultiHashMap<TKey, TValue>.KeyValueEnumerator m_Inner;
            internal KeyValueEnumerator(UnsafeParallelMultiHashMap<TKey, TValue>.KeyValueEnumerator inner) { m_Inner = inner; }
            public KeyValue<TKey, TValue> Current => m_Inner.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public readonly struct ReadOnly : IEnumerable<KeyValue<TKey, TValue>>
        {
            internal readonly UnsafeParallelMultiHashMap<TKey, TValue>.ReadOnly m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal ReadOnly(UnsafeParallelMultiHashMap<TKey, TValue>.ReadOnly inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ReadOnly(UnsafeParallelMultiHashMap<TKey, TValue>.ReadOnly inner) { m_Inner = inner; }
#endif
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly void CheckRead()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            }

            public bool IsCreated => m_Inner.IsCreated;
            public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.IsEmpty; } }
            public int Capacity { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { CheckRead(); return m_Inner.Capacity; } }
            public readonly int Count() { CheckRead(); return m_Inner.Count(); }
            public readonly bool ContainsKey(TKey key) { CheckRead(); return m_Inner.ContainsKey(key); }
            public readonly bool TryGetFirstValue(TKey key, out TValue item, out NativeParallelMultiHashMapIterator<TKey> it)
            { CheckRead(); return m_Inner.TryGetFirstValue(key, out item, out it); }
            public readonly bool TryGetNextValue(out TValue item, ref NativeParallelMultiHashMapIterator<TKey> it)
            { CheckRead(); return m_Inner.TryGetNextValue(out item, ref it); }
            public readonly NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetKeyArray(allocator); }
            public readonly NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetValueArray(allocator); }
            public readonly NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) { CheckRead(); return m_Inner.GetKeyValueArrays(allocator); }
            public KeyValueEnumerator GetEnumerator() { CheckRead(); return new KeyValueEnumerator(m_Inner.GetEnumerator()); }
            IEnumerator<KeyValue<TKey, TValue>> IEnumerable<KeyValue<TKey, TValue>>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        [NativeContainer]
        [NativeContainerIsAtomicWriteOnly]
        public struct ParallelWriter
        {
            private UnsafeParallelMultiHashMap<TKey, TValue>.ParallelWriter m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            internal AtomicSafetyHandle m_Safety;
            internal ParallelWriter(UnsafeParallelMultiHashMap<TKey, TValue>.ParallelWriter inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ParallelWriter(UnsafeParallelMultiHashMap<TKey, TValue>.ParallelWriter inner) { m_Inner = inner; }
#endif
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private readonly void CheckWrite()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
            }

            public int Capacity => m_Inner.Capacity;
            public int m_ThreadIndex => m_Inner.m_ThreadIndex;
            public void Add(TKey key, TValue item) { CheckWrite(); m_Inner.Add(key, item); }
            public void Add(TKey key, TValue item, int threadIndexOverride) { CheckWrite(); m_Inner.Add(key, item, threadIndexOverride); }
        }
    }

    public static class NativeParallelHashMapExtensions
    {
        public static int Unique<T>(this NativeArray<T> array) where T : unmanaged, IEquatable<T>
        {
            if (array.Length == 0) return 0;
            int first = 0;
            int last = array.Length;
            int result = first;
            while (++first != last)
            {
                if (!array[result].Equals(array[first]))
                    array[++result] = array[first];
            }
            return ++result;
        }

        public static (NativeArray<TKey>, int) GetUniqueKeyArray<TKey, TValue>(
            this UnsafeParallelMultiHashMap<TKey, TValue> container,
            AllocatorManager.AllocatorHandle allocator)
            where TKey : unmanaged, IEquatable<TKey>, IComparable<TKey>
            where TValue : unmanaged
        {
            var result = container.GetKeyArray(allocator);
            result.Sort();
            int uniques = result.Unique();
            return (result, uniques);
        }

        public static (NativeArray<TKey>, int) GetUniqueKeyArray<TKey, TValue>(
            this NativeParallelMultiHashMap<TKey, TValue> container,
            AllocatorManager.AllocatorHandle allocator)
            where TKey : unmanaged, IEquatable<TKey>, IComparable<TKey>
            where TValue : unmanaged
            => container.m_MultiHashMapData.GetUniqueKeyArray(allocator);

        public static UnsafeParallelHashMapBucketData GetUnsafeBucketData<TKey, TValue>(
            this NativeParallelHashMap<TKey, TValue> container)
            where TKey : unmanaged, IEquatable<TKey>
            where TValue : unmanaged
            => container.m_HashMapData.GetUnsafeBucketData();

        public static UnsafeParallelHashMapBucketData GetUnsafeBucketData<TKey, TValue>(
            this NativeParallelMultiHashMap<TKey, TValue> container)
            where TKey : unmanaged, IEquatable<TKey>
            where TValue : unmanaged
            => container.m_MultiHashMapData.GetUnsafeBucketData();

        public static void Remove<TKey, TValue>(
            this NativeParallelMultiHashMap<TKey, TValue> container,
            TKey key,
            TValue value)
            where TKey : unmanaged, IEquatable<TKey>
            where TValue : unmanaged, IEquatable<TValue>
            => container.m_MultiHashMapData.Remove(key, value);
    }

    public static class NativeParallelMultiHashMapExtensions { }
}
