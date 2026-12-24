using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.Rendering.UnifiedRayTracing
{
    public struct BlockAllocator : IDisposable
    {
        public struct Block
        {
            public int offset;
            public int count;

            public static readonly Block Invalid = new Block { offset = -1, count = 0 };
        }

        public struct Allocation
        {
            public int handle;
            public Block block;

            public bool valid => handle != -1;

            public static readonly Allocation Invalid = new Allocation { handle = -1, block = Block.Invalid };
        }

        private NativeList<Block> m_FreeBlocks;
        private int m_Capacity;
        private int m_FreeElementsCount;
        private int m_NextHandle;

        public int capacity => m_Capacity;
        public int freeElementsCount => m_FreeElementsCount;
        public int freeBlocks => m_FreeBlocks.IsCreated ? m_FreeBlocks.Length : 0;

        public void Initialize(int maxElementCounts)
        {
            Dispose();

            int cap = maxElementCounts > 0 ? maxElementCounts : 0;
            m_Capacity = cap;
            m_FreeElementsCount = cap;
            m_NextHandle = 1;
            m_FreeBlocks = new NativeList<Block>(16, Allocator.Persistent);
            if (cap > 0)
                m_FreeBlocks.Add(new Block { offset = 0, count = cap });
        }

        public Allocation Allocate(int elementCounts)
        {
            if (elementCounts <= 0 || !m_FreeBlocks.IsCreated || elementCounts > m_FreeElementsCount)
                return Allocation.Invalid;

            int len = m_FreeBlocks.Length;
            for (int i = 0; i < len; i++)
            {
                Block blk = m_FreeBlocks[i];
                if (blk.count < elementCounts)
                    continue;

                var alloc = new Allocation
                {
                    handle = m_NextHandle++,
                    block = new Block { offset = blk.offset, count = elementCounts }
                };

                if (blk.count == elementCounts)
                {
                    RemoveFreeBlockAt(i);
                }
                else
                {
                    blk.offset += elementCounts;
                    blk.count -= elementCounts;
                    m_FreeBlocks[i] = blk;
                }

                m_FreeElementsCount -= elementCounts;
                return alloc;
            }

            return Allocation.Invalid;
        }

        public void FreeAllocation(in Allocation allocation)
        {
            if (!allocation.valid || allocation.block.count <= 0 || !m_FreeBlocks.IsCreated)
                return;

            Block freed = allocation.block;
            m_FreeElementsCount += freed.count;

            int len = m_FreeBlocks.Length;
            if (len == 0)
            {
                m_FreeBlocks.Add(freed);
                return;
            }

            // Binary search insertion point by offset so free list stays sorted.
            int lo = 0;
            int hi = len;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                if (m_FreeBlocks[mid].offset < freed.offset)
                    lo = mid + 1;
                else
                    hi = mid;
            }

            int idx = lo;
            bool mergeLeft = idx > 0 && (m_FreeBlocks[idx - 1].offset + m_FreeBlocks[idx - 1].count == freed.offset);
            bool mergeRight = idx < len && (freed.offset + freed.count == m_FreeBlocks[idx].offset);

            if (mergeLeft && mergeRight)
            {
                Block left = m_FreeBlocks[idx - 1];
                Block right = m_FreeBlocks[idx];
                left.count += freed.count + right.count;
                m_FreeBlocks[idx - 1] = left;
                RemoveFreeBlockAt(idx);
            }
            else if (mergeLeft)
            {
                Block left = m_FreeBlocks[idx - 1];
                left.count += freed.count;
                m_FreeBlocks[idx - 1] = left;
            }
            else if (mergeRight)
            {
                Block right = m_FreeBlocks[idx];
                right.offset = freed.offset;
                right.count += freed.count;
                m_FreeBlocks[idx] = right;
            }
            else
            {
                InsertFreeBlockAt(idx, freed);
            }
        }

        public int Grow(int newDesiredCapacity, int maxAllowedNewCapacity = int.MaxValue)
        {
            if (!m_FreeBlocks.IsCreated)
                m_FreeBlocks = new NativeList<Block>(16, Allocator.Persistent);

            int target = newDesiredCapacity > maxAllowedNewCapacity ? maxAllowedNewCapacity : newDesiredCapacity;
            if (target <= m_Capacity)
                return m_Capacity;

            int added = target - m_Capacity;
            int oldCap = m_Capacity;
            m_Capacity = target;
            m_FreeElementsCount += added;

            int len = m_FreeBlocks.Length;
            if (len > 0)
            {
                Block last = m_FreeBlocks[len - 1];
                if (last.offset + last.count == oldCap)
                {
                    last.count += added;
                    m_FreeBlocks[len - 1] = last;
                    return m_Capacity;
                }
            }

            m_FreeBlocks.Add(new Block { offset = oldCap, count = added });
            return m_Capacity;
        }

        public Allocation GrowAndAllocate(int elementCounts, out int oldCapacity, out int newCapacity)
        {
            return GrowAndAllocate(elementCounts, int.MaxValue, out oldCapacity, out newCapacity);
        }

        public Allocation GrowAndAllocate(int elementCounts, int maxAllowedNewCapacity, out int oldCapacity, out int newCapacity)
        {
            oldCapacity = m_Capacity;
            if (elementCounts <= 0)
            {
                newCapacity = m_Capacity;
                return Allocation.Invalid;
            }

            Allocation alloc = Allocate(elementCounts);
            if (alloc.valid)
            {
                newCapacity = m_Capacity;
                return alloc;
            }

            long minNeeded = (long)m_Capacity + elementCounts;
            long doubled = (long)m_Capacity * 2L;
            long desired = doubled > minNeeded ? doubled : minNeeded;
            if (desired > maxAllowedNewCapacity)
                desired = maxAllowedNewCapacity;

            newCapacity = Grow((int)desired, maxAllowedNewCapacity);
            return Allocate(elementCounts);
        }

        public Allocation[] SplitAllocation(in Allocation allocation, int count)
        {
            if (!allocation.valid || count <= 0)
                return Array.Empty<Allocation>();

            var result = new Allocation[count];
            int total = allocation.block.count;
            int baseCount = total / count;
            int remainder = total % count;
            int cursor = allocation.block.offset;

            for (int i = 0; i < count; i++)
            {
                int sz = baseCount + (i < remainder ? 1 : 0);
                result[i] = new Allocation
                {
                    handle = m_NextHandle++,
                    block = new Block { offset = cursor, count = sz }
                };
                cursor += sz;
            }

            return result;
        }

        public void Dispose()
        {
            if (m_FreeBlocks.IsCreated)
                m_FreeBlocks.Dispose();
            m_Capacity = 0;
            m_FreeElementsCount = 0;
            m_NextHandle = 0;
        }

        private unsafe void InsertFreeBlockAt(int index, Block blk)
        {
            int oldLen = m_FreeBlocks.Length;
            m_FreeBlocks.ResizeUninitialized(oldLen + 1);
            if (index < oldLen)
            {
                Block* ptr = (Block*)m_FreeBlocks.GetUnsafePtr();
                UnsafeUtility.MemMove(ptr + index + 1, ptr + index, (long)(oldLen - index) * sizeof(Block));
            }
            m_FreeBlocks[index] = blk;
        }

        private unsafe void RemoveFreeBlockAt(int index)
        {
            int oldLen = m_FreeBlocks.Length;
            int moveCount = oldLen - index - 1;
            if (moveCount > 0)
            {
                Block* ptr = (Block*)m_FreeBlocks.GetUnsafePtr();
                UnsafeUtility.MemMove(ptr + index, ptr + index + 1, (long)moveCount * sizeof(Block));
            }
            m_FreeBlocks.ResizeUninitialized(oldLen - 1);
        }
    }
}
