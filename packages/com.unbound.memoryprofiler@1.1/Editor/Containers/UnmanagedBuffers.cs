// MIT License - Copyright (c) 2026 Unbound Engine Contributors

using System;
using System.Globalization;
using System.Text;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.MemoryProfiler.Editor
{
    /// <summary>
    /// Compact value-type pair tracking Committed (allocated) and Resident memory in bytes.
    /// Zero-allocation arithmetic and formatting support.
    /// </summary>
    internal readonly struct MemorySize : IEquatable<MemorySize>, IComparable<MemorySize>
    {
        public readonly ulong Committed;
        public readonly ulong Resident;

        public static readonly MemorySize Zero = new MemorySize(0UL, 0UL);

        public MemorySize(ulong committed, ulong resident)
        {
            Committed = committed;
            Resident = resident;
        }

        public MemorySize(ulong committed)
        {
            Committed = committed;
            Resident = 0UL;
        }

        public static MemorySize operator +(MemorySize a, MemorySize b)
        {
            return new MemorySize(a.Committed + b.Committed, a.Resident + b.Resident);
        }

        public static MemorySize operator -(MemorySize a, MemorySize b)
        {
            ulong c = a.Committed >= b.Committed ? a.Committed - b.Committed : 0UL;
            ulong r = a.Resident >= b.Resident ? a.Resident - b.Resident : 0UL;
            return new MemorySize(c, r);
        }

        public static MemorySize Min(MemorySize a, MemorySize b)
        {
            return new MemorySize(
                a.Committed < b.Committed ? a.Committed : b.Committed,
                a.Resident < b.Resident ? a.Resident : b.Resident);
        }

        public static MemorySize Max(MemorySize a, MemorySize b)
        {
            return new MemorySize(
                a.Committed > b.Committed ? a.Committed : b.Committed,
                a.Resident > b.Resident ? a.Resident : b.Resident);
        }

        public bool Equals(MemorySize other)
        {
            return Committed == other.Committed && Resident == other.Resident;
        }

        public override bool Equals(object obj)
        {
            return obj is MemorySize other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Committed.GetHashCode() * 397) ^ Resident.GetHashCode();
            }
        }

        public int CompareTo(MemorySize other)
        {
            int cmp = Committed.CompareTo(other.Committed);
            return cmp != 0 ? cmp : Resident.CompareTo(other.Resident);
        }

        public static bool operator ==(MemorySize left, MemorySize right) => left.Equals(right);
        public static bool operator !=(MemorySize left, MemorySize right) => !left.Equals(right);

        public static string FormatBytes(ulong bytes)
        {
            if (bytes < 1024UL)
                return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            if (bytes < 1024UL * 1024UL)
                return (bytes / 1024.0).ToString("F1", CultureInfo.InvariantCulture) + " KB";
            if (bytes < 1024UL * 1024UL * 1024UL)
                return (bytes / (1024.0 * 1024.0)).ToString("F2", CultureInfo.InvariantCulture) + " MB";
            return (bytes / (1024.0 * 1024.0 * 1024.0)).ToString("F2", CultureInfo.InvariantCulture) + " GB";
        }

        public static string FormatSignedDelta(long bytes)
        {
            if (bytes == 0L)
                return "0 B";
            string sign = bytes > 0L ? "+" : "-";
            ulong abs = bytes == long.MinValue ? (ulong)long.MaxValue + 1UL : (ulong)(bytes < 0L ? -bytes : bytes);
            return sign + FormatBytes(abs);
        }

        public static void AppendFormattedBytes(StringBuilder sb, ulong bytes)
        {
            if (bytes < 1024UL)
            {
                sb.Append(bytes).Append(" B");
                return;
            }
            if (bytes < 1024UL * 1024UL)
            {
                AppendFixedTenths(sb, bytes * 10UL / 1024UL);
                sb.Append(" KB");
                return;
            }
            if (bytes < 1024UL * 1024UL * 1024UL)
            {
                AppendFixedHundredths(sb, bytes * 100UL / (1024UL * 1024UL));
                sb.Append(" MB");
                return;
            }
            AppendFixedHundredths(sb, bytes * 100UL / (1024UL * 1024UL * 1024UL));
            sb.Append(" GB");
        }

        static void AppendFixedTenths(StringBuilder sb, ulong tenths)
        {
            sb.Append(tenths / 10UL).Append('.').Append(tenths % 10UL);
        }

        static void AppendFixedHundredths(StringBuilder sb, ulong hundredths)
        {
            ulong frac = hundredths % 100UL;
            sb.Append(hundredths / 100UL).Append('.');
            if (frac < 10UL) sb.Append('0');
            sb.Append(frac);
        }

        public override string ToString()
        {
            return FormatBytes(Committed);
        }
    }

    /// <summary>
    /// Unmanaged resizable array backed by UnsafeUtility for bulk snapshot indexing without managed heap bloat.
    /// </summary>
    internal unsafe struct DynamicArray<T> : IDisposable where T : unmanaged
    {
        T* m_Buffer;
        long m_Length;
        long m_Capacity;
        Allocator m_Allocator;

        public long Length => m_Length;
        public long Capacity => m_Capacity;
        public bool IsCreated => m_Buffer != null;

        public DynamicArray(long initialCapacity, Allocator allocator = Allocator.Persistent)
        {
            m_Allocator = allocator;
            m_Length = 0;
            m_Capacity = initialCapacity > 0 ? initialCapacity : 0;
            if (m_Capacity > 0)
            {
                long byteSize = m_Capacity * UnsafeUtility.SizeOf<T>();
                m_Buffer = (T*)UnsafeUtility.Malloc(byteSize, UnsafeUtility.AlignOf<T>(), allocator);
            }
            else
            {
                m_Buffer = null;
            }
        }

        public ref T this[long index]
        {
            get
            {
                if ((ulong)index >= (ulong)m_Length)
                    throw new IndexOutOfRangeException($"Index {index} out of range [0, {m_Length}).");
                return ref m_Buffer[index];
            }
        }

        public void Add(in T value)
        {
            if (m_Length >= m_Capacity)
                Grow(m_Capacity == 0 ? 16 : m_Capacity * 2);
            m_Buffer[m_Length++] = value;
        }

        public void Resize(long newLength, bool clearNew = false)
        {
            if (newLength < 0)
                throw new ArgumentOutOfRangeException(nameof(newLength));
            if (newLength > m_Capacity)
                Grow(newLength);
            if (clearNew && newLength > m_Length)
            {
                long elemSize = UnsafeUtility.SizeOf<T>();
                UnsafeUtility.MemClear(m_Buffer + m_Length, (newLength - m_Length) * elemSize);
            }
            m_Length = newLength;
        }

        public void Clear()
        {
            m_Length = 0;
        }

        void Grow(long minCapacity)
        {
            long newCap = m_Capacity == 0 ? 16 : m_Capacity * 2;
            if (newCap < minCapacity)
                newCap = minCapacity;

            if (m_Allocator == Allocator.Invalid)
                m_Allocator = Allocator.Persistent;

            long elemSize = UnsafeUtility.SizeOf<T>();
            T* next = (T*)UnsafeUtility.Malloc(newCap * elemSize, UnsafeUtility.AlignOf<T>(), m_Allocator);
            if (m_Buffer != null)
            {
                if (m_Length > 0)
                    UnsafeUtility.MemCpy(next, m_Buffer, m_Length * elemSize);
                UnsafeUtility.Free(m_Buffer, m_Allocator);
            }
            m_Buffer = next;
            m_Capacity = newCap;
        }

        public T* GetUnsafePtr() => m_Buffer;

        public void Dispose()
        {
            if (m_Buffer != null)
            {
                UnsafeUtility.Free(m_Buffer, m_Allocator);
                m_Buffer = null;
            }
            m_Length = 0;
            m_Capacity = 0;
        }
    }

    /// <summary>
    /// Chunked unmanaged list for very large snapshot buffers (avoids giant contiguous reallocations).
    /// </summary>
    internal sealed unsafe class BlockList<T> : IDisposable where T : unmanaged
    {
        readonly int m_BlockSize;
        readonly Allocator m_Allocator;
        readonly System.Collections.Generic.List<IntPtr> m_Blocks = new System.Collections.Generic.List<IntPtr>();
        long m_Length;
        bool m_Disposed;

        public long Length => m_Length;

        public BlockList(int blockSize = 4096, Allocator allocator = Allocator.Persistent)
        {
            m_BlockSize = blockSize > 0 ? blockSize : 4096;
            m_Allocator = allocator;
        }

        public void Add(in T item)
        {
            if (m_Disposed)
                throw new ObjectDisposedException(nameof(BlockList<T>));
            long blockIdx = m_Length / m_BlockSize;
            int elemIdx = (int)(m_Length % m_BlockSize);
            while (m_Blocks.Count <= blockIdx)
            {
                void* mem = UnsafeUtility.Malloc((long)m_BlockSize * UnsafeUtility.SizeOf<T>(), UnsafeUtility.AlignOf<T>(), m_Allocator);
                m_Blocks.Add((IntPtr)mem);
            }
            ((T*)m_Blocks[(int)blockIdx])[elemIdx] = item;
            m_Length++;
        }

        public ref T this[long index]
        {
            get
            {
                if (m_Disposed)
                    throw new ObjectDisposedException(nameof(BlockList<T>));
                if ((ulong)index >= (ulong)m_Length)
                    throw new IndexOutOfRangeException();
                int blockIdx = (int)(index / m_BlockSize);
                int elemIdx = (int)(index % m_BlockSize);
                return ref ((T*)m_Blocks[blockIdx])[elemIdx];
            }
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            for (int i = 0; i < m_Blocks.Count; i++)
            {
                if (m_Blocks[i] != IntPtr.Zero)
                    UnsafeUtility.Free((void*)m_Blocks[i], m_Allocator);
            }
            m_Blocks.Clear();
            m_Length = 0;
        }
    }
}
