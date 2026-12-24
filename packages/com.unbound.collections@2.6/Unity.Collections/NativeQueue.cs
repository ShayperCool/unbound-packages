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
    public unsafe struct NativeQueue<T> : INativeDisposable where T : unmanaged
    {
        private UnsafeQueue<T> m_Queue;

#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeQueue(AllocatorManager.AllocatorHandle allocator)
        {
            m_Queue = new UnsafeQueue<T>(allocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_Queue.IsCreated;

        public int Count
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                CheckRead();
                return m_Queue.Count;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly bool IsEmpty()
        {
            CheckRead();
            return m_Queue.IsEmpty();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Enqueue(T value)
        {
            CheckWrite();
            m_Queue.Enqueue(value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dequeue()
        {
            CheckWrite();
            return m_Queue.Dequeue();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryDequeue(out T item)
        {
            CheckWrite();
            return m_Queue.TryDequeue(out item);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Peek()
        {
            CheckRead();
            return m_Queue.Peek();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear()
        {
            CheckWrite();
            m_Queue.Clear();
        }

        public NativeArray<T> ToArray(AllocatorManager.AllocatorHandle allocator)
        {
            CheckRead();
            return m_Queue.ToArray(allocator);
        }

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_Queue.AsReadOnly(), m_Safety);
#else
            return new ReadOnly(m_Queue.AsReadOnly());
#endif
        }

        public ParallelWriter AsParallelWriter()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ParallelWriter(m_Queue.AsParallelWriter(), m_Safety);
#else
            return new ParallelWriter(m_Queue.AsParallelWriter());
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
            m_Queue.Dispose();
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (!IsCreated) return inputDeps;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var safety = m_Safety;
            m_Safety = default;
            var handle = new QueueDisposeJob<T> { Data = m_Queue.m_Data, Safety = safety }.Schedule(inputDeps);
#else
            var handle = new QueueDisposeJob<T> { Data = m_Queue.m_Data }.Schedule(inputDeps);
#endif
            m_Queue.m_Data = null;
            return handle;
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
            private UnsafeQueue<T>.Enumerator m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal Enumerator(UnsafeQueue<T>.Enumerator inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal Enumerator(UnsafeQueue<T>.Enumerator inner) { m_Inner = inner; }
#endif
            public T Current => m_Inner.Current;
            object IEnumerator.Current => Current;
            public bool MoveNext()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
                return m_Inner.MoveNext();
            }
            public void Reset() => m_Inner.Reset();
            public void Dispose() => m_Inner.Dispose();
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public readonly struct ReadOnly : IEnumerable<T>
        {
            private readonly UnsafeQueue<T>.ReadOnly m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            private readonly AtomicSafetyHandle m_Safety;
            internal ReadOnly(UnsafeQueue<T>.ReadOnly inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ReadOnly(UnsafeQueue<T>.ReadOnly inner) { m_Inner = inner; }
#endif
            public bool IsCreated => m_Inner.IsCreated;
            public int Count { get { CheckRead(); return m_Inner.Count; } }
            public readonly bool IsEmpty() { CheckRead(); return m_Inner.IsEmpty(); }
            public T this[int index] { get { CheckRead(); return m_Inner[index]; } }
            public readonly Enumerator GetEnumerator()
            {
                CheckRead();
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                return new Enumerator(m_Inner.GetEnumerator(), m_Safety);
#else
                return new Enumerator(m_Inner.GetEnumerator());
#endif
            }
            IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            private readonly void CheckRead()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            }
        }

        [NativeContainer]
        [NativeContainerIsAtomicWriteOnly]
        public struct ParallelWriter
        {
            private UnsafeQueue<T>.ParallelWriter m_Inner;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            internal AtomicSafetyHandle m_Safety;
            internal ParallelWriter(UnsafeQueue<T>.ParallelWriter inner, AtomicSafetyHandle safety) { m_Inner = inner; m_Safety = safety; }
#else
            internal ParallelWriter(UnsafeQueue<T>.ParallelWriter inner) { m_Inner = inner; }
#endif
            public void Enqueue(T value)
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
                m_Inner.Enqueue(value);
            }
            public void Enqueue(T value, int threadIndexOverride)
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
                m_Inner.Enqueue(value, threadIndexOverride);
            }
        }
    }

    internal unsafe struct NativeRingQueueDisposeJob<T> : IJob where T : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        public UnsafeRingQueue<T>* Data;
        public AllocatorManager.AllocatorHandle Allocator;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        public AtomicSafetyHandle Safety;
#endif

        public void Execute()
        {
            if (Data != null)
            {
                Data->Dispose();
                AllocatorManager.Free(Allocator, Data, 1);
            }
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsDefaultValue(in Safety) && !AtomicSafetyHandle.IsTempMemoryHandle(Safety))
                AtomicSafetyHandle.Release(Safety);
#endif
        }
    }

    [NativeContainer]
    public unsafe struct NativeRingQueue<T> : INativeDisposable where T : unmanaged
    {
        public const int MaxCapacity = int.MaxValue;

        [NativeDisableUnsafePtrRestriction]
        private UnsafeRingQueue<T>* m_RingQueue;

#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeRingQueue(int capacity, AllocatorManager.AllocatorHandle allocator, NativeArrayOptions options = NativeArrayOptions.ClearMemory)
        {
            m_RingQueue = AllocatorManager.Allocate<UnsafeRingQueue<T>>(allocator, 1);
            *m_RingQueue = new UnsafeRingQueue<T>(capacity, allocator, options);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_RingQueue != null && m_RingQueue->IsCreated;
        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { if (!IsCreated) return true; CheckRead(); return m_RingQueue->IsEmpty; } }
        public int Length { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { if (!IsCreated) return 0; CheckRead(); return m_RingQueue->Length; } }
        public int Capacity { [MethodImpl(MethodImplOptions.AggressiveInlining)] get { if (!IsCreated) return 0; CheckRead(); return m_RingQueue->Capacity; } }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryEnqueue(T value)
        {
            CheckWrite();
            return m_RingQueue->TryEnqueue(value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Enqueue(T value)
        {
            CheckWrite();
            m_RingQueue->Enqueue(value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryDequeue(out T item)
        {
            CheckWrite();
            return m_RingQueue->TryDequeue(out item);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Dequeue()
        {
            CheckWrite();
            return m_RingQueue->Dequeue();
        }

        public void Dispose()
        {
            if (m_RingQueue == null) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            var alloc = m_RingQueue->Allocator;
            m_RingQueue->Dispose();
            AllocatorManager.Free(alloc, m_RingQueue, 1);
            m_RingQueue = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_RingQueue == null) return inputDeps;
            var alloc = m_RingQueue->Allocator;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var safety = m_Safety;
            m_Safety = default;
            var handle = new NativeRingQueueDisposeJob<T> { Data = m_RingQueue, Allocator = alloc, Safety = safety }.Schedule(inputDeps);
#else
            var handle = new NativeRingQueueDisposeJob<T> { Data = m_RingQueue, Allocator = alloc }.Schedule(inputDeps);
#endif
            m_RingQueue = null;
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
    }
}
