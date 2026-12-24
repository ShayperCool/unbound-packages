using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections.LowLevel.Unsafe
{
    public unsafe struct UnsafeBitArray : INativeDisposable
    {
        public const int MaxCapacity = 2147483584;

        [NativeDisableUnsafePtrRestriction]
        public ulong* Ptr;
        public int Length;
        public int Capacity;
        public AllocatorManager.AllocatorHandle Allocator;

        public bool IsCreated => Ptr != null;
        public bool IsEmpty => !IsCreated || Length == 0;

        public UnsafeBitArray(void* ptr, int sizeInBytes, AllocatorManager.AllocatorHandle allocator = default)
        {
            Ptr = (ulong*)ptr;
            Length = sizeInBytes * 8;
            Capacity = sizeInBytes * 8;
            Allocator = allocator;
        }

        public UnsafeBitArray(int numBits, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
        {
            Ptr = null;
            Length = 0;
            Capacity = 0;
            Allocator = allocator;
            int words = Math.Max(1, (numBits + 63) >> 6);
            Ptr = AllocatorManager.Allocate<ulong>(allocator, words);
            Capacity = words * 64;
            Length = numBits;
            if (options == NativeArrayOptions.ClearMemory)
                UnsafeUtility.MemClear(Ptr, (long)words * sizeof(ulong));
        }

        public void SetCapacity(int capacityInBits)
        {
            if (capacityInBits < Length)
                throw new ArgumentOutOfRangeException(nameof(capacityInBits), $"Capacity {capacityInBits} cannot be smaller than Length {Length}.");
            int newWords = Math.Max(1, (capacityInBits + 63) >> 6);
            int oldWords = (Capacity + 63) >> 6;
            if (newWords == oldWords && Ptr != null) return;

            ulong* newPtr = AllocatorManager.Allocate<ulong>(Allocator, newWords);
            if (Ptr != null)
            {
                int copyWords = Math.Min(oldWords, newWords);
                if (copyWords > 0)
                    UnsafeUtility.MemCpy(newPtr, Ptr, (long)copyWords * sizeof(ulong));
                if (Allocator.IsValid)
                    AllocatorManager.Free(Allocator, Ptr, oldWords);
            }
            Ptr = newPtr;
            Capacity = newWords * 64;
        }

        public void Resize(int numBits, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            if (numBits < 0) throw new ArgumentOutOfRangeException(nameof(numBits));
            int oldLen = Length;
            if (numBits > Capacity)
                SetCapacity(Math.Max(numBits, Capacity * 2));
            Length = numBits;
            if (options == NativeArrayOptions.ClearMemory && numBits > oldLen)
                SetBits(oldLen, false, numBits - oldLen);
        }

        public void TrimExcess()
        {
            int reqWords = Math.Max(1, (Length + 63) >> 6);
            if (reqWords * 64 < Capacity)
                SetCapacity(reqWords * 64);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear()
        {
            if (Ptr != null && Length > 0)
            {
                int words = (Length + 63) >> 6;
                UnsafeUtility.MemClear(Ptr, (long)words * sizeof(ulong));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Set(ulong* ptr, int pos, bool value)
        {
            int idx = pos >> 6;
            ulong mask = 1uL << (pos & 63);
            if (value) ptr[idx] |= mask;
            else ptr[idx] &= ~mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Set(int pos, bool value) => Set(Ptr, pos, value);

        public void SetBits(int pos, bool value, int numBits)
        {
            if (numBits <= 0) return;
            int end = pos + numBits;
            int idx = pos >> 6;
            int endIdx = (end - 1) >> 6;

            ulong firstMask = ~0uL << (pos & 63);
            ulong lastMask = ~0uL >> ((64 - (end & 63)) & 63);

            if (idx == endIdx)
            {
                ulong mask = firstMask & lastMask;
                if (value) Ptr[idx] |= mask;
                else Ptr[idx] &= ~mask;
                return;
            }

            if (value)
            {
                Ptr[idx] |= firstMask;
                for (int i = idx + 1; i < endIdx; i++) Ptr[i] = ~0uL;
                Ptr[endIdx] |= lastMask;
            }
            else
            {
                Ptr[idx] &= ~firstMask;
                for (int i = idx + 1; i < endIdx; i++) Ptr[i] = 0uL;
                Ptr[endIdx] &= ~lastMask;
            }
        }

        public void SetBits(int pos, ulong value, int numBits = 1)
        {
            if (numBits <= 0) return;
            int bitOffset = pos & 63;
            int idx = pos >> 6;
            ulong mask = numBits >= 64 ? ~0uL : ((1uL << numBits) - 1uL);
            ulong v = value & mask;

            if (bitOffset + numBits <= 64)
            {
                Ptr[idx] = (Ptr[idx] & ~(mask << bitOffset)) | (v << bitOffset);
            }
            else
            {
                int lowBits = 64 - bitOffset;
                int highBits = numBits - lowBits;
                ulong lowMask = ~0uL << bitOffset;
                ulong highMask = (1uL << highBits) - 1uL;
                Ptr[idx] = (Ptr[idx] & ~lowMask) | (v << bitOffset);
                Ptr[idx + 1] = (Ptr[idx + 1] & ~highMask) | (v >> lowBits);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static ulong GetBitsCore(ulong* ptr, int pos, int numBits)
        {
            if (numBits <= 0) return 0uL;
            int bitOffset = pos & 63;
            int idx = pos >> 6;
            ulong mask = numBits >= 64 ? ~0uL : ((1uL << numBits) - 1uL);
            if (bitOffset + numBits <= 64)
                return (ptr[idx] >> bitOffset) & mask;

            int lowBits = 64 - bitOffset;
            ulong lo = ptr[idx] >> bitOffset;
            ulong hi = ptr[idx + 1] << lowBits;
            return (lo | hi) & mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong GetBits(int pos, int numBits = 1) => GetBitsCore(Ptr, pos, numBits);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsSet(int pos) => (Ptr[pos >> 6] & (1uL << (pos & 63))) != 0uL;

        internal static int CountBitsCore(ulong* ptr, int pos, int numBits)
        {
            if (numBits <= 0) return 0;
            int end = pos + numBits;
            int idx = pos >> 6;
            int endIdx = (end - 1) >> 6;
            ulong firstMask = ~0uL << (pos & 63);
            ulong lastMask = ~0uL >> ((64 - (end & 63)) & 63);

            if (idx == endIdx)
                return BitMath.PopCount(ptr[idx] & firstMask & lastMask);

            int total = BitMath.PopCount(ptr[idx] & firstMask);
            for (int i = idx + 1; i < endIdx; i++)
                total += BitMath.PopCount(ptr[i]);
            total += BitMath.PopCount(ptr[endIdx] & lastMask);
            return total;
        }

        public int CountBits(int pos, int numBits = 1) => CountBitsCore(Ptr, pos, numBits);

        internal static bool TestNoneCore(ulong* ptr, int pos, int numBits)
        {
            if (numBits <= 0) return true;
            int end = pos + numBits;
            int idx = pos >> 6;
            int endIdx = (end - 1) >> 6;
            ulong firstMask = ~0uL << (pos & 63);
            ulong lastMask = ~0uL >> ((64 - (end & 63)) & 63);
            if (idx == endIdx) return (ptr[idx] & firstMask & lastMask) == 0uL;
            if ((ptr[idx] & firstMask) != 0uL) return false;
            for (int i = idx + 1; i < endIdx; i++)
                if (ptr[i] != 0uL) return false;
            return (ptr[endIdx] & lastMask) == 0uL;
        }

        internal static bool TestAnyCore(ulong* ptr, int pos, int numBits) => !TestNoneCore(ptr, pos, numBits);

        internal static bool TestAllCore(ulong* ptr, int pos, int numBits)
        {
            if (numBits <= 0) return true;
            int end = pos + numBits;
            int idx = pos >> 6;
            int endIdx = (end - 1) >> 6;
            ulong firstMask = ~0uL << (pos & 63);
            ulong lastMask = ~0uL >> ((64 - (end & 63)) & 63);
            if (idx == endIdx)
            {
                ulong m = firstMask & lastMask;
                return (ptr[idx] & m) == m;
            }
            if ((ptr[idx] & firstMask) != firstMask) return false;
            for (int i = idx + 1; i < endIdx; i++)
                if (ptr[i] != ~0uL) return false;
            return (ptr[endIdx] & lastMask) == lastMask;
        }

        public bool TestNone(int pos, int numBits = 1) => TestNoneCore(Ptr, pos, numBits);
        public bool TestAny(int pos, int numBits = 1) => TestAnyCore(Ptr, pos, numBits);
        public bool TestAll(int pos, int numBits = 1) => TestAllCore(Ptr, pos, numBits);

        internal static int FindCore(ulong* ptr, int pos, int count, int numBits)
        {
            if (numBits <= 0) return pos;
            if (count < numBits) return -1;
            int end = pos + count;
            int runStart = pos;
            int runLen = 0;
            int cur = pos;

            while (cur < end)
            {
                int wordIdx = cur >> 6;
                int bitOffset = cur & 63;
                int bitsInWord = Math.Min(64 - bitOffset, end - cur);
                ulong word = ptr[wordIdx] >> bitOffset;

                if (bitsInWord == 64 && word == 0uL)
                {
                    if (runLen == 0) runStart = cur;
                    runLen += 64;
                    if (runLen >= numBits) return runStart;
                    cur += 64;
                    continue;
                }
                if (bitsInWord == 64 && word == ~0uL)
                {
                    runLen = 0;
                    cur += 64;
                    continue;
                }

                // Scan within partial/mixed word
                int rem = bitsInWord;
                while (rem > 0)
                {
                    if ((word & 1uL) == 0uL)
                    {
                        int zeros = word == 0uL ? rem : Math.Min(rem, BitMath.TrailingZeroCount(word));
                        if (runLen == 0) runStart = cur;
                        runLen += zeros;
                        if (runLen >= numBits) return runStart;
                        cur += zeros;
                        rem -= zeros;
                        word = zeros >= 64 ? 0uL : (word >> zeros);
                    }
                    else
                    {
                        ulong inv = ~word;
                        int ones = inv == 0uL ? rem : Math.Min(rem, BitMath.TrailingZeroCount(inv));
                        runLen = 0;
                        cur += ones;
                        rem -= ones;
                        word = ones >= 64 ? 0uL : (word >> ones);
                    }
                }
            }
            return -1;
        }

        public int Find(int pos, int numBits) => FindCore(Ptr, pos, Length - pos, numBits);
        public int Find(int pos, int count, int numBits) => FindCore(Ptr, pos, count, numBits);

        public void Copy(int dstPos, int srcPos, int numBits) => Copy(dstPos, ref this, srcPos, numBits);

        public void Copy(int dstPos, ref UnsafeBitArray srcBitArray, int srcPos, int numBits)
        {
            if (numBits <= 0) return;
            // Handle overlapping self-copy safely by direction
            if (Ptr == srcBitArray.Ptr && dstPos > srcPos && dstPos < srcPos + numBits)
            {
                int rem = numBits;
                while (rem > 0)
                {
                    int chunk = Math.Min(rem, 64);
                    rem -= chunk;
                    ulong bits = srcBitArray.GetBits(srcPos + rem, chunk);
                    SetBits(dstPos + rem, bits, chunk);
                }
            }
            else
            {
                int copied = 0;
                while (copied < numBits)
                {
                    int chunk = Math.Min(numBits - copied, 64);
                    ulong bits = srcBitArray.GetBits(srcPos + copied, chunk);
                    SetBits(dstPos + copied, bits, chunk);
                    copied += chunk;
                }
            }
        }

        public ReadOnly AsReadOnly() => new ReadOnly(Ptr, Length);

        public void Dispose()
        {
            if (Ptr != null && Allocator.IsValid)
                AllocatorManager.Free(Allocator, Ptr, (Capacity + 63) >> 6);
            Ptr = null;
            Length = 0;
            Capacity = 0;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (Ptr != null && Allocator.IsValid)
            {
                var handle = new UnsafeDisposeJob { Ptr = Ptr, Allocator = Allocator }.Schedule(inputDeps);
                Ptr = null;
                Length = 0;
                Capacity = 0;
                return handle;
            }
            Ptr = null;
            Length = 0;
            Capacity = 0;
            return inputDeps;
        }

        public readonly struct ReadOnly
        {
            [NativeDisableUnsafePtrRestriction]
            public readonly ulong* Ptr;
            public readonly int Length;

            internal ReadOnly(ulong* ptr, int length) { Ptr = ptr; Length = length; }
            public bool IsCreated => Ptr != null;
            public bool IsEmpty => !IsCreated || Length == 0;
            public readonly ulong GetBits(int pos, int numBits = 1) => GetBitsCore(Ptr, pos, numBits);
            public readonly bool IsSet(int pos) => (Ptr[pos >> 6] & (1uL << (pos & 63))) != 0uL;
            public readonly int CountBits(int pos, int numBits = 1) => CountBitsCore(Ptr, pos, numBits);
            public readonly bool TestNone(int pos, int numBits = 1) => TestNoneCore(Ptr, pos, numBits);
            public readonly bool TestAny(int pos, int numBits = 1) => TestAnyCore(Ptr, pos, numBits);
            public readonly bool TestAll(int pos, int numBits = 1) => TestAllCore(Ptr, pos, numBits);
            public readonly int Find(int pos, int numBits) => FindCore(Ptr, pos, Length - pos, numBits);
            public readonly int Find(int pos, int count, int numBits) => FindCore(Ptr, pos, count, numBits);
        }
    }

    public static unsafe class NativeBitArrayUnsafeUtility
    {
        public static NativeBitArray ConvertExistingDataToNativeBitArray(void* ptr, int sizeInBytes, AllocatorManager.AllocatorHandle allocator)
        {
            var raw = new UnsafeBitArray(ptr, sizeInBytes, allocator);
            return new NativeBitArray(raw, isExisting: true);
        }
    }
}

namespace Unity.Collections
{
    [NativeContainer]
    public unsafe struct NativeBitArray : INativeDisposable
    {
        public const int MaxCapacity = 2147483584;

        internal UnsafeBitArray m_BitArray;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeBitArray(int numBits, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
        {
            m_BitArray = new UnsafeBitArray(numBits, allocator, options);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        internal NativeBitArray(UnsafeBitArray raw, bool isExisting)
        {
            m_BitArray = raw;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = isExisting ? AtomicSafetyHandle.GetTempUnsafePtrSliceHandle() : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_BitArray.IsCreated;
        public bool IsEmpty { get { if (!IsCreated) return true; CheckRead(); return m_BitArray.IsEmpty; } }
        public int Length { get { if (!IsCreated) return 0; CheckRead(); return m_BitArray.Length; } }
        public int Capacity { get { if (!IsCreated) return 0; CheckRead(); return m_BitArray.Capacity; } }

        public void SetCapacity(int capacityInBits) { CheckWrite(); m_BitArray.SetCapacity(capacityInBits); }
        public void Resize(int numBits, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory) { CheckWrite(); m_BitArray.Resize(numBits, options); }
        public void TrimExcess() { CheckWrite(); m_BitArray.TrimExcess(); }
        public void Clear() { CheckWrite(); m_BitArray.Clear(); }
        public void Set(int pos, bool value) { CheckWrite(); m_BitArray.Set(pos, value); }
        public void SetBits(int pos, bool value, int numBits) { CheckWrite(); m_BitArray.SetBits(pos, value, numBits); }
        public void SetBits(int pos, ulong value, int numBits = 1) { CheckWrite(); m_BitArray.SetBits(pos, value, numBits); }
        public ulong GetBits(int pos, int numBits = 1) { CheckRead(); return m_BitArray.GetBits(pos, numBits); }
        public bool IsSet(int pos) { CheckRead(); return m_BitArray.IsSet(pos); }
        public int CountBits(int pos, int numBits = 1) { CheckRead(); return m_BitArray.CountBits(pos, numBits); }
        public bool TestNone(int pos, int numBits = 1) { CheckRead(); return m_BitArray.TestNone(pos, numBits); }
        public bool TestAny(int pos, int numBits = 1) { CheckRead(); return m_BitArray.TestAny(pos, numBits); }
        public bool TestAll(int pos, int numBits = 1) { CheckRead(); return m_BitArray.TestAll(pos, numBits); }
        public int Find(int pos, int numBits) { CheckRead(); return m_BitArray.Find(pos, numBits); }
        public int Find(int pos, int count, int numBits) { CheckRead(); return m_BitArray.Find(pos, count, numBits); }
        public void Copy(int dstPos, int srcPos, int numBits) { CheckWrite(); m_BitArray.Copy(dstPos, srcPos, numBits); }
        public void Copy(int dstPos, ref NativeBitArray srcBitArray, int srcPos, int numBits)
        {
            CheckWrite();
            srcBitArray.CheckRead();
            m_BitArray.Copy(dstPos, ref srcBitArray.m_BitArray, srcPos, numBits);
        }

        public NativeArray<T> AsNativeArray<T>() where T : unmanaged
        {
            CheckRead();
            int bytes = (m_BitArray.Length + 7) >> 3;
            int count = bytes / sizeof(T);
            var arr = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<T>(m_BitArray.Ptr, count, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref arr, m_Safety);
#endif
            return arr;
        }

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_BitArray.AsReadOnly(), m_Safety);
#else
            return new ReadOnly(m_BitArray.AsReadOnly());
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
            m_BitArray.Dispose();
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (!IsCreated) return inputDeps;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var safety = m_Safety;
            m_Safety = default;
            var handle = m_BitArray.Ptr != null && m_BitArray.Allocator.IsValid
                ? new UnsafeDisposeJob { Ptr = m_BitArray.Ptr, Allocator = m_BitArray.Allocator, Safety = safety }.Schedule(inputDeps)
                : inputDeps;
            if (m_BitArray.Ptr == null || !m_BitArray.Allocator.IsValid)
            {
                if (!AtomicSafetyHandle.IsDefaultValue(in safety) && !AtomicSafetyHandle.IsTempMemoryHandle(safety))
                    AtomicSafetyHandle.Release(safety);
            }
#else
            var handle = m_BitArray.Dispose(inputDeps);
#endif
            m_BitArray.Ptr = null;
            m_BitArray.Length = 0;
            m_BitArray.Capacity = 0;
            return handle;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public readonly struct ReadOnly
        {
            private readonly UnsafeBitArray.ReadOnly m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal ReadOnly(UnsafeBitArray.ReadOnly inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ReadOnly(UnsafeBitArray.ReadOnly inner) { m_Inner = inner; }
#endif
            public bool IsCreated => m_Inner.IsCreated;
            public bool IsEmpty { get { CheckRead(); return m_Inner.IsEmpty; } }
            public int Length { get { CheckRead(); return m_Inner.Length; } }
            public readonly ulong GetBits(int pos, int numBits = 1) { CheckRead(); return m_Inner.GetBits(pos, numBits); }
            public readonly bool IsSet(int pos) { CheckRead(); return m_Inner.IsSet(pos); }
            public readonly int CountBits(int pos, int numBits = 1) { CheckRead(); return m_Inner.CountBits(pos, numBits); }
            public readonly bool TestNone(int pos, int numBits = 1) { CheckRead(); return m_Inner.TestNone(pos, numBits); }
            public readonly bool TestAny(int pos, int numBits = 1) { CheckRead(); return m_Inner.TestAny(pos, numBits); }
            public readonly bool TestAll(int pos, int numBits = 1) { CheckRead(); return m_Inner.TestAll(pos, numBits); }
            public readonly int Find(int pos, int numBits) { CheckRead(); return m_Inner.Find(pos, numBits); }
            public readonly int Find(int pos, int count, int numBits) { CheckRead(); return m_Inner.Find(pos, count, numBits); }
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            private readonly void CheckRead()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            }
        }
    }
}
