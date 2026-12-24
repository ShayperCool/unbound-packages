using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal sealed class PersistentGpuArray<Tstruct> : IDisposable where Tstruct : unmanaged
    {
        private NativeArray<Tstruct> m_CpuBuffer;
        private GraphicsBuffer m_GpuBuffer;
        private BlockAllocator m_Allocator;
        private int m_Capacity;
        private int m_DirtyMin;
        private int m_DirtyMax;
        private bool m_BufferRecreated;
        private bool m_Disposed;

        public int Capacity => m_Capacity;

        public PersistentGpuArray(int initialCapacity)
        {
            int cap = initialCapacity > 0 ? initialCapacity : 16;
            m_Capacity = cap;
            m_CpuBuffer = new NativeArray<Tstruct>(cap, Allocator.Persistent);
            m_GpuBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, cap, UnsafeUtility.SizeOf<Tstruct>());
            m_Allocator = new BlockAllocator();
            m_Allocator.Initialize(cap);
            m_DirtyMin = int.MaxValue;
            m_DirtyMax = -1;
            m_BufferRecreated = true;
        }

        public BlockAllocator.Allocation Add(in Tstruct element)
        {
            BlockAllocator.Allocation alloc = m_Allocator.Allocate(1);
            if (!alloc.valid)
            {
                int newCap = Math.Max(m_Capacity * 2, m_Capacity + 16);
                Grow(newCap);
                alloc = m_Allocator.Allocate(1);
            }
            Set(alloc.block.offset, in element);
            return alloc;
        }

        public void Remove(in BlockAllocator.Allocation alloc)
        {
            if (!alloc.valid)
                return;
            m_Allocator.FreeAllocation(in alloc);
        }

        public void Set(int index, in Tstruct element)
        {
            m_CpuBuffer[index] = element;
            if (index < m_DirtyMin) m_DirtyMin = index;
            if (index > m_DirtyMax) m_DirtyMax = index;
        }

        public ref Tstruct GetRef(int index)
        {
            unsafe
            {
                return ref *((Tstruct*)m_CpuBuffer.GetUnsafePtr() + index);
            }
        }

        public Tstruct Get(int index)
        {
            return m_CpuBuffer[index];
        }

        public void MarkDirty(int index)
        {
            if (index < m_DirtyMin) m_DirtyMin = index;
            if (index > m_DirtyMax) m_DirtyMax = index;
        }

        public void SyncToGpu(CommandBuffer cmd = null)
        {
            if (m_Disposed || m_GpuBuffer == null)
                return;

            if (m_BufferRecreated)
            {
                if (cmd != null)
                    cmd.SetBufferData(m_GpuBuffer, m_CpuBuffer);
                else
                    m_GpuBuffer.SetData(m_CpuBuffer);
                m_BufferRecreated = false;
                m_DirtyMin = int.MaxValue;
                m_DirtyMax = -1;
                return;
            }

            if (m_DirtyMax >= m_DirtyMin)
            {
                int count = m_DirtyMax - m_DirtyMin + 1;
                if (cmd != null)
                    cmd.SetBufferData(m_GpuBuffer, m_CpuBuffer, m_DirtyMin, m_DirtyMin, count);
                else
                    m_GpuBuffer.SetData(m_CpuBuffer, m_DirtyMin, m_DirtyMin, count);
                m_DirtyMin = int.MaxValue;
                m_DirtyMax = -1;
            }
        }

        public GraphicsBuffer GetGpuBuffer()
        {
            return m_GpuBuffer;
        }

        private void Grow(int newCapacity)
        {
            var nextCpu = new NativeArray<Tstruct>(newCapacity, Allocator.Persistent);
            NativeArray<Tstruct>.Copy(m_CpuBuffer, nextCpu, m_Capacity);
            m_CpuBuffer.Dispose();
            m_CpuBuffer = nextCpu;

            m_GpuBuffer?.Dispose();
            m_GpuBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, newCapacity, UnsafeUtility.SizeOf<Tstruct>());
            m_Allocator.Grow(newCapacity);
            m_Capacity = newCapacity;
            m_BufferRecreated = true;
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;

            if (m_GpuBuffer != null)
            {
                m_GpuBuffer.Dispose();
                m_GpuBuffer = null;
            }
            if (m_CpuBuffer.IsCreated)
                m_CpuBuffer.Dispose();
            m_Allocator.Dispose();
        }
    }
}
