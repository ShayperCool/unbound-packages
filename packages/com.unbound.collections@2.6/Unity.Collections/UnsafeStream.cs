using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections.LowLevel.Unsafe
{
    internal unsafe struct StreamBlock
    {
        public StreamBlock* Next;
        public int AllocatedSize;
        public int WrittenSize;
        // Payload bytes follow immediately after header
    }

    internal unsafe struct StreamLane
    {
        public StreamBlock* FirstBlock;
        public StreamBlock* LastBlock;
        public int WriteOffset;
        public int ItemCount;
    }

    internal unsafe struct StreamData
    {
        public const int BlockSize = 4096;

        public StreamLane* Lanes;
        public int ForEachCount;
        public AllocatorManager.AllocatorHandle Allocator;

        public static StreamData* Create(int bufferCount, AllocatorManager.AllocatorHandle allocator)
        {
            var data = AllocatorManager.Allocate<StreamData>(allocator, 1);
            data->Allocator = allocator;
            data->ForEachCount = bufferCount;
            if (bufferCount > 0)
            {
                data->Lanes = AllocatorManager.Allocate<StreamLane>(allocator, bufferCount);
                UnsafeUtility.MemClear(data->Lanes, (long)bufferCount * sizeof(StreamLane));
            }
            else
            {
                data->Lanes = null;
            }
            return data;
        }

        public static void AllocateLanes(StreamData* data, int bufferCount)
        {
            data->ForEachCount = bufferCount;
            if (bufferCount > 0)
            {
                data->Lanes = AllocatorManager.Allocate<StreamLane>(data->Allocator, bufferCount);
                UnsafeUtility.MemClear(data->Lanes, (long)bufferCount * sizeof(StreamLane));
            }
        }

        public static void Destroy(StreamData* data)
        {
            if (data == null) return;
            var alloc = data->Allocator;
            if (data->Lanes != null)
            {
                for (int i = 0; i < data->ForEachCount; i++)
                {
                    StreamBlock* blk = data->Lanes[i].FirstBlock;
                    while (blk != null)
                    {
                        StreamBlock* next = blk->Next;
                        AllocatorManager.Free(alloc, blk);
                        blk = next;
                    }
                }
                AllocatorManager.Free(alloc, data->Lanes, data->ForEachCount);
                data->Lanes = null;
            }
            AllocatorManager.Free(alloc, data, 1);
        }
    }

    internal unsafe struct StreamDisposeJob : IJob
    {
        [NativeDisableUnsafePtrRestriction]
        public StreamData* Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        public AtomicSafetyHandle Safety;
#endif

        public void Execute()
        {
            if (Data != null)
                StreamData.Destroy(Data);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsDefaultValue(in Safety) && !AtomicSafetyHandle.IsTempMemoryHandle(Safety))
                AtomicSafetyHandle.Release(Safety);
#endif
        }
    }

    internal unsafe struct StreamConstructFromArrayJob : IJob
    {
        [NativeDisableUnsafePtrRestriction]
        public StreamData* Data;
        [ReadOnly]
        public NativeArray<int> BufferCount;

        public void Execute()
        {
            StreamData.AllocateLanes(Data, BufferCount[0]);
        }
    }

    internal unsafe struct StreamConstructFromListJob<T> : IJob where T : unmanaged
    {
        [NativeDisableUnsafePtrRestriction]
        public StreamData* Data;
        [ReadOnly]
        public NativeList<T> BufferCount;

        public void Execute()
        {
            StreamData.AllocateLanes(Data, BufferCount.Length);
        }
    }

    public unsafe struct UnsafeStream : INativeDisposable
    {
        [NativeDisableUnsafePtrRestriction]
        internal StreamData* m_Data;

        public UnsafeStream(int bufferCount, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = StreamData.Create(bufferCount, allocator);
        }

        internal UnsafeStream(StreamData* data)
        {
            m_Data = data;
        }

        public bool IsCreated => m_Data != null;
        public int ForEachCount => m_Data != null ? m_Data->ForEachCount : 0;

        public readonly bool IsEmpty() => Count() == 0;

        public int Count()
        {
            if (m_Data == null || m_Data->Lanes == null) return 0;
            int total = 0;
            for (int i = 0; i < m_Data->ForEachCount; i++)
                total += m_Data->Lanes[i].ItemCount;
            return total;
        }

        public NativeArray<T> ToNativeArray<T>(AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            var arr = CollectionHelper.CreateNativeArray<T>(Count(), allocator, NativeArrayOptions.UninitializedMemory);
            var reader = AsReader();
            int idx = 0;
            for (int i = 0; i < ForEachCount; i++)
            {
                int rem = reader.BeginForEachIndex(i);
                while (rem-- > 0)
                    arr[idx++] = reader.Read<T>();
                reader.EndForEachIndex();
            }
            return arr;
        }

        public Writer AsWriter() => new Writer(m_Data);
        public Reader AsReader() => new Reader(m_Data);

        public static JobHandle ScheduleConstruct<T>(out UnsafeStream stream, NativeList<T> bufferCount, JobHandle dependency, AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            var data = StreamData.Create(0, allocator);
            stream = new UnsafeStream(data);
            return new StreamConstructFromListJob<T> { Data = data, BufferCount = bufferCount }.Schedule(dependency);
        }

        public static JobHandle ScheduleConstruct(out UnsafeStream stream, NativeArray<int> bufferCount, JobHandle dependency, AllocatorManager.AllocatorHandle allocator)
        {
            var data = StreamData.Create(0, allocator);
            stream = new UnsafeStream(data);
            return new StreamConstructFromArrayJob { Data = data, BufferCount = bufferCount }.Schedule(dependency);
        }

        public void Dispose()
        {
            if (m_Data == null) return;
            StreamData.Destroy(m_Data);
            m_Data = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_Data == null) return inputDeps;
            var handle = new StreamDisposeJob { Data = m_Data }.Schedule(inputDeps);
            m_Data = null;
            return handle;
        }

        public struct Writer
        {
            [NativeDisableUnsafePtrRestriction]
            private StreamData* m_Data;
            private int m_ForeachIndex;
            [NativeDisableUnsafePtrRestriction]
            private StreamBlock* m_CurrentBlock;
            [NativeDisableUnsafePtrRestriction]
            private byte* m_CurrentPtr;
            [NativeDisableUnsafePtrRestriction]
            private byte* m_CurrentBlockEnd;
            private int m_ItemCount;

            internal Writer(StreamData* data)
            {
                m_Data = data;
                m_ForeachIndex = -1;
                m_CurrentBlock = null;
                m_CurrentPtr = null;
                m_CurrentBlockEnd = null;
                m_ItemCount = 0;
            }

            public int ForEachCount => m_Data != null ? m_Data->ForEachCount : 0;

            public void BeginForEachIndex(int foreachIndex)
            {
                m_ForeachIndex = foreachIndex;
                if (m_Data != null && m_Data->Lanes != null)
                {
                    ref StreamLane lane = ref m_Data->Lanes[foreachIndex];
                    StreamBlock* blk = lane.FirstBlock;
                    while (blk != null)
                    {
                        StreamBlock* next = blk->Next;
                        AllocatorManager.Free(m_Data->Allocator, blk);
                        blk = next;
                    }
                    lane.FirstBlock = null;
                    lane.LastBlock = null;
                    lane.WriteOffset = 0;
                    lane.ItemCount = 0;
                }
                m_CurrentBlock = null;
                m_CurrentPtr = null;
                m_CurrentBlockEnd = null;
                m_ItemCount = 0;
            }

            public void EndForEachIndex()
            {
                if (m_ForeachIndex >= 0 && m_Data != null && m_Data->Lanes != null)
                {
                    m_Data->Lanes[m_ForeachIndex].ItemCount = m_ItemCount;
                    if (m_CurrentBlock != null)
                    {
                        int written = (int)(m_CurrentPtr - (byte*)m_CurrentBlock);
                        m_CurrentBlock->WrittenSize = written;
                        m_Data->Lanes[m_ForeachIndex].WriteOffset = written;
                    }
                }
                m_ForeachIndex = -1;
            }

            public byte* Allocate(int size)
            {
                int headerSize = sizeof(StreamBlock);
                if (m_CurrentPtr == null || m_CurrentPtr + size > m_CurrentBlockEnd)
                {
                    if (m_CurrentBlock != null)
                        m_CurrentBlock->WrittenSize = (int)(m_CurrentPtr - (byte*)m_CurrentBlock);
                    int allocSize = Math.Max(StreamData.BlockSize, headerSize + size);
                    StreamBlock* blk = (StreamBlock*)AllocatorManager.Allocate(m_Data->Allocator, allocSize, 16, 1);
                    blk->Next = null;
                    blk->AllocatedSize = allocSize;
                    blk->WrittenSize = headerSize;
                    ref StreamLane lane = ref m_Data->Lanes[m_ForeachIndex];
                    if (lane.FirstBlock == null)
                        lane.FirstBlock = blk;
                    else
                        lane.LastBlock->Next = blk;
                    lane.LastBlock = blk;
                    m_CurrentBlock = blk;
                    m_CurrentPtr = (byte*)blk + headerSize;
                    m_CurrentBlockEnd = (byte*)blk + allocSize;
                }
                byte* ptr = m_CurrentPtr;
                m_CurrentPtr += size;
                m_CurrentBlock->WrittenSize = (int)(m_CurrentPtr - (byte*)m_CurrentBlock);
                m_ItemCount++;
                return ptr;
            }

            public ref T Allocate<T>() where T : unmanaged => ref *(T*)Allocate(sizeof(T));

            public void Write<T>(T value) where T : unmanaged => Allocate<T>() = value;
        }

        public struct Reader
        {
            [NativeDisableUnsafePtrRestriction]
            private StreamData* m_Data;
            [NativeDisableUnsafePtrRestriction]
            private StreamBlock* m_CurrentBlock;
            [NativeDisableUnsafePtrRestriction]
            private byte* m_CurrentPtr;
            [NativeDisableUnsafePtrRestriction]
            private byte* m_CurrentBlockEnd;
            private int m_RemainingItemCount;

            internal Reader(StreamData* data)
            {
                m_Data = data;
                m_CurrentBlock = null;
                m_CurrentPtr = null;
                m_CurrentBlockEnd = null;
                m_RemainingItemCount = 0;
            }

            public int ForEachCount => m_Data != null ? m_Data->ForEachCount : 0;
            public int RemainingItemCount => m_RemainingItemCount;

            public int Count()
            {
                if (m_Data == null || m_Data->Lanes == null) return 0;
                int total = 0;
                for (int i = 0; i < m_Data->ForEachCount; i++)
                    total += m_Data->Lanes[i].ItemCount;
                return total;
            }

            public int BeginForEachIndex(int foreachIndex)
            {
                ref StreamLane lane = ref m_Data->Lanes[foreachIndex];
                m_CurrentBlock = lane.FirstBlock;
                m_RemainingItemCount = lane.ItemCount;
                if (m_CurrentBlock != null)
                {
                    m_CurrentPtr = (byte*)m_CurrentBlock + sizeof(StreamBlock);
                    m_CurrentBlockEnd = (byte*)m_CurrentBlock + m_CurrentBlock->WrittenSize;
                }
                else
                {
                    m_CurrentPtr = null;
                    m_CurrentBlockEnd = null;
                }
                return m_RemainingItemCount;
            }

            public void EndForEachIndex()
            {
                m_CurrentBlock = null;
                m_CurrentPtr = null;
                m_CurrentBlockEnd = null;
                m_RemainingItemCount = 0;
            }

            public byte* ReadUnsafePtr(int size)
            {
                if (m_RemainingItemCount <= 0 || m_CurrentBlock == null)
                    throw new InvalidOperationException("No remaining items in UnsafeStream.Reader.");
                if (m_CurrentPtr + size > m_CurrentBlockEnd && m_CurrentBlock->Next != null)
                {
                    m_CurrentBlock = m_CurrentBlock->Next;
                    m_CurrentPtr = (byte*)m_CurrentBlock + sizeof(StreamBlock);
                    m_CurrentBlockEnd = (byte*)m_CurrentBlock + m_CurrentBlock->WrittenSize;
                }
                byte* ptr = m_CurrentPtr;
                m_CurrentPtr += size;
                m_RemainingItemCount--;
                return ptr;
            }

            public ref T Read<T>() where T : unmanaged => ref *(T*)ReadUnsafePtr(sizeof(T));

            public ref T Peek<T>() where T : unmanaged
            {
                if (m_RemainingItemCount <= 0 || m_CurrentBlock == null)
                    throw new InvalidOperationException("No remaining items in UnsafeStream.Reader.");
                int size = sizeof(T);
                if (m_CurrentPtr + size > m_CurrentBlockEnd && m_CurrentBlock->Next != null)
                    return ref *(T*)((byte*)m_CurrentBlock->Next + sizeof(StreamBlock));
                return ref *(T*)m_CurrentPtr;
            }
        }
    }

    public unsafe struct UnsafeAppendBuffer : INativeDisposable
    {
        [NativeDisableUnsafePtrRestriction]
        public byte* Ptr;
        public int Length;
        public int Capacity;
        public AllocatorManager.AllocatorHandle Allocator;
        public readonly int Alignment;

        public bool IsCreated => Ptr != null;
        public bool IsEmpty => Length == 0;

        public UnsafeAppendBuffer(int initialCapacity, int alignment, AllocatorManager.AllocatorHandle allocator)
        {
            Alignment = Math.Max(alignment, 1);
            Allocator = allocator;
            Length = 0;
            Capacity = Math.Max(initialCapacity, 1);
            Ptr = (byte*)AllocatorManager.Allocate(allocator, 1, Alignment, Capacity);
        }

        public UnsafeAppendBuffer(void* ptr, int length)
        {
            Ptr = (byte*)ptr;
            Length = 0;
            Capacity = length;
            Allocator = AllocatorManager.None;
            Alignment = 1;
        }

        public void SetCapacity(int capacity)
        {
            if (capacity <= Capacity) return;
            int newCap = Math.Max(capacity, Capacity * 2);
            byte* newPtr = (byte*)AllocatorManager.Allocate(Allocator, 1, Math.Max(Alignment, 1), newCap);
            if (Ptr != null)
            {
                if (Length > 0)
                    UnsafeUtility.MemCpy(newPtr, Ptr, Length);
                if (Allocator.IsValid)
                    AllocatorManager.Free(Allocator, Ptr, 1, Math.Max(Alignment, 1), Capacity);
            }
            Ptr = newPtr;
            Capacity = newCap;
        }

        public void ResizeUninitialized(int length)
        {
            SetCapacity(length);
            Length = length;
        }

        public void Reset() => Length = 0;

        public void Add<T>(T value) where T : unmanaged
        {
            int size = sizeof(T);
            SetCapacity(Length + size);
            *(T*)(Ptr + Length) = value;
            Length += size;
        }

        public void Add(void* ptr, int structSize)
        {
            if (structSize <= 0) return;
            SetCapacity(Length + structSize);
            UnsafeUtility.MemCpy(Ptr + Length, ptr, structSize);
            Length += structSize;
        }

        public void AddArray<T>(void* ptr, int length) where T : unmanaged
        {
            Add(length);
            if (length > 0)
                Add(ptr, length * sizeof(T));
        }

        public void Add<T>(NativeArray<T> value) where T : unmanaged
            => AddArray<T>(value.GetUnsafeReadOnlyPtr(), value.Length);

        public T Pop<T>() where T : unmanaged
        {
            int size = sizeof(T);
            Length -= size;
            return *(T*)(Ptr + Length);
        }

        public void Pop(void* ptr, int structSize)
        {
            Length -= structSize;
            UnsafeUtility.MemCpy(ptr, Ptr + Length, structSize);
        }

        public Reader AsReader() => new Reader(ref this);

        public void Dispose()
        {
            if (Ptr != null && Allocator.IsValid)
                AllocatorManager.Free(Allocator, Ptr, 1, Math.Max(Alignment, 1), Capacity);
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
            return inputDeps;
        }

        public struct Reader
        {
            [NativeDisableUnsafePtrRestriction]
            public readonly byte* Ptr;
            public readonly int Size;
            public int Offset;

            public Reader(ref UnsafeAppendBuffer buffer)
            {
                Ptr = buffer.Ptr;
                Size = buffer.Length;
                Offset = 0;
            }

            public Reader(void* ptr, int length)
            {
                Ptr = (byte*)ptr;
                Size = length;
                Offset = 0;
            }

            public bool EndOfBuffer => Offset >= Size;

            public void ReadNext<T>(out T value) where T : unmanaged
            {
                value = *(T*)(Ptr + Offset);
                Offset += sizeof(T);
            }

            public T ReadNext<T>() where T : unmanaged
            {
                T val = *(T*)(Ptr + Offset);
                Offset += sizeof(T);
                return val;
            }

            public void* ReadNext(int structSize)
            {
                void* p = Ptr + Offset;
                Offset += structSize;
                return p;
            }

            public void ReadNext<T>(out NativeArray<T> value, AllocatorManager.AllocatorHandle allocator) where T : unmanaged
            {
                int len = ReadNext<int>();
                value = CollectionHelper.CreateNativeArray<T>(len, allocator, NativeArrayOptions.UninitializedMemory);
                if (len > 0)
                {
                    int bytes = len * sizeof(T);
                    UnsafeUtility.MemCpy(value.GetUnsafePtr(), Ptr + Offset, bytes);
                    Offset += bytes;
                }
            }

            public void* ReadNextArray<T>(out int length) where T : unmanaged
            {
                length = ReadNext<int>();
                return ReadNext(length * sizeof(T));
            }
        }
    }
}

