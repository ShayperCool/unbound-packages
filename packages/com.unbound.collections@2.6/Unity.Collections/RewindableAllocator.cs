using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Collections
{
    public unsafe struct RewindableAllocator : AllocatorManager.IAllocator
    {
        private struct MemoryBlock
        {
            public byte* Pointer;
            public long Bytes;
            public long Current;
            public int AllocCount;
        }

        private const int MaxBlocks = 64;

        private static readonly AllocatorManager.TryFunction s_TryFunction = TryStatic;

        [NativeDisableUnsafePtrRestriction]
        private MemoryBlock* m_Blocks;
        private int m_BlockCount;
        private int m_LastBlock;
        private int m_InitialSizeInBytes;
        private AllocatorManager.AllocatorHandle m_Handle;
        private byte m_EnableBlockFree;
        private byte m_IsInitialized;
        private int m_SpinLock;

        public AllocatorManager.TryFunction Function => s_TryFunction;

        public AllocatorManager.AllocatorHandle Handle
        {
            get => m_Handle;
            set => m_Handle = value;
        }

        public Allocator ToAllocator => m_Handle.ToAllocator;

        public bool IsCustomAllocator => m_Handle.IsCustomAllocator;

        public bool IsAutoDispose => true;

        public int InitialSizeInBytes => m_InitialSizeInBytes;

        public int BlocksAllocated => m_BlockCount;

        public bool EnableBlockFree
        {
            get => m_EnableBlockFree != 0;
            set => m_EnableBlockFree = value ? (byte)1 : (byte)0;
        }

        public void Initialize(int initialSizeInBytes, bool enableBlockFree = false)
        {
            if (m_IsInitialized != 0)
                Dispose();

            m_InitialSizeInBytes = Math.Max(64, initialSizeInBytes);
            m_EnableBlockFree = enableBlockFree ? (byte)1 : (byte)0;
            m_Blocks = (MemoryBlock*)UnsafeUtility.MallocTracked(sizeof(MemoryBlock) * MaxBlocks, UnsafeUtility.AlignOf<MemoryBlock>(), Unity.Collections.Allocator.Persistent, 0);
            UnsafeUtility.MemClear(m_Blocks, sizeof(MemoryBlock) * MaxBlocks);

            m_Blocks[0].Pointer = (byte*)UnsafeUtility.MallocTracked(m_InitialSizeInBytes, 64, Unity.Collections.Allocator.Persistent, 0);
            m_Blocks[0].Bytes = m_InitialSizeInBytes;
            m_Blocks[0].Current = 0;
            m_Blocks[0].AllocCount = 0;
            m_BlockCount = 1;
            m_LastBlock = 0;
            m_SpinLock = 0;
            m_IsInitialized = 1;
        }

        public void Rewind()
        {
            if (m_IsInitialized == 0 || m_Blocks == null) return;
            AcquireLock();
            try
            {
                // Free overflow blocks beyond the initial block to avoid unbounded retention
                for (int i = 1; i < m_BlockCount; i++)
                {
                    if (m_Blocks[i].Pointer != null)
                    {
                        UnsafeUtility.FreeTracked(m_Blocks[i].Pointer, Unity.Collections.Allocator.Persistent);
                        m_Blocks[i] = default;
                    }
                }
                if (m_BlockCount > 0)
                {
                    m_Blocks[0].Current = 0;
                    m_Blocks[0].AllocCount = 0;
                    m_BlockCount = 1;
                    m_LastBlock = 0;
                }
            }
            finally
            {
                ReleaseLock();
            }
        }

        public void Dispose()
        {
            if (m_IsInitialized == 0) return;
            if (m_Blocks != null)
            {
                for (int i = 0; i < m_BlockCount; i++)
                {
                    if (m_Blocks[i].Pointer != null)
                    {
                        UnsafeUtility.FreeTracked(m_Blocks[i].Pointer, Unity.Collections.Allocator.Persistent);
                        m_Blocks[i].Pointer = null;
                    }
                }
                UnsafeUtility.FreeTracked(m_Blocks, Unity.Collections.Allocator.Persistent);
                m_Blocks = null;
            }
            m_BlockCount = 0;
            m_LastBlock = 0;
            m_IsInitialized = 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void AcquireLock()
        {
            while (Interlocked.Exchange(ref m_SpinLock, 1) != 0)
            {
                Thread.SpinWait(1);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ReleaseLock()
        {
            Volatile.Write(ref m_SpinLock, 0);
        }

        private byte* BumpAllocate(long bytes, int alignment)
        {
            if (bytes <= 0) bytes = 1;
            int align = Math.Max(16, alignment);

            // Fast lock-free bump only when block-free tracking is disabled (zero race with Free)
            if (m_EnableBlockFree == 0)
            {
                int idx = Volatile.Read(ref m_LastBlock);
                if (idx >= 0)
                {
                    ref MemoryBlock blk = ref m_Blocks[idx];
                    while (true)
                    {
                        long cur = Volatile.Read(ref blk.Current);
                        ulong rawAddr = (ulong)blk.Pointer + (ulong)cur;
                        ulong alignedAddr = CollectionHelper.Align(rawAddr, (ulong)align);
                        long next = (long)(alignedAddr - (ulong)blk.Pointer) + bytes;
                        if (next > blk.Bytes) break;
                        if (Interlocked.CompareExchange(ref blk.Current, next, cur) == cur)
                            return (byte*)alignedAddr;
                    }
                }
            }

            // Slow path (and EnableBlockFree path): serialized under spinlock, still using CAS on existing blocks
            AcquireLock();
            try
            {
                int curIdx = Volatile.Read(ref m_LastBlock);
                if (curIdx >= 0 && curIdx < m_BlockCount)
                {
                    ref MemoryBlock blk = ref m_Blocks[curIdx];
                    while (true)
                    {
                        long cur = Volatile.Read(ref blk.Current);
                        ulong rawAddr = (ulong)blk.Pointer + (ulong)cur;
                        ulong alignedAddr = CollectionHelper.Align(rawAddr, (ulong)align);
                        long next = (long)(alignedAddr - (ulong)blk.Pointer) + bytes;
                        if (next > blk.Bytes) break;
                        if (Interlocked.CompareExchange(ref blk.Current, next, cur) == cur)
                        {
                            if (m_EnableBlockFree != 0)
                                blk.AllocCount++;
                            return (byte*)alignedAddr;
                        }
                    }
                }

                if (m_BlockCount >= MaxBlocks)
                    return null;

                long prevSize = m_BlockCount > 0 ? m_Blocks[m_BlockCount - 1].Bytes : m_InitialSizeInBytes;
                long newSize = Math.Max(prevSize * 2, CollectionHelper.Align(bytes + align, 64));
                byte* mem = (byte*)UnsafeUtility.MallocTracked(newSize, Math.Max(64, align), Unity.Collections.Allocator.Persistent, 0);
                if (mem == null) return null;

                ulong alignedNew = CollectionHelper.Align((ulong)mem, (ulong)align);
                long used = (long)(alignedNew - (ulong)mem) + bytes;

                int newIdx = m_BlockCount;
                m_Blocks[newIdx].Pointer = mem;
                m_Blocks[newIdx].Bytes = newSize;
                m_Blocks[newIdx].Current = used;
                m_Blocks[newIdx].AllocCount = m_EnableBlockFree != 0 ? 1 : 0;
                Volatile.Write(ref m_BlockCount, newIdx + 1);
                Volatile.Write(ref m_LastBlock, newIdx);
                return (byte*)alignedNew;
            }
            finally
            {
                ReleaseLock();
            }
        }

        private void ReleaseBlockRef(byte* ptr)
        {
            if (m_EnableBlockFree == 0 || ptr == null) return;
            AcquireLock();
            try
            {
                for (int i = 0; i < m_BlockCount; i++)
                {
                    if (ptr >= m_Blocks[i].Pointer && ptr < m_Blocks[i].Pointer + m_Blocks[i].Bytes)
                    {
                        if (m_Blocks[i].AllocCount > 0 && --m_Blocks[i].AllocCount == 0)
                            Volatile.Write(ref m_Blocks[i].Current, 0);
                        break;
                    }
                }
            }
            finally
            {
                ReleaseLock();
            }
        }

        public int Try(ref AllocatorManager.Block block)
        {
            if (m_IsInitialized == 0 || m_Blocks == null)
                return AllocatorManager.kErrorBufferOverflow;

            if (block.Range.Pointer == IntPtr.Zero)
            {
                if (block.Range.Items == 0)
                {
                    block.AllocatedItems = 0;
                    return AllocatorManager.kErrorNone;
                }
                byte* ptr = BumpAllocate(block.Bytes, block.Alignment);
                if (ptr == null)
                    return AllocatorManager.kErrorBufferOverflow;
                block.Range.Pointer = (IntPtr)ptr;
                block.AllocatedItems = block.Range.Items;
                return AllocatorManager.kErrorNone;
            }

            if (block.Range.Items == 0)
            {
                ReleaseBlockRef((byte*)block.Range.Pointer);
                block.Range.Pointer = IntPtr.Zero;
                block.AllocatedItems = 0;
                return AllocatorManager.kErrorNone;
            }

            // Reallocate
            byte* oldPtr = (byte*)block.Range.Pointer;
            byte* newPtr = BumpAllocate(block.Bytes, block.Alignment);
            if (newPtr == null)
                return AllocatorManager.kErrorBufferOverflow;
            long copyBytes = Math.Min(block.AllocatedBytes, block.Bytes);
            if (copyBytes > 0)
                UnsafeUtility.MemCpy(newPtr, oldPtr, copyBytes);
            ReleaseBlockRef(oldPtr);
            block.Range.Pointer = (IntPtr)newPtr;
            block.AllocatedItems = block.Range.Items;
            return AllocatorManager.kErrorNone;
        }

        private static int TryStatic(IntPtr state, ref AllocatorManager.Block block)
        {
            return ((RewindableAllocator*)state)->Try(ref block);
        }

        public NativeArray<T> AllocateNativeArray<T>(int length) where T : unmanaged
        {
            return CollectionHelper.CreateNativeArray<T, RewindableAllocator>(length, ref this, NativeArrayOptions.UninitializedMemory);
        }

        public NativeList<T> AllocateNativeList<T>(int capacity) where T : unmanaged
        {
            return new NativeList<T>(capacity, m_Handle);
        }
    }

    public unsafe struct DoubleRewindableAllocators : IDisposable
    {
        private AllocatorHelper<RewindableAllocator> m_Allocator0;
        private AllocatorHelper<RewindableAllocator> m_Allocator1;
        private int m_ActiveIndex;
        private byte m_IsCreated;

        public bool IsCreated => m_IsCreated != 0;

        public ref RewindableAllocator Allocator
            => ref (m_ActiveIndex == 0 ? ref m_Allocator0.Allocator : ref m_Allocator1.Allocator);

        public DoubleRewindableAllocators(AllocatorManager.AllocatorHandle backingAllocator, int initialSizeInBytes)
        {
            this = default;
            Initialize(backingAllocator, initialSizeInBytes);
        }

        public void Initialize(AllocatorManager.AllocatorHandle backingAllocator, int initialSizeInBytes)
        {
            if (m_IsCreated != 0)
                Dispose();
            m_Allocator0 = new AllocatorHelper<RewindableAllocator>(backingAllocator);
            m_Allocator1 = new AllocatorHelper<RewindableAllocator>(backingAllocator);
            m_Allocator0.Allocator.Initialize(initialSizeInBytes);
            m_Allocator1.Allocator.Initialize(initialSizeInBytes);
            m_ActiveIndex = 0;
            m_IsCreated = 1;
        }

        public void Update()
        {
            if (m_IsCreated == 0) return;
            m_ActiveIndex ^= 1;
            Allocator.Rewind();
        }

        public void Dispose()
        {
            if (m_IsCreated == 0) return;
            m_Allocator0.Allocator.Dispose();
            m_Allocator1.Allocator.Dispose();
            m_Allocator0.Dispose();
            m_Allocator1.Dispose();
            m_IsCreated = 0;
        }
    }
}
