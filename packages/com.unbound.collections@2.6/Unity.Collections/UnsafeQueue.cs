using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections
{
    internal unsafe struct QueueBlockHeader
    {
        public QueueBlockHeader* Next;
        public int NumItems;
    }

    internal unsafe struct QueueData<T> where T : unmanaged
    {
        public QueueBlockHeader* FirstBlock;
        public QueueBlockHeader* LastBlock;
        public QueueBlockHeader* FreeBlocks;
        public int FirstItemIndex;
        public int Count;
        public int ItemsPerBlock;
        public int BlockByteSize;
        public int SpinLock;
        public AllocatorManager.AllocatorHandle Allocator;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T* GetBlockItems(QueueBlockHeader* block)
            => (T*)((byte*)block + CollectionHelper.Align(sizeof(QueueBlockHeader), UnsafeUtility.AlignOf<T>()));

        public QueueBlockHeader* AllocBlock()
        {
            QueueBlockHeader* blk = FreeBlocks;
            if (blk != null)
            {
                FreeBlocks = blk->Next;
                blk->Next = null;
                blk->NumItems = 0;
                return blk;
            }
            int align = Math.Max(16, UnsafeUtility.AlignOf<T>());
            blk = (QueueBlockHeader*)AllocatorManager.Allocate(Allocator, BlockByteSize, align, 1);
            blk->Next = null;
            blk->NumItems = 0;
            return blk;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void EnqueueFast(T value)
        {
            QueueBlockHeader* tail = LastBlock;
            if (tail == null || tail->NumItems >= ItemsPerBlock)
            {
                QueueBlockHeader* blk = AllocBlock();
                if (tail == null)
                {
                    FirstBlock = blk;
                    LastBlock = blk;
                    FirstItemIndex = 0;
                }
                else
                {
                    tail->Next = blk;
                    LastBlock = blk;
                }
                tail = blk;
            }
            GetBlockItems(tail)[tail->NumItems++] = value;
            Count++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryDequeueFast(out T item)
        {
            QueueBlockHeader* head = FirstBlock;
            if (head == null || Count == 0)
            {
                item = default;
                return false;
            }

            item = GetBlockItems(head)[FirstItemIndex++];
            Count--;
            if (FirstItemIndex >= head->NumItems)
            {
                FirstBlock = head->Next;
                if (FirstBlock == null)
                    LastBlock = null;
                head->Next = FreeBlocks;
                FreeBlocks = head;
                FirstItemIndex = 0;
            }
            return true;
        }

        public void ClearFast()
        {
            QueueBlockHeader* cur = FirstBlock;
            while (cur != null)
            {
                QueueBlockHeader* next = cur->Next;
                cur->Next = FreeBlocks;
                cur->NumItems = 0;
                FreeBlocks = cur;
                cur = next;
            }
            FirstBlock = null;
            LastBlock = null;
            FirstItemIndex = 0;
            Count = 0;
        }

        public void FreeAllBlocks()
        {
            int align = Math.Max(16, UnsafeUtility.AlignOf<T>());
            QueueBlockHeader* cur = FirstBlock;
            while (cur != null)
            {
                QueueBlockHeader* next = cur->Next;
                AllocatorManager.Free(Allocator, cur, BlockByteSize, align, 1);
                cur = next;
            }
            cur = FreeBlocks;
            while (cur != null)
            {
                QueueBlockHeader* next = cur->Next;
                AllocatorManager.Free(Allocator, cur, BlockByteSize, align, 1);
                cur = next;
            }
            FirstBlock = null;
            LastBlock = null;
            FreeBlocks = null;
            Count = 0;
        }

        public static QueueData<T>* Create(AllocatorManager.AllocatorHandle allocator)
        {
            var data = AllocatorManager.Allocate<QueueData<T>>(allocator, 1);
            int headerSize = CollectionHelper.Align(sizeof(QueueBlockHeader), UnsafeUtility.AlignOf<T>());
            int itemsPerBlock = Math.Max(16, (16384 - headerSize) / sizeof(T));
            data->FirstBlock = null;
            data->LastBlock = null;
            data->FreeBlocks = null;
            data->FirstItemIndex = 0;
            data->Count = 0;
            data->ItemsPerBlock = itemsPerBlock;
            data->BlockByteSize = headerSize + itemsPerBlock * sizeof(T);
            data->SpinLock = 0;
            data->Allocator = allocator;
            return data;
        }

        public static void Destroy(QueueData<T>* data)
        {
            if (data == null) return;
            var alloc = data->Allocator;
            data->FreeAllBlocks();
            AllocatorManager.Free(alloc, data, 1);
        }
    }

    internal unsafe struct QueueDisposeJob<T> : IJob where T : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        public QueueData<T>* Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        public AtomicSafetyHandle Safety;
#endif

        public void Execute()
        {
            if (Data != null)
                QueueData<T>.Destroy(Data);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsDefaultValue(in Safety) && !AtomicSafetyHandle.IsTempMemoryHandle(Safety))
                AtomicSafetyHandle.Release(Safety);
#endif
        }
    }

    public unsafe struct UnsafeQueue<T> : INativeDisposable where T : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        internal QueueData<T>* m_Data;

        public UnsafeQueue(AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = QueueData<T>.Create(allocator);
        }

        public bool IsCreated => m_Data != null;

        public int Count => m_Data != null ? m_Data->Count : 0;

        public readonly bool IsEmpty() => m_Data == null || m_Data->Count == 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Enqueue(T value) => m_Data->EnqueueFast(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dequeue()
        {
            if (!TryDequeue(out T item))
                throw new InvalidOperationException("Trying to dequeue from an empty UnsafeQueue.");
            return item;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryDequeue(out T item) => m_Data->TryDequeueFast(out item);

        public T Peek()
        {
            if (m_Data == null || m_Data->FirstBlock == null || m_Data->Count == 0)
                throw new InvalidOperationException("Trying to peek from an empty UnsafeQueue.");
            return m_Data->GetBlockItems(m_Data->FirstBlock)[m_Data->FirstItemIndex];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => m_Data->ClearFast();

        public NativeArray<T> ToArray(AllocatorManager.AllocatorHandle allocator)
        {
            int count = Count;
            var arr = CollectionHelper.CreateNativeArray<T>(count, allocator, NativeArrayOptions.UninitializedMemory);
            if (count == 0) return arr;
            T* dst = (T*)arr.GetUnsafePtr();
            int written = 0;
            QueueBlockHeader* blk = m_Data->FirstBlock;
            int startIdx = m_Data->FirstItemIndex;
            while (blk != null)
            {
                int avail = blk->NumItems - startIdx;
                if (avail > 0)
                {
                    UnsafeUtility.MemCpy(dst + written, m_Data->GetBlockItems(blk) + startIdx, (long)avail * sizeof(T));
                    written += avail;
                }
                blk = blk->Next;
                startIdx = 0;
            }
            return arr;
        }

        public ReadOnly AsReadOnly() => new ReadOnly(m_Data);

        public ParallelWriter AsParallelWriter() => new ParallelWriter(m_Data);

        public void Dispose()
        {
            if (m_Data == null) return;
            QueueData<T>.Destroy(m_Data);
            m_Data = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_Data == null) return inputDeps;
            var handle = new QueueDisposeJob<T> { Data = m_Data }.Schedule(inputDeps);
            m_Data = null;
            return handle;
        }

        public struct Enumerator : IEnumerator<T>
        {
            private readonly QueueData<T>* m_Data;
            private QueueBlockHeader* m_Block;
            private int m_Index;
            private T m_Value;

            internal Enumerator(QueueData<T>* data)
            {
                m_Data = data;
                m_Block = data != null ? data->FirstBlock : null;
                m_Index = data != null ? data->FirstItemIndex - 1 : -1;
                m_Value = default;
            }

            public T Current => m_Value;
            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                if (m_Block == null) return false;
                m_Index++;
                while (m_Block != null && m_Index >= m_Block->NumItems)
                {
                    m_Block = m_Block->Next;
                    m_Index = 0;
                }
                if (m_Block == null) return false;
                m_Value = m_Data->GetBlockItems(m_Block)[m_Index];
                return true;
            }

            public void Reset()
            {
                m_Block = m_Data != null ? m_Data->FirstBlock : null;
                m_Index = m_Data != null ? m_Data->FirstItemIndex - 1 : -1;
            }

            public void Dispose() { }
        }

        public readonly struct ReadOnly : IEnumerable<T>
        {
            [NativeDisableUnsafePtrRestriction]
            private readonly QueueData<T>* m_Data;

            internal ReadOnly(QueueData<T>* data) { m_Data = data; }

            public bool IsCreated => m_Data != null;
            public int Count => m_Data != null ? m_Data->Count : 0;
            public readonly bool IsEmpty() => m_Data == null || m_Data->Count == 0;

            public T this[int index]
            {
                get
                {
                    if ((uint)index >= (uint)Count)
                        throw new IndexOutOfRangeException();
                    int remaining = index;
                    QueueBlockHeader* blk = m_Data->FirstBlock;
                    int startIdx = m_Data->FirstItemIndex;
                    while (blk != null)
                    {
                        int avail = blk->NumItems - startIdx;
                        if (remaining < avail)
                            return m_Data->GetBlockItems(blk)[startIdx + remaining];
                        remaining -= avail;
                        blk = blk->Next;
                        startIdx = 0;
                    }
                    throw new IndexOutOfRangeException();
                }
            }

            public readonly Enumerator GetEnumerator() => new Enumerator(m_Data);
            IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public struct ParallelWriter
        {
            [NativeDisableUnsafePtrRestriction]
            internal QueueData<T>* m_Data;

            internal ParallelWriter(QueueData<T>* data) { m_Data = data; }

            public void Enqueue(T value)
            {
                while (Interlocked.Exchange(ref m_Data->SpinLock, 1) != 0)
                    Thread.SpinWait(1);
                try
                {
                    m_Data->EnqueueFast(value);
                }
                finally
                {
                    Volatile.Write(ref m_Data->SpinLock, 0);
                }
            }

            public void Enqueue(T value, int threadIndexOverride) => Enqueue(value);
        }
    }
}

namespace Unity.Collections.LowLevel.Unsafe
{
    public unsafe struct UnsafeRingQueue<T> : INativeDisposable where T : unmanaged
    {
        public const int MaxCapacity = int.MaxValue;

        [NativeDisableUnsafePtrRestriction]
        public T* Ptr;
        public AllocatorManager.AllocatorHandle Allocator;
        internal int m_Capacity;
        internal int m_Filled;
        internal int m_Write;
        internal int m_Read;

        public bool IsCreated => Ptr != null;
        public bool IsEmpty => m_Filled == 0;
        public int Length => m_Filled;
        public int Capacity => m_Capacity;

        public UnsafeRingQueue(T* ptr, int capacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            Ptr = ptr;
            Allocator = AllocatorManager.None;
            m_Capacity = capacity;
            m_Filled = 0;
            m_Write = 0;
            m_Read = 0;
        }

        public UnsafeRingQueue(int capacity, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            Allocator = allocator;
            m_Capacity = capacity;
            m_Filled = 0;
            m_Write = 0;
            m_Read = 0;
            Ptr = AllocatorManager.Allocate<T>(allocator, Math.Max(capacity, 1));
            if (options == NativeArrayOptions.ClearMemory && capacity > 0)
                UnsafeUtility.MemClear(Ptr, (long)capacity * sizeof(T));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryEnqueue(T value)
        {
            if (m_Filled == m_Capacity) return false;
            Ptr[m_Write] = value;
            int next = m_Write + 1;
            m_Write = next == m_Capacity ? 0 : next;
            m_Filled++;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Enqueue(T value)
        {
            if (!TryEnqueue(value))
                throw new InvalidOperationException("Trying to enqueue into a full UnsafeRingQueue.");
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryDequeue(out T item)
        {
            if (m_Filled == 0)
            {
                item = default;
                return false;
            }
            item = Ptr[m_Read];
            int next = m_Read + 1;
            m_Read = next == m_Capacity ? 0 : next;
            m_Filled--;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dequeue()
        {
            if (!TryDequeue(out T item))
                throw new InvalidOperationException("Trying to dequeue from an empty UnsafeRingQueue.");
            return item;
        }

        public void Dispose()
        {
            if (Ptr != null && Allocator.IsValid)
                AllocatorManager.Free(Allocator, Ptr, Math.Max(m_Capacity, 1));
            Ptr = null;
            m_Capacity = 0;
            m_Filled = 0;
            m_Read = 0;
            m_Write = 0;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (Ptr != null && Allocator.IsValid)
            {
                var handle = new UnsafeDisposeJob { Ptr = Ptr, Allocator = Allocator }.Schedule(inputDeps);
                Ptr = null;
                m_Capacity = 0;
                m_Filled = 0;
                m_Read = 0;
                m_Write = 0;
                return handle;
            }
            Ptr = null;
            m_Capacity = 0;
            m_Filled = 0;
            m_Read = 0;
            m_Write = 0;
            return inputDeps;
        }
    }
}
