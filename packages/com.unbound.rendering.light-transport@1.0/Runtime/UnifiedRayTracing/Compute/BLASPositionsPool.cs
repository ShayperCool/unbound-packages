using System;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    internal sealed class BLASPositionsPool : IDisposable
    {
        private BlockAllocator m_Allocator;
        private GraphicsBuffer m_PositionsBuffer;
        private bool m_Disposed;

        public GraphicsBuffer VertexBuffer => m_PositionsBuffer;

        public BLASPositionsPool(int initialVertexCapacity = 65536)
        {
            int cap = Math.Max(256, initialVertexCapacity);
            m_Allocator = new BlockAllocator();
            m_Allocator.Initialize(cap);
            m_PositionsBuffer = GraphicsHelpers.AllocateStructuredBuffer(cap, sizeof(float) * 3);
        }

        public BlockAllocator.Allocation Allocate(int vertexCount)
        {
            if (vertexCount <= 0)
                return BlockAllocator.Allocation.Invalid;

            BlockAllocator.Allocation alloc = m_Allocator.Allocate(vertexCount);
            if (!alloc.valid)
            {
                alloc = m_Allocator.GrowAndAllocate(vertexCount, out int _, out int newCap);
                if (alloc.valid)
                {
                    m_PositionsBuffer?.Dispose();
                    m_PositionsBuffer = GraphicsHelpers.AllocateStructuredBuffer(newCap, sizeof(float) * 3);
                }
            }
            return alloc;
        }

        public void Free(in BlockAllocator.Allocation allocation)
        {
            m_Allocator.FreeAllocation(in allocation);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            m_PositionsBuffer?.Dispose();
            m_PositionsBuffer = null;
            m_Allocator.Dispose();
        }
    }
}
