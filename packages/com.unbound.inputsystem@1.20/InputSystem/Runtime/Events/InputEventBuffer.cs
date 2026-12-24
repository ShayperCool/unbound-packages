// Clean-room Unbound Input System implementation.
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.InputSystem.LowLevel
{
    public unsafe partial struct InputEventBuffer : IEnumerable<InputEventPtr>, IDisposable, ICloneable
    {
        public const long BufferSizeUnknown = -1L;

        private NativeArray<byte> m_Buffer;
        private long m_SizeInBytes;
        private int m_EventCount;
        private bool m_WeOwnTheBuffer;

        public int eventCount => m_EventCount;
        public long sizeInBytes => m_SizeInBytes;
        public long capacityInBytes => m_Buffer.IsCreated ? m_Buffer.Length : 0L;
        public NativeArray<byte> data => m_Buffer;
        public InputEventPtr bufferPtr => m_Buffer.IsCreated ? new InputEventPtr((InputEvent*)m_Buffer.GetUnsafePtr()) : default;

        public InputEventBuffer(InputEvent* eventPtr, int eventCount, int sizeInBytes = -1, int capacityInBytes = -1)
        {
            m_Buffer = default;
            m_EventCount = eventCount;
            m_SizeInBytes = sizeInBytes;
            m_WeOwnTheBuffer = false;
            if (eventPtr != null)
            {
                if (sizeInBytes < 0 && eventCount > 0)
                {
                    long total = 0;
                    var cur = eventPtr;
                    for (int i = 0; i < eventCount; i++)
                    {
                        uint sz = InputEvent.AlignSizeInBytes(cur->sizeInBytes);
                        total += sz;
                        cur = (InputEvent*)((byte*)cur + sz);
                    }
                    m_SizeInBytes = total;
                }
                int cap = capacityInBytes >= 0 ? capacityInBytes : (int)Math.Max(0, m_SizeInBytes);
                if (cap > 0)
                {
                    m_Buffer = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<byte>(eventPtr, cap, Allocator.None);
                }
            }
        }

        public InputEventBuffer(NativeArray<byte> buffer, int eventCount, int sizeInBytes = -1, bool transferNativeArrayOwnership = false)
        {
            m_Buffer = buffer;
            m_EventCount = eventCount;
            m_SizeInBytes = sizeInBytes >= 0 ? sizeInBytes : (buffer.IsCreated ? buffer.Length : 0);
            m_WeOwnTheBuffer = transferNativeArrayOwnership;
        }

        public void AppendEvent(InputEvent* eventPtr, int capacityIncrementInBytes = 2048, Allocator allocator = Allocator.Persistent)
        {
            if (eventPtr == null)
                throw new ArgumentNullException(nameof(eventPtr));
            int sz = (int)eventPtr->sizeInBytes;
            var dst = AllocateEvent(sz, capacityIncrementInBytes, allocator);
            UnsafeUtility.MemCpy(dst, eventPtr, sz);
        }

        public InputEvent* AllocateEvent(int sizeInBytes, int capacityIncrementInBytes = 2048, Allocator allocator = Allocator.Persistent)
        {
            if (sizeInBytes < 20)
                throw new ArgumentException("Event size must be at least 20 bytes.", nameof(sizeInBytes));
            int aligned = (int)InputEvent.AlignSizeInBytes((uint)sizeInBytes);
            long needed = m_SizeInBytes + aligned;
            if (!m_Buffer.IsCreated || needed > m_Buffer.Length)
            {
                int newCap = (int)Math.Max(needed, (m_Buffer.IsCreated ? m_Buffer.Length : 0) + Math.Max(capacityIncrementInBytes, aligned));
                var newBuf = new NativeArray<byte>(newCap, allocator);
                if (m_Buffer.IsCreated && m_SizeInBytes > 0)
                    UnsafeUtility.MemCpy(newBuf.GetUnsafePtr(), m_Buffer.GetUnsafePtr(), m_SizeInBytes);
                if (m_WeOwnTheBuffer && m_Buffer.IsCreated)
                    m_Buffer.Dispose();
                m_Buffer = newBuf;
                m_WeOwnTheBuffer = true;
            }
            var ptr = (InputEvent*)((byte*)m_Buffer.GetUnsafePtr() + m_SizeInBytes);
            ptr->sizeInBytes = (uint)sizeInBytes;
            m_SizeInBytes += aligned;
            m_EventCount++;
            return ptr;
        }

        public bool Contains(InputEvent* eventPtr)
        {
            if (eventPtr == null || !m_Buffer.IsCreated || m_SizeInBytes <= 0)
                return false;
            byte* start = (byte*)m_Buffer.GetUnsafePtr();
            byte* end = start + m_SizeInBytes;
            return (byte*)eventPtr >= start && (byte*)eventPtr < end;
        }

        public void Reset()
        {
            m_EventCount = 0;
            m_SizeInBytes = 0;
        }

        public InputEventBuffer Clone()
        {
            if (!m_Buffer.IsCreated || m_SizeInBytes <= 0)
                return default;
            var copy = new NativeArray<byte>((int)m_SizeInBytes, Allocator.Persistent);
            UnsafeUtility.MemCpy(copy.GetUnsafePtr(), m_Buffer.GetUnsafePtr(), m_SizeInBytes);
            return new InputEventBuffer(copy, m_EventCount, (int)m_SizeInBytes, transferNativeArrayOwnership: true);
        }

        object System.ICloneable.Clone() => Clone();

        public IEnumerator<InputEventPtr> GetEnumerator()
        {
            return new Enumerator(this);
        }

        private struct Enumerator : IEnumerator<InputEventPtr>
        {
            private readonly InputEvent* m_Buffer;
            private readonly int m_EventCount;
            private InputEvent* m_Current;
            private int m_CurrentIndex;

            public Enumerator(InputEventBuffer buffer)
            {
                m_Buffer = buffer.m_Buffer.IsCreated ? (InputEvent*)buffer.m_Buffer.GetUnsafePtr() : null;
                m_EventCount = buffer.m_EventCount;
                m_Current = null;
                m_CurrentIndex = -1;
            }

            public InputEventPtr Current => new InputEventPtr(m_Current);
            object IEnumerator.Current => Current;

            public bool MoveNext()
            {
                if (m_Buffer == null || m_CurrentIndex + 1 >= m_EventCount)
                {
                    m_Current = null;
                    return false;
                }
                m_CurrentIndex++;
                m_Current = m_CurrentIndex == 0 ? m_Buffer : InputEvent.GetNextInMemory(m_Current);
                return true;
            }

            public void Reset()
            {
                m_Current = null;
                m_CurrentIndex = -1;
            }

            public void Dispose() { }
        }

        IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        public void Dispose()
        {
            if (m_WeOwnTheBuffer && m_Buffer.IsCreated)
                m_Buffer.Dispose();
            m_Buffer = default;
            m_WeOwnTheBuffer = false;
            m_EventCount = 0;
            m_SizeInBytes = 0;
        }
    }
}
