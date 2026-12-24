using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Collections
{
    public static unsafe class AllocatorManager
    {
        public const ushort FirstUserIndex = 64;
        public const ushort MaxNumCustomAllocators = 32768;
        public const int kErrorNone = 0;
        public const int kErrorBufferOverflow = -1;

        public static readonly AllocatorHandle Invalid = new AllocatorHandle { Index = 0 };
        public static readonly AllocatorHandle None = new AllocatorHandle { Index = 1 };
        public static readonly AllocatorHandle Temp = new AllocatorHandle { Index = 2 };
        public static readonly AllocatorHandle TempJob = new AllocatorHandle { Index = 3 };
        public static readonly AllocatorHandle Persistent = new AllocatorHandle { Index = 4 };
        public static readonly AllocatorHandle AudioKernel = new AllocatorHandle { Index = 5 };

        public delegate int TryFunction(IntPtr allocatorState, ref Block block);

        public interface IAllocator : IDisposable
        {
            TryFunction Function { get; }
            int Try(ref Block block);
            AllocatorHandle Handle { get; set; }
            Allocator ToAllocator { get; }
            bool IsCustomAllocator { get; }
            bool IsAutoDispose => false;
        }

        public struct BlockHandle
        {
            public ushort Value;
        }

        public struct Range : IDisposable
        {
            public IntPtr Pointer;
            public int Items;
            public AllocatorHandle Allocator;

            public void Dispose()
            {
                var block = new Block
                {
                    Range = this,
                    BytesPerItem = 0,
                    AllocatedItems = 0,
                    Log2Alignment = 0,
                };
                block.Range.Items = 0;
                block.Dispose();
                Pointer = IntPtr.Zero;
                Items = 0;
            }
        }

        public struct Block : IDisposable
        {
            public Range Range;
            public int BytesPerItem;
            public int AllocatedItems;
            public byte Log2Alignment;
            public byte Padding0;
            public ushort Padding1;
            public uint Padding2;

            public long Bytes => (long)BytesPerItem * Range.Items;
            public long AllocatedBytes => (long)BytesPerItem * AllocatedItems;

            public int Alignment
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => 1 << Log2Alignment;
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                set => Log2Alignment = (byte)(32 - BitMath.LeadingZeroCount((uint)Math.Max(1, value) - 1u));
            }

            public void Dispose()
            {
                TryFree();
            }

            public int TryAllocate()
            {
                Range.Pointer = IntPtr.Zero;
                return AllocatorManager.Try(ref this);
            }

            public int TryFree()
            {
                Range.Items = 0;
                return AllocatorManager.Try(ref this);
            }

            public void Allocate()
            {
                int err = TryAllocate();
                if (err != kErrorNone)
                    throw new InvalidOperationException($"AllocatorManager.Block.Allocate failed with error {err}.");
            }

            public void Free()
            {
                int err = TryFree();
                if (err != kErrorNone)
                    throw new InvalidOperationException($"AllocatorManager.Block.Free failed with error {err}.");
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct AllocatorHandle : IAllocator, IEquatable<AllocatorHandle>, IComparable<AllocatorHandle>
        {
            public ushort Index;
            public ushort Version;

            public int Value
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => ((int)Version << 16) | Index;
            }

            public Allocator ToAllocator
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (Allocator)(uint)Value;
            }

            internal bool IsValid
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => Index > AllocatorManager.None.Index;
            }

            public bool IsCustomAllocator
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => Index >= FirstUserIndex;
            }

            public bool IsAutoDispose
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => IsCustomAllocator && GetSlotIsAutoDispose(Index, Version);
            }

            public TryFunction Function => IsCustomAllocator ? GetSlotFunction(Index, Version) : null;

            public AllocatorHandle Handle
            {
                get => this;
                set => this = value;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static implicit operator AllocatorHandle(Allocator a) => new AllocatorHandle
            {
                Index = (ushort)((uint)a & 0xFFFFu),
                Version = (ushort)((uint)a >> 16),
            };

            public int TryAllocateBlock<T>(out Block block, int items) where T : unmanaged
            {
                block = new Block
                {
                    Range = new Range { Allocator = this, Items = items, Pointer = IntPtr.Zero },
                    BytesPerItem = sizeof(T),
                    Alignment = UnsafeUtility.AlignOf<T>(),
                };
                return Try(ref block);
            }

            public Block AllocateBlock<T>(int items) where T : unmanaged
            {
                int err = TryAllocateBlock<T>(out Block block, items);
                if (err != kErrorNone)
                    throw new InvalidOperationException($"Failed to allocate block of {items} x {typeof(T).Name} (error {err}).");
                return block;
            }

            public int Try(ref Block block)
            {
                block.Range.Allocator = this;
                return AllocatorManager.Try(ref block);
            }

            public void Dispose() { }

            public override bool Equals(object obj)
            {
                if (obj is AllocatorHandle h) return Value == h.Value;
                if (obj is Allocator a) return ToAllocator == a;
                return false;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Equals(AllocatorHandle other) => Value == other.Value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public bool Equals(Allocator other) => ToAllocator == other;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public override int GetHashCode() => Value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int CompareTo(AllocatorHandle other) => Value.CompareTo(other.Value);

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool operator ==(AllocatorHandle lhs, AllocatorHandle rhs) => lhs.Value == rhs.Value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool operator !=(AllocatorHandle lhs, AllocatorHandle rhs) => lhs.Value != rhs.Value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool operator <(AllocatorHandle lhs, AllocatorHandle rhs) => lhs.Value < rhs.Value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool operator >(AllocatorHandle lhs, AllocatorHandle rhs) => lhs.Value > rhs.Value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool operator <=(AllocatorHandle lhs, AllocatorHandle rhs) => lhs.Value <= rhs.Value;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool operator >=(AllocatorHandle lhs, AllocatorHandle rhs) => lhs.Value >= rhs.Value;
        }

        private struct CustomSlot
        {
            public TryFunction Function;
            public IntPtr State;
            public ushort Version;
            public bool InUse;
            public bool IsAutoDispose;
        }

        private static readonly object s_Lock = new object();
        private static CustomSlot[] s_Slots;
        private static int s_NextSearchIndex;

        private static void EnsureSlots()
        {
            if (s_Slots == null)
            {
                lock (s_Lock)
                {
                    s_Slots ??= new CustomSlot[MaxNumCustomAllocators];
                }
            }
        }

        private static bool GetSlotIsAutoDispose(ushort index, ushort version)
        {
            var slots = s_Slots;
            int idx = index - FirstUserIndex;
            if (slots == null || (uint)idx >= (uint)slots.Length) return false;
            ref CustomSlot slot = ref slots[idx];
            return slot.InUse && slot.Version == version && slot.IsAutoDispose;
        }

        private static TryFunction GetSlotFunction(ushort index, ushort version)
        {
            var slots = s_Slots;
            int idx = index - FirstUserIndex;
            if (slots == null || (uint)idx >= (uint)slots.Length) return null;
            ref CustomSlot slot = ref slots[idx];
            return (slot.InUse && slot.Version == version) ? slot.Function : null;
        }

        public static void Initialize()
        {
            EnsureSlots();
        }

        public static void Shutdown()
        {
            lock (s_Lock)
            {
                if (s_Slots != null)
                {
                    Array.Clear(s_Slots, 0, s_Slots.Length);
                    s_NextSearchIndex = 0;
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static AllocatorHandle ConvertToAllocatorHandle(Allocator a) => (AllocatorHandle)a;

        public static int Try(ref Block block)
        {
            ushort index = block.Range.Allocator.Index;
            if (index < FirstUserIndex)
            {
                return TryBuiltIn(ref block);
            }

            var slots = s_Slots;
            int slotIdx = index - FirstUserIndex;
            if (slots == null || (uint)slotIdx >= (uint)slots.Length)
                return kErrorBufferOverflow;

            ref CustomSlot slot = ref slots[slotIdx];
            TryFunction fn = slot.Function;
            IntPtr state = slot.State;
            if (!slot.InUse || slot.Version != block.Range.Allocator.Version || fn == null)
                return kErrorBufferOverflow;

            return fn(state, ref block);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int TryBuiltIn(ref Block block)
        {
            Allocator alloc = block.Range.Allocator.ToAllocator;
            if (alloc <= Allocator.None)
            {
                if (block.Range.Pointer != IntPtr.Zero && block.Range.Items == 0)
                {
                    block.Range.Pointer = IntPtr.Zero;
                    block.AllocatedItems = 0;
                    return kErrorNone;
                }
                return kErrorBufferOverflow;
            }

            if (block.Range.Pointer == IntPtr.Zero)
            {
                if (block.Range.Items == 0)
                {
                    block.AllocatedItems = 0;
                    return kErrorNone;
                }
                long bytes = block.Bytes;
                int align = Math.Max(1, block.Alignment);
                void* ptr = UnsafeUtility.MallocTracked(bytes, align, alloc, 0);
                if (ptr == null)
                    return kErrorBufferOverflow;
                block.Range.Pointer = (IntPtr)ptr;
                block.AllocatedItems = block.Range.Items;
                return kErrorNone;
            }

            if (block.Range.Items == 0)
            {
                UnsafeUtility.FreeTracked((void*)block.Range.Pointer, alloc);
                block.Range.Pointer = IntPtr.Zero;
                block.AllocatedItems = 0;
                return kErrorNone;
            }

            // Reallocate
            long newBytes = block.Bytes;
            long oldBytes = block.AllocatedBytes;
            int newAlign = Math.Max(1, block.Alignment);
            void* newPtr = UnsafeUtility.MallocTracked(newBytes, newAlign, alloc, 0);
            if (newPtr == null)
                return kErrorBufferOverflow;
            long copyBytes = Math.Min(oldBytes, newBytes);
            if (copyBytes > 0)
                UnsafeUtility.MemCpy(newPtr, (void*)block.Range.Pointer, copyBytes);
            UnsafeUtility.FreeTracked((void*)block.Range.Pointer, alloc);
            block.Range.Pointer = (IntPtr)newPtr;
            block.AllocatedItems = block.Range.Items;
            return kErrorNone;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void* Allocate(AllocatorHandle handle, int itemSizeInBytes, int alignmentInBytes, int items = 1)
        {
            if (items == 0) return null;
            if (handle.Index < FirstUserIndex)
            {
                Allocator alloc = handle.ToAllocator;
                if (alloc <= Allocator.None) return null;
                return UnsafeUtility.MallocTracked((long)itemSizeInBytes * items, Math.Max(1, alignmentInBytes), alloc, 0);
            }

            var block = new Block
            {
                Range = new Range { Allocator = handle, Items = items, Pointer = IntPtr.Zero },
                BytesPerItem = itemSizeInBytes,
                Alignment = alignmentInBytes,
            };
            int err = Try(ref block);
            if (err != kErrorNone)
                throw new InvalidOperationException($"AllocatorManager.Allocate failed with error {err}.");
            return (void*)block.Range.Pointer;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T* Allocate<T>(AllocatorHandle handle, int items = 1) where T : unmanaged
            => (T*)Allocate(handle, sizeof(T), UnsafeUtility.AlignOf<T>(), items);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void* Allocate<T>(this ref T t, int sizeOf, int alignOf, int items = 1)
            where T : unmanaged, IAllocator
        {
            var block = new Block
            {
                Range = new Range { Allocator = t.Handle, Items = items, Pointer = IntPtr.Zero },
                BytesPerItem = sizeOf,
                Alignment = alignOf,
            };
            int err = t.Try(ref block);
            if (err != kErrorNone)
                throw new InvalidOperationException($"IAllocator.Allocate failed with error {err}.");
            return (void*)block.Range.Pointer;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Free(AllocatorHandle handle, void* pointer)
        {
            if (pointer == null) return;
            if (handle.Index < FirstUserIndex)
            {
                Allocator alloc = handle.ToAllocator;
                if (alloc > Allocator.None)
                    UnsafeUtility.FreeTracked(pointer, alloc);
                return;
            }
            var block = new Block
            {
                Range = new Range { Allocator = handle, Items = 0, Pointer = (IntPtr)pointer },
                BytesPerItem = 1,
                AllocatedItems = 1,
                Log2Alignment = 0,
            };
            Try(ref block);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Free(AllocatorHandle handle, void* pointer, int itemSizeInBytes, int alignmentInBytes, int items = 1)
        {
            if (pointer == null) return;
            if (handle.Index < FirstUserIndex)
            {
                Allocator alloc = handle.ToAllocator;
                if (alloc > Allocator.None)
                    UnsafeUtility.FreeTracked(pointer, alloc);
                return;
            }
            var block = new Block
            {
                Range = new Range { Allocator = handle, Items = 0, Pointer = (IntPtr)pointer },
                BytesPerItem = itemSizeInBytes,
                AllocatedItems = items,
                Alignment = alignmentInBytes,
            };
            Try(ref block);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Free<T>(AllocatorHandle handle, T* pointer, int items = 1) where T : unmanaged
            => Free(handle, pointer, sizeof(T), UnsafeUtility.AlignOf<T>(), items);

        public static void Register<T>(this ref T t, bool IsAutoDispose = false, bool isGlobal = false, int globalIndex = 0)
            where T : unmanaged, IAllocator
        {
            EnsureSlots();
            lock (s_Lock)
            {
                int slotIdx = -1;
                if (isGlobal)
                {
                    if ((uint)globalIndex >= MaxNumCustomAllocators)
                        throw new ArgumentOutOfRangeException(nameof(globalIndex));
                    slotIdx = globalIndex;
                }
                else
                {
                    for (int n = 0; n < MaxNumCustomAllocators; n++)
                    {
                        int cand = (s_NextSearchIndex + n) % MaxNumCustomAllocators;
                        if (!s_Slots[cand].InUse)
                        {
                            slotIdx = cand;
                            s_NextSearchIndex = (cand + 1) % MaxNumCustomAllocators;
                            break;
                        }
                    }
                }

                if (slotIdx < 0)
                    throw new InvalidOperationException("AllocatorManager custom allocator table is full.");

                ref CustomSlot slot = ref s_Slots[slotIdx];
                ushort ver = (ushort)(slot.Version + 1);
                if (ver == 0) ver = 1;
                slot.Version = ver;
                slot.InUse = true;
                slot.IsAutoDispose = IsAutoDispose;
                slot.State = (IntPtr)UnsafeUtility.AddressOf(ref t);
                slot.Function = t.Function;

                t.Handle = new AllocatorHandle
                {
                    Index = (ushort)(FirstUserIndex + slotIdx),
                    Version = ver,
                };
            }
        }

        public static void Unregister<T>(this ref T t) where T : unmanaged, IAllocator
        {
            UnmanagedUnregister(ref t);
        }

        public static void UnmanagedUnregister<T>(this ref T t) where T : unmanaged, IAllocator
        {
            var handle = t.Handle;
            if (!handle.IsCustomAllocator) return;
            var slots = s_Slots;
            int slotIdx = handle.Index - FirstUserIndex;
            if (slots == null || (uint)slotIdx >= (uint)slots.Length) return;

            lock (s_Lock)
            {
                ref CustomSlot slot = ref slots[slotIdx];
                if (slot.InUse && slot.Version == handle.Version)
                {
                    slot.InUse = false;
                    slot.Function = null;
                    slot.State = IntPtr.Zero;
                    slot.IsAutoDispose = false;
                }
            }
            t.Handle = Invalid;
        }
    }

    public unsafe struct AllocatorHelper<T> : IDisposable where T : unmanaged, AllocatorManager.IAllocator
    {
        [NativeDisableUnsafePtrRestriction]
        private T* m_allocator;
        private AllocatorManager.AllocatorHandle m_backingAllocator;

        public ref T Allocator
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref *m_allocator;
        }

        public AllocatorHelper(AllocatorManager.AllocatorHandle backingAllocator, bool isGlobal = false, int globalIndex = 0)
        {
            m_backingAllocator = backingAllocator;
            m_allocator = AllocatorManager.Allocate<T>(backingAllocator, 1);
            if (m_allocator == null)
                throw new InvalidOperationException($"Failed to allocate custom allocator {typeof(T).Name} using backing allocator {backingAllocator.ToAllocator}.");
            UnsafeUtility.MemClear(m_allocator, sizeof(T));
            try
            {
                AllocatorManager.Register(ref *m_allocator, m_allocator->IsAutoDispose, isGlobal, globalIndex);
            }
            catch
            {
                AllocatorManager.Free(backingAllocator, m_allocator, 1);
                m_allocator = null;
                throw;
            }
        }

        public void Dispose()
        {
            if (m_allocator != null)
            {
                AllocatorManager.Unregister(ref *m_allocator);
                AllocatorManager.Free(m_backingAllocator, m_allocator, 1);
                m_allocator = null;
            }
        }
    }
}
