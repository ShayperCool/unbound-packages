// Copyright (c) Unbound Contributors. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Networking.Transport
{
    public unsafe struct OperationResult : IDisposable
    {
        [NativeDisableUnsafePtrRestriction]
        internal int* m_ErrorCode;
        internal Allocator m_Allocator;

        internal static OperationResult Create(Allocator allocator)
        {
            OperationResult r = default;
            r.m_ErrorCode = (int*)UnsafeUtility.Malloc(sizeof(int), sizeof(int), allocator);
            *r.m_ErrorCode = 0;
            r.m_Allocator = allocator;
            return r;
        }

        public int ErrorCode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => m_ErrorCode != null ? *m_ErrorCode : 0;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if (m_ErrorCode != null)
                    *m_ErrorCode = value;
            }
        }

        public void Dispose()
        {
            if (m_ErrorCode != null && m_Allocator != Allocator.None && m_Allocator != Allocator.Invalid)
            {
                UnsafeUtility.Free(m_ErrorCode, m_Allocator);
            }
            m_ErrorCode = null;
        }
    }

    internal struct PacketSlotMetadata
    {
        public NetworkEndpoint Endpoint;
        public int Offset;
        public int Length;
        public int Capacity;
        public byte Dropped;
    }

    public unsafe struct PacketProcessor
    {
        [NativeDisableUnsafePtrRestriction]
        internal byte* m_Buffer;
        [NativeDisableUnsafePtrRestriction]
        internal PacketSlotMetadata* m_Metadata;

        internal PacketProcessor(byte* buffer, PacketSlotMetadata* metadata)
        {
            m_Buffer = buffer;
            m_Metadata = metadata;
        }

        public bool IsCreated => m_Buffer != null && m_Metadata != null;
        public int Capacity => m_Metadata != null ? m_Metadata->Capacity : 0;
        public int Offset => m_Metadata != null ? m_Metadata->Offset : 0;
        public int Length => m_Metadata != null ? m_Metadata->Length : 0;
        public int BytesAvailableAtStart => m_Metadata != null ? m_Metadata->Offset : 0;
        public int BytesAvailableAtEnd => m_Metadata != null ? (m_Metadata->Capacity - m_Metadata->Offset - m_Metadata->Length) : 0;

        public ref NetworkEndpoint EndpointRef => ref m_Metadata->Endpoint;

        public void* GetUnsafePayloadPtr()
        {
            if (m_Buffer == null || m_Metadata == null)
                return null;
            return m_Buffer + m_Metadata->Offset;
        }

        public ref T GetPayloadDataRef<T>(int offset = 0) where T : unmanaged
        {
            if (m_Buffer == null || m_Metadata == null)
                throw new InvalidOperationException("PacketProcessor is not created.");
            if (offset < 0 || offset + sizeof(T) > m_Metadata->Length)
                throw new ArgumentOutOfRangeException(nameof(offset));
            return ref *(T*)(m_Buffer + m_Metadata->Offset + offset);
        }

        public void AppendToPayload(void* dataPtr, int size)
        {
            if (size <= 0 || m_Buffer == null || m_Metadata == null)
                return;
            if (m_Metadata->Offset + m_Metadata->Length + size > m_Metadata->Capacity)
                throw new InvalidOperationException("Packet buffer overflow on AppendToPayload.");
            UnsafeUtility.MemCpy(m_Buffer + m_Metadata->Offset + m_Metadata->Length, dataPtr, size);
            m_Metadata->Length += size;
        }

        public void AppendToPayload(PacketProcessor processor)
        {
            if (!processor.IsCreated || processor.Length <= 0)
                return;
            AppendToPayload(processor.GetUnsafePayloadPtr(), processor.Length);
        }

        public void AppendToPayload<T>(T value) where T : unmanaged
        {
            AppendToPayload(&value, sizeof(T));
        }

        public void PrependToPayload<T>(T value) where T : unmanaged
        {
            int size = sizeof(T);
            if (m_Buffer == null || m_Metadata == null)
                throw new InvalidOperationException("PacketProcessor is not created.");
            if (m_Metadata->Offset < size)
                throw new InvalidOperationException("Insufficient header padding for PrependToPayload.");
            m_Metadata->Offset -= size;
            UnsafeUtility.MemCpy(m_Buffer + m_Metadata->Offset, &value, size);
            m_Metadata->Length += size;
        }

        public int CopyPayload(void* destinationPtr, int size)
        {
            if (destinationPtr == null || size <= 0 || m_Buffer == null || m_Metadata == null)
                return 0;
            int toCopy = size < m_Metadata->Length ? size : m_Metadata->Length;
            if (toCopy > 0)
                UnsafeUtility.MemCpy(destinationPtr, m_Buffer + m_Metadata->Offset, toCopy);
            return toCopy;
        }

        public void RemoveFromPayloadStart(void* ptr, int size)
        {
            if (size <= 0 || m_Buffer == null || m_Metadata == null)
                return;
            if (size > m_Metadata->Length)
                throw new ArgumentOutOfRangeException(nameof(size));
            if (ptr != null)
                UnsafeUtility.MemCpy(ptr, m_Buffer + m_Metadata->Offset, size);
            m_Metadata->Offset += size;
            m_Metadata->Length -= size;
        }

        public T RemoveFromPayloadStart<T>() where T : unmanaged
        {
            T value = default;
            RemoveFromPayloadStart(&value, sizeof(T));
            return value;
        }

        public void Drop()
        {
            if (m_Metadata != null)
            {
                m_Metadata->Dropped = 1;
                m_Metadata->Length = 0;
            }
        }

        internal bool IsDropped => m_Metadata == null || m_Metadata->Dropped != 0;

        internal void SetLengthDirect(int length)
        {
            if (m_Metadata != null)
                m_Metadata->Length = length;
        }
    }

    public unsafe struct PacketsQueue : IDisposable
    {
        internal struct QueueData
        {
            public byte* BufferSlab;
            public PacketSlotMetadata* Metadata;
            public int Count;
            public int Capacity;
            public int SlotStride;
            public int HeaderPadding;
            public Allocator Allocator;
        }

        [NativeDisableUnsafePtrRestriction]
        internal QueueData* m_Data;

        internal static PacketsQueue Create(int capacity, int maxPacketSize, int headerPadding, Allocator allocator)
        {
            if (capacity < 1) capacity = 1;
            if (maxPacketSize < 64) maxPacketSize = 64;
            if (headerPadding < 0) headerPadding = 0;

            int slotStride = ((headerPadding + maxPacketSize + 64) + 15) & ~15;
            PacketsQueue q = default;
            q.m_Data = (QueueData*)UnsafeUtility.Malloc(sizeof(QueueData), UnsafeUtility.AlignOf<QueueData>(), allocator);
            q.m_Data->BufferSlab = (byte*)UnsafeUtility.Malloc((long)capacity * slotStride, 16, allocator);
            q.m_Data->Metadata = (PacketSlotMetadata*)UnsafeUtility.Malloc((long)capacity * sizeof(PacketSlotMetadata), UnsafeUtility.AlignOf<PacketSlotMetadata>(), allocator);
            q.m_Data->Count = 0;
            q.m_Data->Capacity = capacity;
            q.m_Data->SlotStride = slotStride;
            q.m_Data->HeaderPadding = headerPadding;
            q.m_Data->Allocator = allocator;
            return q;
        }

        public bool IsCreated => m_Data != null;
        public int Capacity => m_Data != null ? m_Data->Capacity : 0;
        public int Count => m_Data != null ? m_Data->Count : 0;

        public PacketProcessor this[int packetIndex]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if (m_Data == null || (uint)packetIndex >= (uint)m_Data->Count)
                    throw new IndexOutOfRangeException($"Packet index {packetIndex} out of range (Count={Count}).");
                return new PacketProcessor(
                    m_Data->BufferSlab + (long)packetIndex * m_Data->SlotStride,
                    m_Data->Metadata + packetIndex);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool EnqueuePacket(out PacketProcessor packetProcessor)
        {
            if (m_Data == null || m_Data->Count >= m_Data->Capacity)
            {
                packetProcessor = default;
                return false;
            }
            int idx = m_Data->Count++;
            PacketSlotMetadata* meta = m_Data->Metadata + idx;
            meta->Endpoint = default;
            meta->Offset = m_Data->HeaderPadding;
            meta->Length = 0;
            meta->Capacity = m_Data->SlotStride;
            meta->Dropped = 0;
            packetProcessor = new PacketProcessor(m_Data->BufferSlab + (long)idx * m_Data->SlotStride, meta);
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RollbackLastPacket()
        {
            if (m_Data != null && m_Data->Count > 0)
                m_Data->Count--;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void TruncateTo(int count)
        {
            if (m_Data != null && count >= 0 && count <= m_Data->Count)
                m_Data->Count = count;
        }

        public void EnqueuePackets(ref PacketsQueue originQueue)
        {
            if (m_Data == null || !originQueue.IsCreated)
                return;
            int srcCount = originQueue.Count;
            for (int i = 0; i < srcCount; i++)
            {
                var src = originQueue[i];
                if (src.IsDropped || src.Length <= 0)
                    continue;
                if (!EnqueuePacket(out var dst))
                    break;
                dst.EndpointRef = src.EndpointRef;
                dst.AppendToPayload(src.GetUnsafePayloadPtr(), src.Length);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear()
        {
            if (m_Data != null)
                m_Data->Count = 0;
        }

        public void Dispose()
        {
            if (m_Data == null)
                return;
            Allocator alloc = m_Data->Allocator;
            if (alloc != Allocator.None && alloc != Allocator.Invalid)
            {
                if (m_Data->BufferSlab != null)
                    UnsafeUtility.Free(m_Data->BufferSlab, alloc);
                if (m_Data->Metadata != null)
                    UnsafeUtility.Free(m_Data->Metadata, alloc);
                UnsafeUtility.Free(m_Data, alloc);
            }
            m_Data = null;
        }
    }

    public struct ReceiveJobArguments
    {
        public PacketsQueue ReceiveQueue;
        public OperationResult ReceiveResult;
        public long Time;
    }

    public struct SendJobArguments
    {
        public PacketsQueue SendQueue;
        public long Time;
    }

    public interface INetworkInterface : IDisposable
    {
        NetworkEndpoint LocalEndpoint { get; }
        int Initialize(ref NetworkSettings settings, ref int packetPadding);
        int Bind(NetworkEndpoint endpoint);
        int Listen();
        JobHandle ScheduleReceive(ref ReceiveJobArguments arguments, JobHandle dep);
        JobHandle ScheduleSend(ref SendJobArguments arguments, JobHandle dep);
    }

    [Obsolete("Use ReceiveJobArguments.ReceiveQueue instead", true)]
    public struct NetworkPacketReceiver
    {
        [Flags]
        public enum AppendPacketMode : int
        {
            None = 0,
            NoCopyNeeded = 1
        }

        public long LastUpdateTime => 0;
        public int ReceiveErrorCode => 0;

        public IntPtr AllocateMemory(ref int dataLen) => IntPtr.Zero;
        public bool AppendPacket(IntPtr data, ref NetworkEndpoint address, int dataLen, AppendPacketMode mode = AppendPacketMode.None) => false;
        public bool IsAddressUsed(NetworkEndpoint address) => false;
    }
}