namespace Unity.Collections
{
    [NativeContainer]
    public unsafe struct NativeStream : INativeDisposable
    {
        private UnsafeStream m_Stream;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeStream(int bufferCount, AllocatorManager.AllocatorHandle allocator)
        {
            m_Stream = new UnsafeStream(bufferCount, allocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        internal NativeStream(UnsafeStream stream, AllocatorManager.AllocatorHandle allocator)
        {
            m_Stream = stream;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public bool IsCreated => m_Stream.IsCreated;
        public int ForEachCount { get { CheckRead(); return m_Stream.ForEachCount; } }
        public readonly bool IsEmpty() { CheckRead(); return m_Stream.IsEmpty(); }
        public int Count() { CheckRead(); return m_Stream.Count(); }
        public NativeArray<T> ToNativeArray<T>(AllocatorManager.AllocatorHandle allocator) where T : unmanaged { CheckRead(); return m_Stream.ToNativeArray<T>(allocator); }

        public Writer AsWriter()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new Writer(m_Stream.AsWriter(), m_Safety);
#else
            return new Writer(m_Stream.AsWriter());
#endif
        }

        public Reader AsReader()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new Reader(m_Stream.AsReader(), m_Safety);
#else
            return new Reader(m_Stream.AsReader());
#endif
        }

        public static JobHandle ScheduleConstruct<T>(out NativeStream stream, NativeList<T> bufferCount, JobHandle dependency, AllocatorManager.AllocatorHandle allocator) where T : unmanaged
        {
            var handle = UnsafeStream.ScheduleConstruct(out var ustream, bufferCount, dependency, allocator);
            stream = new NativeStream(ustream, allocator);
            return handle;
        }

        public static JobHandle ScheduleConstruct(out NativeStream stream, NativeArray<int> bufferCount, JobHandle dependency, AllocatorManager.AllocatorHandle allocator)
        {
            var handle = UnsafeStream.ScheduleConstruct(out var ustream, bufferCount, dependency, allocator);
            stream = new NativeStream(ustream, allocator);
            return handle;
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
            m_Stream.Dispose();
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (!IsCreated) return inputDeps;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var safety = m_Safety;
            m_Safety = default;
            var handle = new StreamDisposeJob { Data = m_Stream.m_Data, Safety = safety }.Schedule(inputDeps);
#else
            var handle = new StreamDisposeJob { Data = m_Stream.m_Data }.Schedule(inputDeps);
#endif
            m_Stream.m_Data = null;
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

        [NativeContainer]
        [NativeContainerSupportsMinMaxWriteRestriction]
        public struct Writer
        {
            private UnsafeStream.Writer m_Writer;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            internal AtomicSafetyHandle m_Safety;
            internal int m_Length;
            internal int m_MinIndex;
            internal int m_MaxIndex;
            internal Writer(UnsafeStream.Writer writer, AtomicSafetyHandle safety)
            {
                m_Writer = writer;
                m_Safety = safety;
                m_Length = int.MaxValue;
                m_MinIndex = int.MinValue;
                m_MaxIndex = int.MinValue;
            }
#else
            internal Writer(UnsafeStream.Writer writer) { m_Writer = writer; }
#endif
            public int ForEachCount { get { CheckWrite(); return m_Writer.ForEachCount; } }
            public void PatchMinMaxRange(int foreEachIndex)
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                m_MinIndex = foreEachIndex;
                m_MaxIndex = foreEachIndex;
#endif
            }
            public void BeginForEachIndex(int foreachIndex)
            {
                CheckWrite();
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                if (m_MinIndex != int.MinValue && (foreachIndex < m_MinIndex || foreachIndex > m_MaxIndex))
                    throw new IndexOutOfRangeException($"Index {foreachIndex} is out of restricted IJobParallelFor range [{m_MinIndex}..{m_MaxIndex}] in NativeStream.Writer.");
#endif
                m_Writer.BeginForEachIndex(foreachIndex);
            }
            public void EndForEachIndex() { CheckWrite(); m_Writer.EndForEachIndex(); }
            public void Write<T>(T value) where T : unmanaged { CheckWrite(); m_Writer.Write(value); }
            public ref T Allocate<T>() where T : unmanaged { CheckWrite(); return ref m_Writer.Allocate<T>(); }
            public byte* Allocate(int size) { CheckWrite(); return m_Writer.Allocate(size); }
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            private readonly void CheckWrite()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
            }
        }

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public struct Reader
        {
            private UnsafeStream.Reader m_Reader;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            internal AtomicSafetyHandle m_Safety;
            internal Reader(UnsafeStream.Reader reader, AtomicSafetyHandle safety) { m_Reader = reader; m_Safety = safety; }
#else
            internal Reader(UnsafeStream.Reader reader) { m_Reader = reader; }
#endif
            public int ForEachCount { get { CheckRead(); return m_Reader.ForEachCount; } }
            public int RemainingItemCount => m_Reader.RemainingItemCount;
            public int Count() { CheckRead(); return m_Reader.Count(); }
            public int BeginForEachIndex(int foreachIndex) { CheckRead(); return m_Reader.BeginForEachIndex(foreachIndex); }
            public void EndForEachIndex() { CheckRead(); m_Reader.EndForEachIndex(); }
            public byte* ReadUnsafePtr(int size) { CheckRead(); return m_Reader.ReadUnsafePtr(size); }
            public ref T Read<T>() where T : unmanaged { CheckRead(); return ref m_Reader.Read<T>(); }
            public ref T Peek<T>() where T : unmanaged { CheckRead(); return ref m_Reader.Peek<T>(); }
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
