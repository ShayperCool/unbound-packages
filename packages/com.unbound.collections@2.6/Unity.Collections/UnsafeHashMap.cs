using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;

namespace Unity.Collections
{
    public unsafe struct KVPair<TKey, TValue>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        internal HashMapData<TKey, TValue>* m_Data;
        internal int m_Index;

        public static KVPair<TKey, TValue> Null => new KVPair<TKey, TValue> { m_Data = null, m_Index = -1 };

        public TKey Key
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_Data != null && m_Index >= 0 ? m_Data->Keys[m_Index] : default;
        }

        public ref TValue Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref m_Data->Values[m_Index];
        }

        public bool GetKeyValue(out TKey key, out TValue value)
        {
            if (m_Data != null && m_Index >= 0)
            {
                key = m_Data->Keys[m_Index];
                value = m_Data->Values[m_Index];
                return true;
            }
            key = default;
            value = default;
            return false;
        }
    }

    internal unsafe struct NativeKeyValueArraysDisposeJob<TKey, TValue> : IJob
        where TKey : unmanaged
        where TValue : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        public void* KeysPtr;
        [NativeDisableUnsafePtrRestriction]
        public void* ValuesPtr;
        public int Length;
        public AllocatorManager.AllocatorHandle Allocator;

        public void Execute()
        {
            if (KeysPtr != null)
                AllocatorManager.Free(Allocator, KeysPtr, sizeof(TKey), UnsafeUtility.AlignOf<TKey>(), Length);
            if (ValuesPtr != null)
                AllocatorManager.Free(Allocator, ValuesPtr, sizeof(TValue), UnsafeUtility.AlignOf<TValue>(), Length);
        }
    }

    public struct NativeKeyValueArrays<TKey, TValue> : INativeDisposable
        where TKey : unmanaged
        where TValue : unmanaged
    {
        public NativeArray<TKey> Keys;
        public NativeArray<TValue> Values;
        private AllocatorManager.AllocatorHandle m_Allocator;

        public int Length => Keys.Length;

        public NativeKeyValueArrays(int length, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options)
        {
            m_Allocator = allocator;
            Keys = CollectionHelper.CreateNativeArray<TKey>(length, allocator, options);
            Values = CollectionHelper.CreateNativeArray<TValue>(length, allocator, options);
        }

        public void Dispose()
        {
            CollectionHelper.DisposeNativeArray(Keys, m_Allocator);
            CollectionHelper.DisposeNativeArray(Values, m_Allocator);
            Keys = default;
            Values = default;
        }

        public unsafe JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_Allocator.IsCustomAllocator)
            {
                void* keysPtr = Keys.IsCreated ? NativeArrayUnsafeUtility.GetUnsafeBufferPointerWithoutChecks(Keys) : null;
                void* valuesPtr = Values.IsCreated ? NativeArrayUnsafeUtility.GetUnsafeBufferPointerWithoutChecks(Values) : null;
                int len = Keys.IsCreated ? Keys.Length : (Values.IsCreated ? Values.Length : 0);
                Keys = default;
                Values = default;
                if (keysPtr == null && valuesPtr == null) return inputDeps;
                return new NativeKeyValueArraysDisposeJob<TKey, TValue>
                {
                    KeysPtr = keysPtr,
                    ValuesPtr = valuesPtr,
                    Length = len,
                    Allocator = m_Allocator,
                }.Schedule(inputDeps);
            }
            var h1 = Keys.IsCreated ? Keys.Dispose(inputDeps) : inputDeps;
            var h2 = Values.IsCreated ? Values.Dispose(inputDeps) : inputDeps;
            Keys = default;
            Values = default;
            return JobHandle.CombineDependencies(h1, h2);
        }
    }

    public struct NativeParallelMultiHashMapIterator<TKey> where TKey : unmanaged
    {
        internal TKey Key;
        internal int EntryIndex;
        internal int NextEntryIndex;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetEntryIndex() => EntryIndex;
    }

    internal unsafe struct HashMapData<TKey, TValue>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        public TKey* Keys;
        public TValue* Values;
        public int* Next;
        public int* Buckets;
        public int* StripeLocks; // 64 striped spinlocks for parallel writers
        public int Capacity;
        public int BucketCapacityMask;
        public int AllocatedIndex;
        public int FirstFreeIdx;
        public int Count;
        public int AllocSpinLock;
        public AllocatorManager.AllocatorHandle Allocator;

        private const int StripeCount = 64;
        private const int StripeMask = StripeCount - 1;

        public static HashMapData<TKey, TValue>* Create(int capacity, AllocatorManager.AllocatorHandle allocator, bool allocateLocks)
        {
            var data = AllocatorManager.Allocate<HashMapData<TKey, TValue>>(allocator, 1);
            *data = default;
            data->Allocator = allocator;
            data->FirstFreeIdx = -1;
            int cap = Math.Max(capacity, 4);
            data->AllocateBuffers(cap, allocateLocks);
            return data;
        }

        private static int BucketCapFor(int capacity)
        {
            long doubled = (long)capacity * 2L;
            if (doubled <= 8L) return 8;
            if (doubled >= (1L << 30)) return 1 << 30;
            return CollectionHelper.CeilPow2((int)doubled);
        }

        private void AllocateBuffers(int capacity, bool allocateLocks)
        {
            int bucketCap = BucketCapFor(capacity);
            Capacity = capacity;
            BucketCapacityMask = bucketCap - 1;
            AllocatedIndex = 0;
            FirstFreeIdx = -1;
            Count = 0;

            Keys = AllocatorManager.Allocate<TKey>(Allocator, capacity);
            Values = AllocatorManager.Allocate<TValue>(Allocator, capacity);
            Next = AllocatorManager.Allocate<int>(Allocator, capacity);
            Buckets = AllocatorManager.Allocate<int>(Allocator, bucketCap);
            UnsafeUtility.MemSet(Buckets, 0xFF, (long)bucketCap * sizeof(int));

            if (allocateLocks && StripeLocks == null)
            {
                StripeLocks = AllocatorManager.Allocate<int>(Allocator, StripeCount);
                UnsafeUtility.MemClear(StripeLocks, StripeCount * sizeof(int));
            }
        }

        public void FreeBuffers()
        {
            if (Keys != null) { AllocatorManager.Free(Allocator, Keys, Capacity); Keys = null; }
            if (Values != null) { AllocatorManager.Free(Allocator, Values, Capacity); Values = null; }
            if (Next != null) { AllocatorManager.Free(Allocator, Next, Capacity); Next = null; }
            if (Buckets != null) { AllocatorManager.Free(Allocator, Buckets, BucketCapacityMask + 1); Buckets = null; }
        }

        public static void Destroy(HashMapData<TKey, TValue>* data)
        {
            if (data == null) return;
            var alloc = data->Allocator;
            data->FreeBuffers();
            if (data->StripeLocks != null)
            {
                AllocatorManager.Free(alloc, data->StripeLocks, StripeCount);
                data->StripeLocks = null;
            }
            AllocatorManager.Free(alloc, data, 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetBucket(in TKey key)
        {
            uint h = (uint)key.GetHashCode();
            // Mix bits lightly for better distribution on sequential int keys
            h ^= h >> 16;
            return (int)(h & (uint)BucketCapacityMask);
        }

        public void Rehash(int newCapacity)
        {
            newCapacity = Math.Max(newCapacity, Math.Max(Count, 4));
            int newBucketCap = BucketCapFor(newCapacity);
            int newBucketMask = newBucketCap - 1;

            TKey* newKeys = AllocatorManager.Allocate<TKey>(Allocator, newCapacity);
            TValue* newValues = AllocatorManager.Allocate<TValue>(Allocator, newCapacity);
            int* newNext = AllocatorManager.Allocate<int>(Allocator, newCapacity);
            int* newBuckets = AllocatorManager.Allocate<int>(Allocator, newBucketCap);
            UnsafeUtility.MemSet(newBuckets, 0xFF, (long)newBucketCap * sizeof(int));

            int oldBucketCount = BucketCapacityMask + 1;
            int writeIdx = 0;
            for (int b = 0; b < oldBucketCount; b++)
            {
                int idx = Buckets[b];
                while (idx != -1)
                {
                    TKey k = Keys[idx];
                    TValue v = Values[idx];
                    int nextIdx = Next[idx];

                    uint h = (uint)k.GetHashCode();
                    h ^= h >> 16;
                    int nb = (int)(h & (uint)newBucketMask);

                    newKeys[writeIdx] = k;
                    newValues[writeIdx] = v;
                    newNext[writeIdx] = newBuckets[nb];
                    newBuckets[nb] = writeIdx;
                    writeIdx++;

                    idx = nextIdx;
                }
            }

            FreeBuffers();
            Keys = newKeys;
            Values = newValues;
            Next = newNext;
            Buckets = newBuckets;
            Capacity = newCapacity;
            BucketCapacityMask = newBucketMask;
            AllocatedIndex = writeIdx;
            FirstFreeIdx = -1;
            Count = writeIdx;
        }

        public void Clear()
        {
            UnsafeUtility.MemSet(Buckets, 0xFF, (long)(BucketCapacityMask + 1) * sizeof(int));
            AllocatedIndex = 0;
            FirstFreeIdx = -1;
            Count = 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Find(in TKey key)
        {
            int bucket = GetBucket(in key);
            int idx = Buckets[bucket];
            while (idx != -1)
            {
                if (Keys[idx].Equals(key))
                    return idx;
                idx = Next[idx];
            }
            return -1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private int AllocSlot()
        {
            if (FirstFreeIdx != -1)
            {
                int idx = FirstFreeIdx;
                FirstFreeIdx = Next[idx];
                return idx;
            }
            return AllocatedIndex++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryAdd(in TKey key, in TValue value)
        {
            int bucket = GetBucket(in key);
            int idx = Buckets[bucket];
            while (idx != -1)
            {
                if (Keys[idx].Equals(key))
                    return false;
                idx = Next[idx];
            }

            if (FirstFreeIdx == -1 && AllocatedIndex >= Capacity)
            {
                Rehash(Math.Max(Capacity * 2, 8));
                bucket = GetBucket(in key);
            }

            int slot = AllocSlot();
            Keys[slot] = key;
            Values[slot] = value;
            Next[slot] = Buckets[bucket];
            Buckets[bucket] = slot;
            Count++;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddMulti(in TKey key, in TValue value)
        {
            if (FirstFreeIdx == -1 && AllocatedIndex >= Capacity)
                Rehash(Math.Max(Capacity * 2, 8));

            int bucket = GetBucket(in key);
            int slot = AllocSlot();
            Keys[slot] = key;
            Values[slot] = value;
            Next[slot] = Buckets[bucket];
            Buckets[bucket] = slot;
            Count++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetOrAdd(in TKey key, in TValue value)
        {
            int bucket = GetBucket(in key);
            int idx = Buckets[bucket];
            while (idx != -1)
            {
                if (Keys[idx].Equals(key))
                {
                    Values[idx] = value;
                    return;
                }
                idx = Next[idx];
            }

            if (FirstFreeIdx == -1 && AllocatedIndex >= Capacity)
            {
                Rehash(Math.Max(Capacity * 2, 8));
                bucket = GetBucket(in key);
            }

            int slot = AllocSlot();
            Keys[slot] = key;
            Values[slot] = value;
            Next[slot] = Buckets[bucket];
            Buckets[bucket] = slot;
            Count++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Remove(in TKey key)
        {
            int bucket = GetBucket(in key);
            int prev = -1;
            int idx = Buckets[bucket];
            while (idx != -1)
            {
                if (Keys[idx].Equals(key))
                {
                    if (prev == -1)
                        Buckets[bucket] = Next[idx];
                    else
                        Next[prev] = Next[idx];
                    Next[idx] = FirstFreeIdx;
                    FirstFreeIdx = idx;
                    Count--;
                    return true;
                }
                prev = idx;
                idx = Next[idx];
            }
            return false;
        }

        public int RemoveAllForKey(in TKey key)
        {
            int bucket = GetBucket(in key);
            int prev = -1;
            int idx = Buckets[bucket];
            int removed = 0;
            while (idx != -1)
            {
                int nextIdx = Next[idx];
                if (Keys[idx].Equals(key))
                {
                    if (prev == -1)
                        Buckets[bucket] = nextIdx;
                    else
                        Next[prev] = nextIdx;
                    Next[idx] = FirstFreeIdx;
                    FirstFreeIdx = idx;
                    Count--;
                    removed++;
                }
                else
                {
                    prev = idx;
                }
                idx = nextIdx;
            }
            return removed;
        }

        public void RemoveIterator(NativeParallelMultiHashMapIterator<TKey> it)
        {
            int target = it.EntryIndex;
            if (target < 0) return;
            int bucket = GetBucket(in it.Key);
            int prev = -1;
            int idx = Buckets[bucket];
            while (idx != -1)
            {
                int nextIdx = Next[idx];
                if (idx == target)
                {
                    if (prev == -1)
                        Buckets[bucket] = nextIdx;
                    else
                        Next[prev] = nextIdx;
                    Next[idx] = FirstFreeIdx;
                    FirstFreeIdx = idx;
                    Count--;
                    return;
                }
                prev = idx;
                idx = nextIdx;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private int AllocSlotAtomic()
        {
            // Check free list under spinlock if non-empty
            if (Volatile.Read(ref FirstFreeIdx) != -1)
            {
                while (Interlocked.Exchange(ref AllocSpinLock, 1) != 0)
                    Thread.SpinWait(1);
                try
                {
                    if (FirstFreeIdx != -1)
                    {
                        int freeIdx = FirstFreeIdx;
                        FirstFreeIdx = Next[freeIdx];
                        return freeIdx;
                    }
                }
                finally
                {
                    Volatile.Write(ref AllocSpinLock, 0);
                }
            }

            // Always bump AllocatedIndex atomically so concurrent threads never receive the same slot
            int idx = Interlocked.Increment(ref AllocatedIndex) - 1;
            if (idx < Capacity)
                return idx;
            Interlocked.Decrement(ref AllocatedIndex);
            return -1;
        }

        public bool ParallelTryAdd(in TKey key, in TValue value)
        {
            int bucket = GetBucket(in key);
            int stripe = bucket & StripeMask;
            ref int stripeLock = ref StripeLocks[stripe];
            while (Interlocked.Exchange(ref stripeLock, 1) != 0)
                Thread.SpinWait(1);
            try
            {
                int idx = Buckets[bucket];
                while (idx != -1)
                {
                    if (Keys[idx].Equals(key))
                        return false;
                    idx = Next[idx];
                }

                int slot = AllocSlotAtomic();
                if (slot < 0)
                    throw new InvalidOperationException($"HashMap capacity ({Capacity}) exceeded in ParallelWriter.TryAdd.");

                Keys[slot] = key;
                Values[slot] = value;
                Next[slot] = Buckets[bucket];
                Buckets[bucket] = slot;
                Interlocked.Increment(ref Count);
                return true;
            }
            finally
            {
                Volatile.Write(ref stripeLock, 0);
            }
        }

        public void ParallelAddMulti(in TKey key, in TValue value)
        {
            int slot = AllocSlotAtomic();
            if (slot < 0)
                throw new InvalidOperationException($"MultiHashMap capacity ({Capacity}) exceeded in ParallelWriter.Add.");

            Keys[slot] = key;
            Values[slot] = value;

            int bucket = GetBucket(in key);
            int oldHead;
            do
            {
                oldHead = Volatile.Read(ref Buckets[bucket]);
                Next[slot] = oldHead;
            } while (Interlocked.CompareExchange(ref Buckets[bucket], slot, oldHead) != oldHead);
            Interlocked.Increment(ref Count);
        }

        public bool TryGetFirstValue(in TKey key, out TValue item, out NativeParallelMultiHashMapIterator<TKey> it)
        {
            int bucket = GetBucket(in key);
            int idx = Buckets[bucket];
            while (idx != -1)
            {
                int nextIdx = Next[idx];
                if (Keys[idx].Equals(key))
                {
                    item = Values[idx];
                    it = new NativeParallelMultiHashMapIterator<TKey>
                    {
                        Key = key,
                        EntryIndex = idx,
                        NextEntryIndex = nextIdx,
                    };
                    return true;
                }
                idx = nextIdx;
            }
            item = default;
            it = new NativeParallelMultiHashMapIterator<TKey> { Key = key, EntryIndex = -1, NextEntryIndex = -1 };
            return false;
        }

        public bool TryGetNextValue(out TValue item, ref NativeParallelMultiHashMapIterator<TKey> it)
        {
            int idx = it.NextEntryIndex;
            while (idx != -1)
            {
                int nextIdx = Next[idx];
                if (Keys[idx].Equals(it.Key))
                {
                    item = Values[idx];
                    it.EntryIndex = idx;
                    it.NextEntryIndex = nextIdx;
                    return true;
                }
                idx = nextIdx;
            }
            item = default;
            it.EntryIndex = -1;
            it.NextEntryIndex = -1;
            return false;
        }

        public int CountValuesForKey(in TKey key)
        {
            int count = 0;
            int bucket = GetBucket(in key);
            int idx = Buckets[bucket];
            while (idx != -1)
            {
                if (Keys[idx].Equals(key)) count++;
                idx = Next[idx];
            }
            return count;
        }

        public NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator)
        {
            var arr = CollectionHelper.CreateNativeArray<TKey>(Count, allocator, NativeArrayOptions.UninitializedMemory);
            int written = 0;
            int bucketCount = BucketCapacityMask + 1;
            TKey* dst = (TKey*)arr.GetUnsafePtr();
            for (int b = 0; b < bucketCount; b++)
            {
                for (int idx = Buckets[b]; idx != -1; idx = Next[idx])
                    dst[written++] = Keys[idx];
            }
            return arr;
        }

        public NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator)
        {
            var arr = CollectionHelper.CreateNativeArray<TValue>(Count, allocator, NativeArrayOptions.UninitializedMemory);
            int written = 0;
            int bucketCount = BucketCapacityMask + 1;
            TValue* dst = (TValue*)arr.GetUnsafePtr();
            for (int b = 0; b < bucketCount; b++)
            {
                for (int idx = Buckets[b]; idx != -1; idx = Next[idx])
                    dst[written++] = Values[idx];
            }
            return arr;
        }

        public NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator)
        {
            var result = new NativeKeyValueArrays<TKey, TValue>(Count, allocator, NativeArrayOptions.UninitializedMemory);
            int written = 0;
            int bucketCount = BucketCapacityMask + 1;
            TKey* kdst = (TKey*)result.Keys.GetUnsafePtr();
            TValue* vdst = (TValue*)result.Values.GetUnsafePtr();
            for (int b = 0; b < bucketCount; b++)
            {
                for (int idx = Buckets[b]; idx != -1; idx = Next[idx])
                {
                    kdst[written] = Keys[idx];
                    vdst[written] = Values[idx];
                    written++;
                }
            }
            return result;
        }
    }

    internal unsafe struct HashMapDisposeJob<TKey, TValue> : IJob
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        public HashMapData<TKey, TValue>* Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        public AtomicSafetyHandle Safety;
#endif

        public void Execute()
        {
            if (Data != null)
                HashMapData<TKey, TValue>.Destroy(Data);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsDefaultValue(in Safety) && !AtomicSafetyHandle.IsTempMemoryHandle(Safety))
                AtomicSafetyHandle.Release(Safety);
#endif
        }
    }
}

namespace Unity.Collections.LowLevel.Unsafe
{
    public unsafe struct KeyValue<TKey, TValue>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        internal HashMapData<TKey, TValue>* m_Data;
        internal int m_Index;

        public static KeyValue<TKey, TValue> Null => new KeyValue<TKey, TValue> { m_Data = null, m_Index = -1 };

        public TKey Key
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_Data != null && m_Index >= 0 ? m_Data->Keys[m_Index] : default;
        }

        public ref TValue Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref m_Data->Values[m_Index];
        }

        public bool GetKeyValue(out TKey key, out TValue value)
        {
            if (m_Data != null && m_Index >= 0)
            {
                key = m_Data->Keys[m_Index];
                value = m_Data->Values[m_Index];
                return true;
            }
            key = default;
            value = default;
            return false;
        }
    }

    public unsafe struct UnsafeParallelHashMapBucketData
    {
        [NativeDisableUnsafePtrRestriction]
        public readonly byte* values;
        [NativeDisableUnsafePtrRestriction]
        public readonly byte* keys;
        [NativeDisableUnsafePtrRestriction]
        public readonly byte* next;
        [NativeDisableUnsafePtrRestriction]
        public readonly byte* buckets;
        public readonly int bucketCapacityMask;

        internal UnsafeParallelHashMapBucketData(byte* v, byte* k, byte* n, byte* b, int mask)
        {
            values = v;
            keys = k;
            next = n;
            buckets = b;
            bucketCapacityMask = mask;
        }
    }

    public struct UntypedUnsafeParallelHashMap
    {
        [NativeDisableUnsafePtrRestriction]
        internal IntPtr m_Buffer;
        internal AllocatorManager.AllocatorHandle m_AllocatorLabel;
    }

    public unsafe struct UnsafeHashMap<TKey, TValue> : INativeDisposable, IEnumerable<KVPair<TKey, TValue>>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        public const int MaxCapacity = 536870912;

        [NativeDisableUnsafePtrRestriction]
        internal HashMapData<TKey, TValue>* m_Data;

        public UnsafeHashMap(int initialCapacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = HashMapData<TKey, TValue>.Create(initialCapacity, allocator, allocateLocks: false);
        }

        public bool IsCreated => m_Data != null;
        public bool IsEmpty => !IsCreated || m_Data->Count == 0;
        public int Count => IsCreated ? m_Data->Count : 0;

        public int Capacity
        {
            get => IsCreated ? m_Data->Capacity : 0;
            set
            {
                if (IsCreated && value > m_Data->Capacity)
                    m_Data->Rehash(value);
            }
        }

        public TValue this[TKey key]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (TryGetValue(key, out TValue val))
                    return val;
                throw new ArgumentException($"Key '{key}' is not present in UnsafeHashMap.");
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => m_Data->SetOrAdd(in key, in value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(TKey key, TValue item)
        {
            if (!TryAdd(key, item))
                throw new ArgumentException($"An item with the same key '{key}' has already been added.");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryAdd(TKey key, TValue item) => m_Data->TryAdd(in key, in item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetValue(TKey key, out TValue item)
        {
            int idx = m_Data->Find(in key);
            if (idx >= 0)
            {
                item = m_Data->Values[idx];
                return true;
            }
            item = default;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ContainsKey(TKey key) => m_Data->Find(in key) >= 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Remove(TKey key) => m_Data->Remove(in key);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => m_Data->Clear();

        public void TrimExcess()
        {
            if (IsCreated && m_Data->Capacity > m_Data->Count)
                m_Data->Rehash(Math.Max(m_Data->Count, 4));
        }

        public NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyArray(allocator);
        public NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetValueArray(allocator);
        public NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyValueArrays(allocator);

        public ReadOnly AsReadOnly() => new ReadOnly(m_Data);
        public Enumerator GetEnumerator() => new Enumerator(m_Data);
        IEnumerator<KVPair<TKey, TValue>> IEnumerable<KVPair<TKey, TValue>>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose()
        {
            if (m_Data == null) return;
            HashMapData<TKey, TValue>.Destroy(m_Data);
            m_Data = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_Data == null) return inputDeps;
            var handle = new HashMapDisposeJob<TKey, TValue> { Data = m_Data }.Schedule(inputDeps);
            m_Data = null;
            return handle;
        }

        public struct Enumerator : IEnumerator<KVPair<TKey, TValue>>
        {
            private readonly HashMapData<TKey, TValue>* m_Data;
            private int m_Bucket;
            private int m_EntryIndex;

            internal Enumerator(HashMapData<TKey, TValue>* data)
            {
                m_Data = data;
                m_Bucket = -1;
                m_EntryIndex = -1;
            }

            public KVPair<TKey, TValue> Current => new KVPair<TKey, TValue> { m_Data = m_Data, m_Index = m_EntryIndex };
            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                if (m_Data == null) return false;
                if (m_EntryIndex != -1)
                {
                    m_EntryIndex = m_Data->Next[m_EntryIndex];
                    if (m_EntryIndex != -1) return true;
                }
                int bucketCount = m_Data->BucketCapacityMask + 1;
                while (++m_Bucket < bucketCount)
                {
                    m_EntryIndex = m_Data->Buckets[m_Bucket];
                    if (m_EntryIndex != -1) return true;
                }
                m_EntryIndex = -1;
                return false;
            }

            public void Reset() { m_Bucket = -1; m_EntryIndex = -1; }
            public void Dispose() { }
        }

        public readonly struct ReadOnly : IEnumerable<KVPair<TKey, TValue>>
        {
            [NativeDisableUnsafePtrRestriction]
            internal readonly HashMapData<TKey, TValue>* m_Data;
            internal ReadOnly(HashMapData<TKey, TValue>* data) { m_Data = data; }

            public bool IsCreated => m_Data != null;
            public bool IsEmpty => !IsCreated || m_Data->Count == 0;
            public int Count => IsCreated ? m_Data->Count : 0;
            public int Capacity => IsCreated ? m_Data->Capacity : 0;

            public TValue this[TKey key]
            {
                get
                {
                    if (TryGetValue(key, out TValue val)) return val;
                    throw new ArgumentException($"Key '{key}' not found.");
                }
            }

            public readonly bool TryGetValue(TKey key, out TValue item)
            {
                int idx = m_Data->Find(in key);
                if (idx >= 0) { item = m_Data->Values[idx]; return true; }
                item = default;
                return false;
            }

            public readonly bool ContainsKey(TKey key) => m_Data->Find(in key) >= 0;
            public readonly NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyArray(allocator);
            public readonly NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetValueArray(allocator);
            public readonly NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyValueArrays(allocator);
            public readonly Enumerator GetEnumerator() => new Enumerator(m_Data);
            IEnumerator<KVPair<TKey, TValue>> IEnumerable<KVPair<TKey, TValue>>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }

    public unsafe struct UnsafeHashSet<T> : INativeDisposable, IEnumerable<T>
        where T : unmanaged, IEquatable<T>
    {
        public const int MaxCapacity = 536870912;

        internal UnsafeHashMap<T, byte> m_Data;

        public UnsafeHashSet(int initialCapacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = new UnsafeHashMap<T, byte>(initialCapacity, allocator);
        }

        public bool IsCreated => m_Data.IsCreated;
        public bool IsEmpty => m_Data.IsEmpty;
        public int Count => m_Data.Count;
        public int Capacity { get => m_Data.Capacity; set => m_Data.Capacity = value; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Add(T item) => m_Data.TryAdd(item, 0);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Contains(T item) => m_Data.ContainsKey(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Remove(T item) => m_Data.Remove(item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => m_Data.Clear();

        public void TrimExcess() => m_Data.TrimExcess();
        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) => m_Data.GetKeyArray(allocator);
        public ReadOnly AsReadOnly() => new ReadOnly(m_Data.AsReadOnly());
        public Enumerator GetEnumerator() => new Enumerator(m_Data.GetEnumerator());
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public void Dispose() => m_Data.Dispose();
        public JobHandle Dispose(JobHandle inputDeps) => m_Data.Dispose(inputDeps);

        public struct Enumerator : IEnumerator<T>
        {
            private UnsafeHashMap<T, byte>.Enumerator m_Inner;
            internal Enumerator(UnsafeHashMap<T, byte>.Enumerator inner) { m_Inner = inner; }
            public T Current => m_Inner.Current.Key;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        public readonly struct ReadOnly : IEnumerable<T>
        {
            internal readonly UnsafeHashMap<T, byte>.ReadOnly m_Inner;
            internal ReadOnly(UnsafeHashMap<T, byte>.ReadOnly inner) { m_Inner = inner; }
            public bool IsCreated => m_Inner.IsCreated;
            public bool IsEmpty => m_Inner.IsEmpty;
            public int Count => m_Inner.Count;
            public int Capacity => m_Inner.Capacity;
            public readonly bool Contains(T item) => m_Inner.ContainsKey(item);
            public readonly NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) => m_Inner.GetKeyArray(allocator);
            public readonly Enumerator GetEnumerator() => new Enumerator(m_Inner.GetEnumerator());
            IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }

    public unsafe struct UnsafeParallelHashMap<TKey, TValue> : INativeDisposable, IEnumerable<KeyValue<TKey, TValue>>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        public const int MaxCapacity = 1073741823;

        [NativeDisableUnsafePtrRestriction]
        internal HashMapData<TKey, TValue>* m_Data;

        public UnsafeParallelHashMap(int capacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = HashMapData<TKey, TValue>.Create(capacity, allocator, allocateLocks: true);
        }

        public bool IsCreated => m_Data != null;
        public bool IsEmpty => !IsCreated || m_Data->Count == 0;
        public readonly int Count() => IsCreated ? m_Data->Count : 0;

        public int Capacity
        {
            get => IsCreated ? m_Data->Capacity : 0;
            set
            {
                if (IsCreated && value > m_Data->Capacity)
                    m_Data->Rehash(value);
            }
        }

        public TValue this[TKey key]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (TryGetValue(key, out TValue val)) return val;
                throw new ArgumentException($"Key '{key}' is not present in UnsafeParallelHashMap.");
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => m_Data->SetOrAdd(in key, in value);
        }

        public void Add(TKey key, TValue item)
        {
            if (!TryAdd(key, item))
                throw new ArgumentException($"An item with the same key '{key}' has already been added.");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryAdd(TKey key, TValue item) => m_Data->TryAdd(in key, in item);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryGetValue(TKey key, out TValue item)
        {
            int idx = m_Data->Find(in key);
            if (idx >= 0) { item = m_Data->Values[idx]; return true; }
            item = default;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ContainsKey(TKey key) => m_Data->Find(in key) >= 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Remove(TKey key) => m_Data->Remove(in key);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => m_Data->Clear();

        public NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyArray(allocator);
        public NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetValueArray(allocator);
        public NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyValueArrays(allocator);

        public ReadOnly AsReadOnly() => new ReadOnly(m_Data);
        public ParallelWriter AsParallelWriter() => new ParallelWriter(m_Data);
        public Enumerator GetEnumerator() => new Enumerator(m_Data);
        IEnumerator<KeyValue<TKey, TValue>> IEnumerable<KeyValue<TKey, TValue>>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        internal UnsafeParallelHashMapBucketData GetUnsafeBucketData()
            => new UnsafeParallelHashMapBucketData((byte*)m_Data->Values, (byte*)m_Data->Keys, (byte*)m_Data->Next, (byte*)m_Data->Buckets, m_Data->BucketCapacityMask);

        public void Dispose()
        {
            if (m_Data == null) return;
            HashMapData<TKey, TValue>.Destroy(m_Data);
            m_Data = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_Data == null) return inputDeps;
            var handle = new HashMapDisposeJob<TKey, TValue> { Data = m_Data }.Schedule(inputDeps);
            m_Data = null;
            return handle;
        }

        public struct Enumerator : IEnumerator<KeyValue<TKey, TValue>>
        {
            private readonly HashMapData<TKey, TValue>* m_Data;
            private int m_Bucket;
            private int m_EntryIndex;

            internal Enumerator(HashMapData<TKey, TValue>* data)
            {
                m_Data = data;
                m_Bucket = -1;
                m_EntryIndex = -1;
            }

            public KeyValue<TKey, TValue> Current => new KeyValue<TKey, TValue> { m_Data = m_Data, m_Index = m_EntryIndex };
            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                if (m_Data == null) return false;
                if (m_EntryIndex != -1)
                {
                    m_EntryIndex = m_Data->Next[m_EntryIndex];
                    if (m_EntryIndex != -1) return true;
                }
                int bucketCount = m_Data->BucketCapacityMask + 1;
                while (++m_Bucket < bucketCount)
                {
                    m_EntryIndex = m_Data->Buckets[m_Bucket];
                    if (m_EntryIndex != -1) return true;
                }
                m_EntryIndex = -1;
                return false;
            }

            public void Reset() { m_Bucket = -1; m_EntryIndex = -1; }
            public void Dispose() { }
        }

        public readonly struct ReadOnly : IEnumerable<KeyValue<TKey, TValue>>
        {
            [NativeDisableUnsafePtrRestriction]
            internal readonly HashMapData<TKey, TValue>* m_Data;
            internal ReadOnly(HashMapData<TKey, TValue>* data) { m_Data = data; }

            public bool IsCreated => m_Data != null;
            public bool IsEmpty => !IsCreated || m_Data->Count == 0;
            public int Capacity => IsCreated ? m_Data->Capacity : 0;
            public readonly int Count() => IsCreated ? m_Data->Count : 0;

            public TValue this[TKey key]
            {
                get
                {
                    if (TryGetValue(key, out TValue val)) return val;
                    throw new ArgumentException($"Key '{key}' not found.");
                }
            }

            public readonly bool TryGetValue(TKey key, out TValue item)
            {
                int idx = m_Data->Find(in key);
                if (idx >= 0) { item = m_Data->Values[idx]; return true; }
                item = default;
                return false;
            }

            public readonly bool ContainsKey(TKey key) => m_Data->Find(in key) >= 0;
            public readonly NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyArray(allocator);
            public readonly NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetValueArray(allocator);
            public readonly NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyValueArrays(allocator);
            public readonly Enumerator GetEnumerator() => new Enumerator(m_Data);
            IEnumerator<KeyValue<TKey, TValue>> IEnumerable<KeyValue<TKey, TValue>>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public struct ParallelWriter
        {
            [NativeDisableUnsafePtrRestriction]
            internal HashMapData<TKey, TValue>* m_Data;
            [NativeSetThreadIndex]
            internal int m_ThreadIndex;

            internal ParallelWriter(HashMapData<TKey, TValue>* data)
            {
                m_Data = data;
                m_ThreadIndex = 0;
            }

            public int Capacity => m_Data->Capacity;
            public int ThreadIndex => m_ThreadIndex;

            public bool TryAdd(TKey key, TValue item) => m_Data->ParallelTryAdd(in key, in item);
            public bool TryAdd(TKey key, TValue item, int threadIndexOverride) => m_Data->ParallelTryAdd(in key, in item);
            public void Add(TKey key, TValue item)
            {
                if (!TryAdd(key, item))
                    throw new ArgumentException($"Key '{key}' already exists.");
            }
            public void Add(TKey key, TValue item, int threadIndexOverride) => Add(key, item);
        }
    }

    public unsafe struct UnsafeParallelHashSet<T> : INativeDisposable, IEnumerable<T>
        where T : unmanaged, IEquatable<T>
    {
        public const int MaxCapacity = 1073741823;

        internal UnsafeParallelHashMap<T, byte> m_Data;

        public UnsafeParallelHashSet(int capacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = new UnsafeParallelHashMap<T, byte>(capacity, allocator);
        }

        public bool IsCreated => m_Data.IsCreated;
        public bool IsEmpty => m_Data.IsEmpty;
        public int Count() => m_Data.Count();
        public int Capacity { get => m_Data.Capacity; set => m_Data.Capacity = value; }

        public bool Add(T item) => m_Data.TryAdd(item, 0);
        public bool Contains(T item) => m_Data.ContainsKey(item);
        public bool Remove(T item) => m_Data.Remove(item);
        public void Clear() => m_Data.Clear();
        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) => m_Data.GetKeyArray(allocator);
        public ReadOnly AsReadOnly() => new ReadOnly(m_Data.AsReadOnly());
        public ParallelWriter AsParallelWriter() => new ParallelWriter(m_Data.AsParallelWriter());
        public Enumerator GetEnumerator() => new Enumerator(m_Data.GetEnumerator());
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public void Dispose() => m_Data.Dispose();
        public JobHandle Dispose(JobHandle inputDeps) => m_Data.Dispose(inputDeps);

        public struct Enumerator : IEnumerator<T>
        {
            private UnsafeParallelHashMap<T, byte>.Enumerator m_Inner;
            internal Enumerator(UnsafeParallelHashMap<T, byte>.Enumerator inner) { m_Inner = inner; }
            public T Current => m_Inner.Current.Key;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        public readonly struct ReadOnly : IEnumerable<T>
        {
            internal readonly UnsafeParallelHashMap<T, byte>.ReadOnly m_Inner;
            internal ReadOnly(UnsafeParallelHashMap<T, byte>.ReadOnly inner) { m_Inner = inner; }
            public bool IsCreated => m_Inner.IsCreated;
            public bool IsEmpty => m_Inner.IsEmpty;
            public int Capacity => m_Inner.Capacity;
            public readonly int Count() => m_Inner.Count();
            public readonly bool Contains(T item) => m_Inner.ContainsKey(item);
            public readonly NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator) => m_Inner.GetKeyArray(allocator);
            public readonly Enumerator GetEnumerator() => new Enumerator(m_Inner.GetEnumerator());
            IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        [NativeContainerIsAtomicWriteOnly]
        public struct ParallelWriter
        {
            private UnsafeParallelHashMap<T, byte>.ParallelWriter m_Inner;
            internal ParallelWriter(UnsafeParallelHashMap<T, byte>.ParallelWriter inner) { m_Inner = inner; }
            public int Capacity => m_Inner.Capacity;
            public bool Add(T item) => m_Inner.TryAdd(item, 0);
            public bool Add(T item, int threadIndexOverride) => m_Inner.TryAdd(item, 0, threadIndexOverride);
        }
    }

    public unsafe struct UnsafeParallelMultiHashMap<TKey, TValue> : INativeDisposable, IEnumerable<KeyValue<TKey, TValue>>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
    {
        public const int MaxCapacity = 1073741823;

        [NativeDisableUnsafePtrRestriction]
        internal HashMapData<TKey, TValue>* m_Data;

        public UnsafeParallelMultiHashMap(int capacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = HashMapData<TKey, TValue>.Create(capacity, allocator, allocateLocks: true);
        }

        public bool IsCreated => m_Data != null;
        public bool IsEmpty => !IsCreated || m_Data->Count == 0;
        public readonly int Count() => IsCreated ? m_Data->Count : 0;

        public int Capacity
        {
            get => IsCreated ? m_Data->Capacity : 0;
            set
            {
                if (IsCreated && value > m_Data->Capacity)
                    m_Data->Rehash(value);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(TKey key, TValue item) => m_Data->AddMulti(in key, in item);

        public void Clear() => m_Data->Clear();

        public readonly bool ContainsKey(TKey key) => m_Data->Find(in key) >= 0;

        public readonly int CountValuesForKey(TKey key) => m_Data->CountValuesForKey(in key);

        public readonly bool TryGetFirstValue(TKey key, out TValue item, out NativeParallelMultiHashMapIterator<TKey> it)
            => m_Data->TryGetFirstValue(in key, out item, out it);

        public readonly bool TryGetNextValue(out TValue item, ref NativeParallelMultiHashMapIterator<TKey> it)
            => m_Data->TryGetNextValue(out item, ref it);

        public bool SetValue(TValue item, NativeParallelMultiHashMapIterator<TKey> it)
        {
            if (it.EntryIndex < 0 || it.EntryIndex >= m_Data->Capacity) return false;
            m_Data->Values[it.EntryIndex] = item;
            return true;
        }

        public int Remove(TKey key) => m_Data->RemoveAllForKey(in key);

        public void Remove(NativeParallelMultiHashMapIterator<TKey> it) => m_Data->RemoveIterator(it);

        public void Remove<TValueEQ>(TKey key, TValueEQ value) where TValueEQ : unmanaged, IEquatable<TValueEQ>
        {
            if (TryGetFirstValue(key, out TValue cur, out var it))
            {
                do
                {
                    if (UnsafeUtility.As<TValue, TValueEQ>(ref cur).Equals(value))
                        Remove(it);
                } while (TryGetNextValue(out cur, ref it));
            }
        }

        public readonly NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyArray(allocator);
        public readonly NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetValueArray(allocator);
        public readonly NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyValueArrays(allocator);

        public Enumerator GetValuesForKey(TKey key) => new Enumerator(m_Data, key);
        public KeyValueEnumerator GetEnumerator() => new KeyValueEnumerator(m_Data);
        IEnumerator<KeyValue<TKey, TValue>> IEnumerable<KeyValue<TKey, TValue>>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public ReadOnly AsReadOnly() => new ReadOnly(m_Data);
        public ParallelWriter AsParallelWriter() => new ParallelWriter(m_Data);

        internal UnsafeParallelHashMapBucketData GetUnsafeBucketData()
            => new UnsafeParallelHashMapBucketData((byte*)m_Data->Values, (byte*)m_Data->Keys, (byte*)m_Data->Next, (byte*)m_Data->Buckets, m_Data->BucketCapacityMask);

        public void Dispose()
        {
            if (m_Data == null) return;
            HashMapData<TKey, TValue>.Destroy(m_Data);
            m_Data = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_Data == null) return inputDeps;
            var handle = new HashMapDisposeJob<TKey, TValue> { Data = m_Data }.Schedule(inputDeps);
            m_Data = null;
            return handle;
        }

        public struct Enumerator : IEnumerator<TValue>
        {
            private readonly HashMapData<TKey, TValue>* m_Data;
            private readonly TKey m_Key;
            private NativeParallelMultiHashMapIterator<TKey> m_It;
            private TValue m_Value;
            private byte m_IsFirst;

            internal Enumerator(HashMapData<TKey, TValue>* data, TKey key)
            {
                m_Data = data;
                m_Key = key;
                m_It = default;
                m_Value = default;
                m_IsFirst = 1;
            }

            public TValue Current => m_Value;
            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                if (m_Data == null) return false;
                if (m_IsFirst != 0)
                {
                    m_IsFirst = 0;
                    return m_Data->TryGetFirstValue(in m_Key, out m_Value, out m_It);
                }
                return m_Data->TryGetNextValue(out m_Value, ref m_It);
            }

            public void Reset() => m_IsFirst = 1;
            public void Dispose() { }
            public Enumerator GetEnumerator() => this;
        }

        public struct KeyValueEnumerator : IEnumerator<KeyValue<TKey, TValue>>
        {
            private UnsafeParallelHashMap<TKey, TValue>.Enumerator m_Inner;
            internal KeyValueEnumerator(HashMapData<TKey, TValue>* data)
            {
                m_Inner = new UnsafeParallelHashMap<TKey, TValue>.Enumerator(data);
            }
            public KeyValue<TKey, TValue> Current => m_Inner.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext() => m_Inner.MoveNext();
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        public readonly struct ReadOnly : IEnumerable<KeyValue<TKey, TValue>>
        {
            [NativeDisableUnsafePtrRestriction]
            internal readonly HashMapData<TKey, TValue>* m_Data;
            internal ReadOnly(HashMapData<TKey, TValue>* data) { m_Data = data; }

            public bool IsCreated => m_Data != null;
            public bool IsEmpty => !IsCreated || m_Data->Count == 0;
            public int Capacity => IsCreated ? m_Data->Capacity : 0;
            public readonly int Count() => IsCreated ? m_Data->Count : 0;
            public readonly bool ContainsKey(TKey key) => m_Data->Find(in key) >= 0;
            public readonly bool TryGetFirstValue(TKey key, out TValue item, out NativeParallelMultiHashMapIterator<TKey> it)
                => m_Data->TryGetFirstValue(in key, out item, out it);
            public readonly bool TryGetNextValue(out TValue item, ref NativeParallelMultiHashMapIterator<TKey> it)
                => m_Data->TryGetNextValue(out item, ref it);
            public readonly NativeArray<TKey> GetKeyArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyArray(allocator);
            public readonly NativeArray<TValue> GetValueArray(AllocatorManager.AllocatorHandle allocator) => m_Data->GetValueArray(allocator);
            public readonly NativeKeyValueArrays<TKey, TValue> GetKeyValueArrays(AllocatorManager.AllocatorHandle allocator) => m_Data->GetKeyValueArrays(allocator);
            public KeyValueEnumerator GetEnumerator() => new KeyValueEnumerator(m_Data);
            IEnumerator<KeyValue<TKey, TValue>> IEnumerable<KeyValue<TKey, TValue>>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public struct ParallelWriter
        {
            [NativeDisableUnsafePtrRestriction]
            internal HashMapData<TKey, TValue>* m_Data;
            [NativeSetThreadIndex]
            internal int m_ThreadIndex;

            internal ParallelWriter(HashMapData<TKey, TValue>* data) { m_Data = data; m_ThreadIndex = 0; }
            public int Capacity => m_Data->Capacity;

            public void Add(TKey key, TValue item) => m_Data->ParallelAddMulti(in key, in item);
            public void Add(TKey key, TValue item, int threadIndexOverride) => m_Data->ParallelAddMulti(in key, in item);
        }
    }
}
