using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Unity.Jobs;

namespace Unity.Collections.LowLevel.Unsafe
{
    internal unsafe struct UnsafeDisposeJob : IJob
    {
        [NativeDisableUnsafePtrRestriction]
        public void* Ptr;
        public AllocatorManager.AllocatorHandle Allocator;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        public AtomicSafetyHandle Safety;
#endif

        public void Execute()
        {
            if (Ptr != null)
                AllocatorManager.Free(Allocator, Ptr);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsDefaultValue(in Safety) && !AtomicSafetyHandle.IsTempMemoryHandle(Safety))
                AtomicSafetyHandle.Release(Safety);
#endif
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct UnsafeList<T> : INativeDisposable, INativeList<T>, IEnumerable<T> where T : unmanaged
    {
        public const int MaxCapacity = int.MaxValue;

        [NativeDisableUnsafePtrRestriction]
        public T* Ptr;
        public int m_length;
        public int m_capacity;
        public AllocatorManager.AllocatorHandle Allocator;

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_length;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
                if (value > m_capacity)
                    Resize(value);
                else
                    m_length = value;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_capacity;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => SetCapacity(value);
        }

        public bool IsEmpty
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => !IsCreated || m_length == 0;
        }

        public bool IsCreated
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Ptr != null;
        }

        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Ptr[index];
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Ptr[index] = value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T ElementAt(int index) => ref Ptr[index];

        public UnsafeList(T* ptr, int length)
        {
            Ptr = ptr;
            m_length = length;
            m_capacity = length;
            Allocator = AllocatorManager.None;
        }

        public UnsafeList(int initialCapacity, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            Ptr = null;
            m_length = 0;
            m_capacity = 0;
            Allocator = allocator;
            int cap = Math.Max(initialCapacity, 1);
            SetCapacity(cap);
            if (options == NativeArrayOptions.ClearMemory && Ptr != null)
                UnsafeUtility.MemClear(Ptr, (long)m_capacity * sizeof(T));
        }

        public static UnsafeList<T>* Create(int initialCapacity, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            UnsafeList<T>* listData = AllocatorManager.Allocate<UnsafeList<T>>(allocator, 1);
            *listData = new UnsafeList<T>(initialCapacity, allocator, options);
            return listData;
        }

        public static void Destroy(UnsafeList<T>* listData)
        {
            if (listData == null) return;
            var alloc = listData->Allocator;
            listData->Dispose();
            AllocatorManager.Free(alloc, listData, 1);
        }

        public void Dispose()
        {
            if (Ptr != null && Allocator.IsValid)
            {
                AllocatorManager.Free(Allocator, Ptr, m_capacity);
            }
            Ptr = null;
            m_length = 0;
            m_capacity = 0;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (Ptr != null && Allocator.IsValid)
            {
                var handle = new UnsafeDisposeJob { Ptr = Ptr, Allocator = Allocator }.Schedule(inputDeps);
                Ptr = null;
                m_length = 0;
                m_capacity = 0;
                return handle;
            }
            Ptr = null;
            m_length = 0;
            m_capacity = 0;
            return inputDeps;
        }

        public void Dispose<U>(ref U allocator) where U : unmanaged, AllocatorManager.IAllocator
        {
            if (Ptr != null)
            {
                var block = new AllocatorManager.Block
                {
                    Range = new AllocatorManager.Range { Allocator = allocator.Handle, Pointer = (IntPtr)Ptr, Items = 0 },
                    BytesPerItem = sizeof(T),
                    AllocatedItems = m_capacity,
                    Alignment = UnsafeUtility.AlignOf<T>(),
                };
                allocator.Try(ref block);
            }
            Ptr = null;
            m_length = 0;
            m_capacity = 0;
        }

        public void SetCapacity(int capacity)
        {
            if (capacity < m_length)
                throw new ArgumentOutOfRangeException(nameof(capacity), $"Capacity {capacity} cannot be smaller than Length {m_length}.");

            int newCap = Math.Max(capacity, 1);
            if (newCap == m_capacity && Ptr != null)
                return;

            int align = Math.Max(UnsafeUtility.AlignOf<T>(), 16);
            T* newPtr = (T*)AllocatorManager.Allocate(Allocator, sizeof(T), align, newCap);
            if (Ptr != null)
            {
                if (m_length > 0)
                    UnsafeUtility.MemCpy(newPtr, Ptr, (long)m_length * sizeof(T));
                if (Allocator.IsValid)
                    AllocatorManager.Free(Allocator, Ptr, m_capacity);
            }
            Ptr = newPtr;
            m_capacity = newCap;
        }

        public void TrimExcess()
        {
            if (m_capacity != m_length && m_length > 0)
                SetCapacity(m_length);
        }

        public void Resize(int length, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));
            int oldLength = m_length;
            if (length > m_capacity)
                SetCapacity(Math.Max(length, Math.Max(m_capacity * 2, 4)));
            m_length = length;
            if (options == NativeArrayOptions.ClearMemory && length > oldLength)
                UnsafeUtility.MemClear(Ptr + oldLength, (long)(length - oldLength) * sizeof(T));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => m_length = 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddNoResize(T value)
        {
            Ptr[m_length++] = value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in T value)
        {
            int idx = m_length;
            if (idx >= m_capacity)
                Grow(idx + 1);
            Ptr[idx] = value;
            m_length = idx + 1;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Grow(int minCapacity)
        {
            int newCap = m_capacity < 4 ? 4 : m_capacity * 2;
            if (newCap < minCapacity) newCap = minCapacity;
            SetCapacity(newCap);
        }

        public void AddRangeNoResize(void* ptr, int count)
        {
            if (count <= 0) return;
            CheckNoResizeHasEnoughCapacity(count);
            UnsafeUtility.MemCpy(Ptr + m_length, ptr, (long)count * sizeof(T));
            m_length += count;
        }

        public void AddRangeNoResize(UnsafeList<T> list) => AddRangeNoResize(list.Ptr, list.m_length);

        public void AddRange(void* ptr, int count)
        {
            if (count <= 0) return;
            if (m_length + count > m_capacity)
                Grow(m_length + count);
            UnsafeUtility.MemCpy(Ptr + m_length, ptr, (long)count * sizeof(T));
            m_length += count;
        }

        public void AddRange(UnsafeList<T> list)
        {
            int count = list.m_length;
            if (count <= 0) return;
            if (list.Ptr == Ptr)
            {
                int oldLen = m_length;
                if (oldLen + count > m_capacity)
                    Grow(oldLen + count);
                UnsafeUtility.MemCpy(Ptr + oldLen, Ptr, (long)count * sizeof(T));
                m_length = oldLen + count;
                return;
            }
            AddRange(list.Ptr, count);
        }

        public void AddReplicate(in T value, int count)
        {
            if (count <= 0) return;
            int idx = m_length;
            if (idx + count > m_capacity)
                Grow(idx + count);
            for (int i = 0; i < count; i++)
                Ptr[idx + i] = value;
            m_length = idx + count;
        }

        public void InsertRangeWithBeginEnd(int begin, int end)
        {
            int count = end - begin;
            if (count <= 0) return;
            if ((uint)begin > (uint)m_length)
                throw new ArgumentOutOfRangeException(nameof(begin));
            int oldLen = m_length;
            if (oldLen + count > m_capacity)
                Grow(oldLen + count);
            int tail = oldLen - begin;
            if (tail > 0)
                UnsafeUtility.MemMove(Ptr + end, Ptr + begin, (long)tail * sizeof(T));
            m_length = oldLen + count;
        }

        public void InsertRange(int index, int count) => InsertRangeWithBeginEnd(index, index + count);

        public void RemoveAt(int index) => RemoveRange(index, 1);

        public void RemoveAtSwapBack(int index)
        {
            CheckIndexInRange(index);
            int last = --m_length;
            if (index < last)
                Ptr[index] = Ptr[last];
        }

        public void RemoveRange(int index, int count)
        {
            if (count <= 0) return;
            if (index < 0 || index + count > m_length)
                throw new ArgumentOutOfRangeException(nameof(index));
            int tail = m_length - (index + count);
            if (tail > 0)
                UnsafeUtility.MemMove(Ptr + index, Ptr + index + count, (long)tail * sizeof(T));
            m_length -= count;
        }

        public void RemoveRangeSwapBack(int index, int count)
        {
            if (count <= 0) return;
            if (index < 0 || index + count > m_length)
                throw new ArgumentOutOfRangeException(nameof(index));
            int copyFrom = Math.Max(m_length - count, index + count);
            int copyCount = m_length - copyFrom;
            if (copyCount > 0)
                UnsafeUtility.MemCpy(Ptr + index, Ptr + copyFrom, (long)copyCount * sizeof(T));
            m_length -= count;
        }

        public void CopyFrom(in NativeArray<T> other)
        {
            Resize(other.Length);
            if (other.Length > 0)
                UnsafeUtility.MemCpy(Ptr, other.GetUnsafeReadOnlyPtr(), (long)other.Length * sizeof(T));
        }

        public void CopyFrom(in UnsafeList<T> other)
        {
            Resize(other.m_length);
            if (other.m_length > 0)
                UnsafeUtility.MemCpy(Ptr, other.Ptr, (long)other.m_length * sizeof(T));
        }

        public ReadOnly AsReadOnly() => new ReadOnly(Ptr, m_length);

        public ParallelReader AsParallelReader() => new ParallelReader(Ptr, m_length);

        public ParallelWriter AsParallelWriter()
            => new ParallelWriter((UnsafeList<T>*)UnsafeUtility.AddressOf(ref this));

        public Enumerator GetEnumerator() => new Enumerator(Ptr, m_length);

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckIndexInRange(int index)
        {
            if ((uint)index >= (uint)m_length)
                ThrowIndexOutOfRange(index, m_length);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowIndexOutOfRange(int index, int length)
            => throw new IndexOutOfRangeException($"Index {index} is out of range in UnsafeList of '{length}' Length.");

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckNoResizeHasEnoughCapacity(int count)
        {
            if (m_length + count > m_capacity)
                ThrowCapacityExceeded(count, m_length, m_capacity);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowCapacityExceeded(int count, int length, int capacity)
            => throw new InvalidOperationException($"UnsafeList capacity ({capacity}) exceeded by adding {count} to length {length}.");

        public struct Enumerator : IEnumerator<T>
        {
            private readonly T* m_Ptr;
            private readonly int m_Length;
            private int m_Index;

            internal Enumerator(T* ptr, int length)
            {
                m_Ptr = ptr;
                m_Length = length;
                m_Index = -1;
            }

            public T Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => m_Ptr[m_Index];
            }

            object IEnumerator.Current => Current;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool MoveNext() => ++m_Index < m_Length;

            public void Reset() => m_Index = -1;
            public void Dispose() { }
        }

        public readonly struct ReadOnly : IEnumerable<T>
        {
            [NativeDisableUnsafePtrRestriction]
            public readonly T* Ptr;
            public readonly int Length;

            internal ReadOnly(T* ptr, int length) { Ptr = ptr; Length = length; }

            public bool IsCreated => Ptr != null;
            public bool IsEmpty => !IsCreated || Length == 0;

            public Enumerator GetEnumerator() => new Enumerator(Ptr, Length);
            IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public readonly struct ParallelReader
        {
            [NativeDisableUnsafePtrRestriction]
            public readonly T* Ptr;
            public readonly int Length;

            internal ParallelReader(T* ptr, int length) { Ptr = ptr; Length = length; }
        }

        public struct ParallelWriter
        {
            [NativeDisableUnsafePtrRestriction]
            public UnsafeList<T>* ListData;

            public void* Ptr => ListData->Ptr;

            internal ParallelWriter(UnsafeList<T>* listData) { ListData = listData; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void AddNoResize(T value)
            {
                int idx = Interlocked.Increment(ref ListData->m_length) - 1;
                if (idx >= ListData->m_capacity)
                {
                    Interlocked.Decrement(ref ListData->m_length);
                    ThrowCapacityExceeded(1, idx, ListData->m_capacity);
                }
                ListData->Ptr[idx] = value;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void AddRangeNoResize(void* ptr, int count)
            {
                if (count <= 0) return;
                int idx = Interlocked.Add(ref ListData->m_length, count) - count;
                if (idx + count > ListData->m_capacity)
                {
                    Interlocked.Add(ref ListData->m_length, -count);
                    ThrowCapacityExceeded(count, idx, ListData->m_capacity);
                }
                UnsafeUtility.MemCpy(ListData->Ptr + idx, ptr, (long)count * sizeof(T));
            }

            public void AddRangeNoResize(UnsafeList<T> list) => AddRangeNoResize(list.Ptr, list.m_length);
        }
    }

    public static unsafe class UnsafeListExtensions
    {
        public static int IndexOf<T, U>(this UnsafeList<T> list, U value)
            where T : unmanaged, IEquatable<U>
        {
            for (int i = 0; i < list.m_length; i++)
                if (list.Ptr[i].Equals(value)) return i;
            return -1;
        }

        public static bool Contains<T, U>(this UnsafeList<T> list, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf(list, value) != -1;

        public static int IndexOf<T, U>(this UnsafeList<T>.ReadOnly list, U value)
            where T : unmanaged, IEquatable<U>
        {
            for (int i = 0; i < list.Length; i++)
                if (list.Ptr[i].Equals(value)) return i;
            return -1;
        }

        public static bool Contains<T, U>(this UnsafeList<T>.ReadOnly list, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf(list, value) != -1;

        public static int IndexOf<T, U>(this UnsafeList<T>.ParallelReader list, U value)
            where T : unmanaged, IEquatable<U>
        {
            for (int i = 0; i < list.Length; i++)
                if (list.Ptr[i].Equals(value)) return i;
            return -1;
        }

        public static bool Contains<T, U>(this UnsafeList<T>.ParallelReader list, U value)
            where T : unmanaged, IEquatable<U>
            => IndexOf(list, value) != -1;

        public static bool ArraysEqual<T>(this UnsafeList<T> container, in UnsafeList<T> other)
            where T : unmanaged, IEquatable<T>
        {
            if (container.m_length != other.m_length) return false;
            for (int i = 0; i < container.m_length; i++)
                if (!container.Ptr[i].Equals(other.Ptr[i])) return false;
            return true;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct UnsafePtrList<T> : INativeDisposable, IEnumerable<IntPtr> where T : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        public readonly T** Ptr;
        public readonly int m_length;
        public readonly int m_capacity;
        public readonly AllocatorManager.AllocatorHandle Allocator;

        private ref UnsafeList<IntPtr> ListData()
            => ref UnsafeUtility.AsRef<UnsafeList<IntPtr>>(UnsafeUtility.AddressOf(ref this));

        public int Length
        {
            get => m_length;
            set => ListData().Length = value;
        }

        public int Capacity
        {
            get => m_capacity;
            set => ListData().Capacity = value;
        }

        public bool IsEmpty => !IsCreated || m_length == 0;
        public bool IsCreated => Ptr != null;

        public T* this[int index]
        {
            get => Ptr[index];
            set => Ptr[index] = value;
        }

        public ref T* ElementAt(int index) => ref Ptr[index];

        public UnsafePtrList(T** ptr, int length)
        {
            Ptr = ptr;
            m_length = length;
            m_capacity = length;
            Allocator = AllocatorManager.None;
        }

        public UnsafePtrList(int initialCapacity, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            var raw = new UnsafeList<IntPtr>(initialCapacity, allocator, options);
            Ptr = (T**)raw.Ptr;
            m_length = raw.m_length;
            m_capacity = raw.m_capacity;
            Allocator = raw.Allocator;
        }

        public static UnsafePtrList<T>* Create(T** ptr, int length)
        {
            var list = AllocatorManager.Allocate<UnsafePtrList<T>>(AllocatorManager.Persistent, 1);
            *list = new UnsafePtrList<T>(ptr, length);
            return list;
        }

        public static UnsafePtrList<T>* Create(int initialCapacity, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory)
        {
            var list = AllocatorManager.Allocate<UnsafePtrList<T>>(allocator, 1);
            *list = new UnsafePtrList<T>(initialCapacity, allocator, options);
            return list;
        }

        public static void Destroy(UnsafePtrList<T>* listData)
        {
            if (listData == null) return;
            var alloc = listData->Allocator;
            listData->Dispose();
            AllocatorManager.Free(alloc.IsValid ? alloc : AllocatorManager.Persistent, listData, 1);
        }

        public void Dispose() => ListData().Dispose();
        public JobHandle Dispose(JobHandle inputDeps) => ListData().Dispose(inputDeps);
        public void Clear() => ListData().Clear();
        public void Resize(int length, NativeArrayOptions options = NativeArrayOptions.UninitializedMemory) => ListData().Resize(length, options);
        public void SetCapacity(int capacity) => ListData().SetCapacity(capacity);
        public void TrimExcess() => ListData().TrimExcess();

        public int IndexOf(void* ptr)
        {
            for (int i = 0; i < m_length; i++)
                if (Ptr[i] == ptr) return i;
            return -1;
        }

        public bool Contains(void* ptr) => IndexOf(ptr) != -1;

        public void AddNoResize(void* value) => ListData().AddNoResize((IntPtr)value);
        public void AddRangeNoResize(void** ptr, int count) => ListData().AddRangeNoResize(ptr, count);
        public void AddRangeNoResize(UnsafePtrList<T> list) => ListData().AddRangeNoResize(list.Ptr, list.m_length);
        public void Add(in IntPtr value) => ListData().Add(in value);
        public void Add(void* value) { IntPtr p = (IntPtr)value; ListData().Add(in p); }
        public void AddRange(void* ptr, int length) => ListData().AddRange(ptr, length);
        public void AddRange(UnsafePtrList<T> list) => ListData().AddRange(list.Ptr, list.m_length);
        public void InsertRangeWithBeginEnd(int begin, int end) => ListData().InsertRangeWithBeginEnd(begin, end);
        public void RemoveAtSwapBack(int index) => ListData().RemoveAtSwapBack(index);
        public void RemoveRangeSwapBack(int index, int count) => ListData().RemoveRangeSwapBack(index, count);
        public void RemoveAt(int index) => ListData().RemoveAt(index);
        public void RemoveRange(int index, int count) => ListData().RemoveRange(index, count);

        public ReadOnly AsReadOnly() => new ReadOnly(Ptr, m_length);
        public ParallelReader AsParallelReader() => new ParallelReader(Ptr, m_length);
        public ParallelWriter AsParallelWriter()
            => new ParallelWriter(Ptr, (UnsafeList<IntPtr>*)UnsafeUtility.AddressOf(ref this));

        IEnumerator<IntPtr> IEnumerable<IntPtr>.GetEnumerator() => ListData().GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => ListData().GetEnumerator();

        public readonly struct ReadOnly
        {
            [NativeDisableUnsafePtrRestriction]
            public readonly T** Ptr;
            public readonly int Length;
            internal ReadOnly(T** ptr, int length) { Ptr = ptr; Length = length; }
            public bool IsCreated => Ptr != null;
            public bool IsEmpty => !IsCreated || Length == 0;
            public int IndexOf(void* ptr) { for (int i = 0; i < Length; i++) if (Ptr[i] == ptr) return i; return -1; }
            public bool Contains(void* ptr) => IndexOf(ptr) != -1;
        }

        public readonly struct ParallelReader
        {
            [NativeDisableUnsafePtrRestriction]
            public readonly T** Ptr;
            public readonly int Length;
            internal ParallelReader(T** ptr, int length) { Ptr = ptr; Length = length; }
            public int IndexOf(void* ptr) { for (int i = 0; i < Length; i++) if (Ptr[i] == ptr) return i; return -1; }
            public bool Contains(void* ptr) => IndexOf(ptr) != -1;
        }

        public struct ParallelWriter
        {
            [NativeDisableUnsafePtrRestriction]
            public readonly T** Ptr;
            [NativeDisableUnsafePtrRestriction]
            public UnsafeList<IntPtr>* ListData;

            internal ParallelWriter(T** ptr, UnsafeList<IntPtr>* listData) { Ptr = ptr; ListData = listData; }

            public void AddNoResize(T* value) => ListData->AsParallelWriter().AddNoResize((IntPtr)value);
            public void AddRangeNoResize(T** ptr, int count) => ListData->AsParallelWriter().AddRangeNoResize(ptr, count);
            public void AddRangeNoResize(UnsafePtrList<T> list) => ListData->AsParallelWriter().AddRangeNoResize(list.Ptr, list.m_length);
        }
    }
}
