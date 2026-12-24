using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Unity.Collections
{
    [Serializable]
    internal struct FixedList<T, U> where T : unmanaged where U : unmanaged
    {
        internal U data;
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 32)]
    public unsafe struct FixedList32Bytes<T> :
        INativeList<T>,
        IEnumerable<T>,
        IEquatable<FixedList32Bytes<T>>,
        IEquatable<FixedList64Bytes<T>>,
        IEquatable<FixedList128Bytes<T>>,
        IEquatable<FixedList512Bytes<T>>,
        IEquatable<FixedList4096Bytes<T>>,
        IComparable<FixedList32Bytes<T>>,
        IComparable<FixedList64Bytes<T>>,
        IComparable<FixedList128Bytes<T>>,
        IComparable<FixedList512Bytes<T>>,
        IComparable<FixedList4096Bytes<T>>
        where T : unmanaged
    {
        [SerializeField] internal FixedBytes32Align8 data;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int HeaderOffset()
        {
            int align = sizeof(T) & -sizeof(T);
            if (align > 8) align = 8;
            if (align < 2) align = 2;
            return align;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int MaxCapacity() => (32 - HeaderOffset()) / sizeof(T);

        internal ushort length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return *(ushort*)p; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { fixed (void* p = &data) *(ushort*)p = value; }
        }

        internal byte* Buffer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return (byte*)p + HeaderOffset(); }
        }

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => length;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > (uint)MaxCapacity())
                    throw new IndexOutOfRangeException($"Length {value} exceeds fixed capacity {MaxCapacity()}.");
                length = (ushort)value;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MaxCapacity();
            set
            {
                if (value < 0 || value < Length || value > MaxCapacity())
                    throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => length == 0; }

        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                return ((T*)Buffer)[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                ((T*)Buffer)[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T ElementAt(int index)
        {
            if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
            return ref ((T*)Buffer)[index];
        }

        public FixedList32Bytes(in FixedList64Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList32Bytes<T>(in FixedList64Bytes<T> other) => new FixedList32Bytes<T>(in other);
        public FixedList32Bytes(in FixedList128Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList32Bytes<T>(in FixedList128Bytes<T> other) => new FixedList32Bytes<T>(in other);
        public FixedList32Bytes(in FixedList512Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList32Bytes<T>(in FixedList512Bytes<T> other) => new FixedList32Bytes<T>(in other);
        public FixedList32Bytes(in FixedList4096Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList32Bytes<T>(in FixedList4096Bytes<T> other) => new FixedList32Bytes<T>(in other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => length = 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in T item)
        {
            int len = length;
            if (len >= MaxCapacity()) throw new IndexOutOfRangeException($"FixedList capacity {MaxCapacity()} exceeded.");
            ((T*)Buffer)[len] = item;
            length = (ushort)(len + 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddNoResize(in T item) => Add(in item);

        public void AddRange(void* ptr, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            UnsafeUtility.MemCpy((T*)Buffer + len, ptr, (long)count * sizeof(T));
            length = (ushort)(len + count);
        }
        public void AddRangeNoResize(void* ptr, int count) => AddRange(ptr, count);

        public void AddReplicate(in T value, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            for (int i = 0; i < count; i++) buf[len + i] = value;
            length = (ushort)(len + count);
        }

        public void InsertRangeWithBeginEnd(int begin, int end)
        {
            int count = end - begin;
            if (count <= 0) return;
            int len = length;
            if ((uint)begin > (uint)len || len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - begin;
            if (tail > 0) UnsafeUtility.MemMove(buf + end, buf + begin, (long)tail * sizeof(T));
            length = (ushort)(len + count);
        }
        public void InsertRange(int index, int count) => InsertRangeWithBeginEnd(index, index + count);
        public void Insert(int index, in T item) { InsertRangeWithBeginEnd(index, index + 1); this[index] = item; }

        public void RemoveRange(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - (index + count);
            if (tail > 0) UnsafeUtility.MemMove(buf + index, buf + index + count, (long)tail * sizeof(T));
            length = (ushort)(len - count);
        }
        public void RemoveAt(int index) => RemoveRange(index, 1);

        public void RemoveAtSwapBack(int index)
        {
            int len = length;
            if ((uint)index >= (uint)len) throw new IndexOutOfRangeException();
            int last = len - 1;
            T* buf = (T*)Buffer;
            if (index < last) buf[index] = buf[last];
            length = (ushort)last;
        }

        public void RemoveRangeSwapBack(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            int copyFrom = Math.Max(len - count, index + count);
            int copyCount = len - copyFrom;
            T* buf = (T*)Buffer;
            if (copyCount > 0) UnsafeUtility.MemCpy(buf + index, buf + copyFrom, (long)copyCount * sizeof(T));
            length = (ushort)(len - count);
        }

        public T[] ToArray()
        {
            int len = length;
            T[] arr = new T[len];
            if (len > 0) fixed (T* p = arr) UnsafeUtility.MemCpy(p, Buffer, (long)len * sizeof(T));
            return arr;
        }

        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator)
        {
            int len = length;
            var arr = CollectionHelper.CreateNativeArray<T>(len, allocator, NativeArrayOptions.UninitializedMemory);
            if (len > 0) UnsafeUtility.MemCpy(arr.GetUnsafePtr(), Buffer, (long)len * sizeof(T));
            return arr;
        }

        public override int GetHashCode() => (int)CollectionHelper.Hash(Buffer, length * sizeof(T));

        private static int CompareBuffers(byte* a, int lenA, byte* b, int lenB)
        {
            int min = Math.Min(lenA, lenB);
            int c = UnsafeUtility.MemCmp(a, b, (long)min * sizeof(T));
            if (c != 0) return c;
            return lenA.CompareTo(lenB);
        }

        public int CompareTo(FixedList32Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList32Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList32Bytes<T> a, in FixedList32Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList32Bytes<T> a, in FixedList32Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList64Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList64Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList32Bytes<T> a, in FixedList64Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList32Bytes<T> a, in FixedList64Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList128Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList128Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList32Bytes<T> a, in FixedList128Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList32Bytes<T> a, in FixedList128Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList512Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList512Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList32Bytes<T> a, in FixedList512Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList32Bytes<T> a, in FixedList512Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList4096Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList4096Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList32Bytes<T> a, in FixedList4096Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList32Bytes<T> a, in FixedList4096Bytes<T> b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is FixedList32Bytes<T> f32) return Equals(f32);
            if (obj is FixedList64Bytes<T> f64) return Equals(f64);
            if (obj is FixedList128Bytes<T> f128) return Equals(f128);
            if (obj is FixedList512Bytes<T> f512) return Equals(f512);
            if (obj is FixedList4096Bytes<T> f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(ref this);
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            private FixedList32Bytes<T> m_List;
            private int m_Index;
            public Enumerator(ref FixedList32Bytes<T> list) { m_List = list; m_Index = -1; }
            public T Current => m_List[m_Index];
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++m_Index < m_List.Length;
            public void Reset() => m_Index = -1;
            public void Dispose() { }
        }
    }

    public static unsafe class FixedList32BytesExtensions
    {
        public static int IndexOf<T, U>(this ref FixedList32Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            T* ptr = (T*)list.Buffer;
            int len = list.Length;
            for (int i = 0; i < len; i++) if (ptr[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, U>(this ref FixedList32Bytes<T> list, U value) where T : unmanaged, IEquatable<U> => IndexOf(ref list, value) != -1;
        public static bool Remove<T, U>(this ref FixedList32Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAt(idx);
            return true;
        }
        public static bool RemoveSwapBack<T, U>(this ref FixedList32Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAtSwapBack(idx);
            return true;
        }
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 64)]
    public unsafe struct FixedList64Bytes<T> :
        INativeList<T>,
        IEnumerable<T>,
        IEquatable<FixedList32Bytes<T>>,
        IEquatable<FixedList64Bytes<T>>,
        IEquatable<FixedList128Bytes<T>>,
        IEquatable<FixedList512Bytes<T>>,
        IEquatable<FixedList4096Bytes<T>>,
        IComparable<FixedList32Bytes<T>>,
        IComparable<FixedList64Bytes<T>>,
        IComparable<FixedList128Bytes<T>>,
        IComparable<FixedList512Bytes<T>>,
        IComparable<FixedList4096Bytes<T>>
        where T : unmanaged
    {
        [SerializeField] internal FixedBytes64Align8 data;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int HeaderOffset()
        {
            int align = sizeof(T) & -sizeof(T);
            if (align > 8) align = 8;
            if (align < 2) align = 2;
            return align;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int MaxCapacity() => (64 - HeaderOffset()) / sizeof(T);

        internal ushort length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return *(ushort*)p; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { fixed (void* p = &data) *(ushort*)p = value; }
        }

        internal byte* Buffer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return (byte*)p + HeaderOffset(); }
        }

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => length;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > (uint)MaxCapacity())
                    throw new IndexOutOfRangeException($"Length {value} exceeds fixed capacity {MaxCapacity()}.");
                length = (ushort)value;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MaxCapacity();
            set
            {
                if (value < 0 || value < Length || value > MaxCapacity())
                    throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => length == 0; }

        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                return ((T*)Buffer)[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                ((T*)Buffer)[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T ElementAt(int index)
        {
            if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
            return ref ((T*)Buffer)[index];
        }

        public FixedList64Bytes(in FixedList32Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList64Bytes<T>(in FixedList32Bytes<T> other) => new FixedList64Bytes<T>(in other);
        public FixedList64Bytes(in FixedList128Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList64Bytes<T>(in FixedList128Bytes<T> other) => new FixedList64Bytes<T>(in other);
        public FixedList64Bytes(in FixedList512Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList64Bytes<T>(in FixedList512Bytes<T> other) => new FixedList64Bytes<T>(in other);
        public FixedList64Bytes(in FixedList4096Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList64Bytes<T>(in FixedList4096Bytes<T> other) => new FixedList64Bytes<T>(in other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => length = 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in T item)
        {
            int len = length;
            if (len >= MaxCapacity()) throw new IndexOutOfRangeException($"FixedList capacity {MaxCapacity()} exceeded.");
            ((T*)Buffer)[len] = item;
            length = (ushort)(len + 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddNoResize(in T item) => Add(in item);

        public void AddRange(void* ptr, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            UnsafeUtility.MemCpy((T*)Buffer + len, ptr, (long)count * sizeof(T));
            length = (ushort)(len + count);
        }
        public void AddRangeNoResize(void* ptr, int count) => AddRange(ptr, count);

        public void AddReplicate(in T value, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            for (int i = 0; i < count; i++) buf[len + i] = value;
            length = (ushort)(len + count);
        }

        public void InsertRangeWithBeginEnd(int begin, int end)
        {
            int count = end - begin;
            if (count <= 0) return;
            int len = length;
            if ((uint)begin > (uint)len || len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - begin;
            if (tail > 0) UnsafeUtility.MemMove(buf + end, buf + begin, (long)tail * sizeof(T));
            length = (ushort)(len + count);
        }
        public void InsertRange(int index, int count) => InsertRangeWithBeginEnd(index, index + count);
        public void Insert(int index, in T item) { InsertRangeWithBeginEnd(index, index + 1); this[index] = item; }

        public void RemoveRange(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - (index + count);
            if (tail > 0) UnsafeUtility.MemMove(buf + index, buf + index + count, (long)tail * sizeof(T));
            length = (ushort)(len - count);
        }
        public void RemoveAt(int index) => RemoveRange(index, 1);

        public void RemoveAtSwapBack(int index)
        {
            int len = length;
            if ((uint)index >= (uint)len) throw new IndexOutOfRangeException();
            int last = len - 1;
            T* buf = (T*)Buffer;
            if (index < last) buf[index] = buf[last];
            length = (ushort)last;
        }

        public void RemoveRangeSwapBack(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            int copyFrom = Math.Max(len - count, index + count);
            int copyCount = len - copyFrom;
            T* buf = (T*)Buffer;
            if (copyCount > 0) UnsafeUtility.MemCpy(buf + index, buf + copyFrom, (long)copyCount * sizeof(T));
            length = (ushort)(len - count);
        }

        public T[] ToArray()
        {
            int len = length;
            T[] arr = new T[len];
            if (len > 0) fixed (T* p = arr) UnsafeUtility.MemCpy(p, Buffer, (long)len * sizeof(T));
            return arr;
        }

        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator)
        {
            int len = length;
            var arr = CollectionHelper.CreateNativeArray<T>(len, allocator, NativeArrayOptions.UninitializedMemory);
            if (len > 0) UnsafeUtility.MemCpy(arr.GetUnsafePtr(), Buffer, (long)len * sizeof(T));
            return arr;
        }

        public override int GetHashCode() => (int)CollectionHelper.Hash(Buffer, length * sizeof(T));

        private static int CompareBuffers(byte* a, int lenA, byte* b, int lenB)
        {
            int min = Math.Min(lenA, lenB);
            int c = UnsafeUtility.MemCmp(a, b, (long)min * sizeof(T));
            if (c != 0) return c;
            return lenA.CompareTo(lenB);
        }

        public int CompareTo(FixedList32Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList32Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList64Bytes<T> a, in FixedList32Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList64Bytes<T> a, in FixedList32Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList64Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList64Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList64Bytes<T> a, in FixedList64Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList64Bytes<T> a, in FixedList64Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList128Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList128Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList64Bytes<T> a, in FixedList128Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList64Bytes<T> a, in FixedList128Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList512Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList512Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList64Bytes<T> a, in FixedList512Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList64Bytes<T> a, in FixedList512Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList4096Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList4096Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList64Bytes<T> a, in FixedList4096Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList64Bytes<T> a, in FixedList4096Bytes<T> b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is FixedList32Bytes<T> f32) return Equals(f32);
            if (obj is FixedList64Bytes<T> f64) return Equals(f64);
            if (obj is FixedList128Bytes<T> f128) return Equals(f128);
            if (obj is FixedList512Bytes<T> f512) return Equals(f512);
            if (obj is FixedList4096Bytes<T> f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(ref this);
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            private FixedList64Bytes<T> m_List;
            private int m_Index;
            public Enumerator(ref FixedList64Bytes<T> list) { m_List = list; m_Index = -1; }
            public T Current => m_List[m_Index];
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++m_Index < m_List.Length;
            public void Reset() => m_Index = -1;
            public void Dispose() { }
        }
    }

    public static unsafe class FixedList64BytesExtensions
    {
        public static int IndexOf<T, U>(this ref FixedList64Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            T* ptr = (T*)list.Buffer;
            int len = list.Length;
            for (int i = 0; i < len; i++) if (ptr[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, U>(this ref FixedList64Bytes<T> list, U value) where T : unmanaged, IEquatable<U> => IndexOf(ref list, value) != -1;
        public static bool Remove<T, U>(this ref FixedList64Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAt(idx);
            return true;
        }
        public static bool RemoveSwapBack<T, U>(this ref FixedList64Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAtSwapBack(idx);
            return true;
        }
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 128)]
    public unsafe struct FixedList128Bytes<T> :
        INativeList<T>,
        IEnumerable<T>,
        IEquatable<FixedList32Bytes<T>>,
        IEquatable<FixedList64Bytes<T>>,
        IEquatable<FixedList128Bytes<T>>,
        IEquatable<FixedList512Bytes<T>>,
        IEquatable<FixedList4096Bytes<T>>,
        IComparable<FixedList32Bytes<T>>,
        IComparable<FixedList64Bytes<T>>,
        IComparable<FixedList128Bytes<T>>,
        IComparable<FixedList512Bytes<T>>,
        IComparable<FixedList4096Bytes<T>>
        where T : unmanaged
    {
        [SerializeField] internal FixedBytes128Align8 data;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int HeaderOffset()
        {
            int align = sizeof(T) & -sizeof(T);
            if (align > 8) align = 8;
            if (align < 2) align = 2;
            return align;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int MaxCapacity() => (128 - HeaderOffset()) / sizeof(T);

        internal ushort length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return *(ushort*)p; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { fixed (void* p = &data) *(ushort*)p = value; }
        }

        internal byte* Buffer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return (byte*)p + HeaderOffset(); }
        }

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => length;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > (uint)MaxCapacity())
                    throw new IndexOutOfRangeException($"Length {value} exceeds fixed capacity {MaxCapacity()}.");
                length = (ushort)value;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MaxCapacity();
            set
            {
                if (value < 0 || value < Length || value > MaxCapacity())
                    throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => length == 0; }

        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                return ((T*)Buffer)[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                ((T*)Buffer)[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T ElementAt(int index)
        {
            if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
            return ref ((T*)Buffer)[index];
        }

        public FixedList128Bytes(in FixedList32Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList128Bytes<T>(in FixedList32Bytes<T> other) => new FixedList128Bytes<T>(in other);
        public FixedList128Bytes(in FixedList64Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList128Bytes<T>(in FixedList64Bytes<T> other) => new FixedList128Bytes<T>(in other);
        public FixedList128Bytes(in FixedList512Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList128Bytes<T>(in FixedList512Bytes<T> other) => new FixedList128Bytes<T>(in other);
        public FixedList128Bytes(in FixedList4096Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList128Bytes<T>(in FixedList4096Bytes<T> other) => new FixedList128Bytes<T>(in other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => length = 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in T item)
        {
            int len = length;
            if (len >= MaxCapacity()) throw new IndexOutOfRangeException($"FixedList capacity {MaxCapacity()} exceeded.");
            ((T*)Buffer)[len] = item;
            length = (ushort)(len + 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddNoResize(in T item) => Add(in item);

        public void AddRange(void* ptr, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            UnsafeUtility.MemCpy((T*)Buffer + len, ptr, (long)count * sizeof(T));
            length = (ushort)(len + count);
        }
        public void AddRangeNoResize(void* ptr, int count) => AddRange(ptr, count);

        public void AddReplicate(in T value, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            for (int i = 0; i < count; i++) buf[len + i] = value;
            length = (ushort)(len + count);
        }

        public void InsertRangeWithBeginEnd(int begin, int end)
        {
            int count = end - begin;
            if (count <= 0) return;
            int len = length;
            if ((uint)begin > (uint)len || len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - begin;
            if (tail > 0) UnsafeUtility.MemMove(buf + end, buf + begin, (long)tail * sizeof(T));
            length = (ushort)(len + count);
        }
        public void InsertRange(int index, int count) => InsertRangeWithBeginEnd(index, index + count);
        public void Insert(int index, in T item) { InsertRangeWithBeginEnd(index, index + 1); this[index] = item; }

        public void RemoveRange(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - (index + count);
            if (tail > 0) UnsafeUtility.MemMove(buf + index, buf + index + count, (long)tail * sizeof(T));
            length = (ushort)(len - count);
        }
        public void RemoveAt(int index) => RemoveRange(index, 1);

        public void RemoveAtSwapBack(int index)
        {
            int len = length;
            if ((uint)index >= (uint)len) throw new IndexOutOfRangeException();
            int last = len - 1;
            T* buf = (T*)Buffer;
            if (index < last) buf[index] = buf[last];
            length = (ushort)last;
        }

        public void RemoveRangeSwapBack(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            int copyFrom = Math.Max(len - count, index + count);
            int copyCount = len - copyFrom;
            T* buf = (T*)Buffer;
            if (copyCount > 0) UnsafeUtility.MemCpy(buf + index, buf + copyFrom, (long)copyCount * sizeof(T));
            length = (ushort)(len - count);
        }

        public T[] ToArray()
        {
            int len = length;
            T[] arr = new T[len];
            if (len > 0) fixed (T* p = arr) UnsafeUtility.MemCpy(p, Buffer, (long)len * sizeof(T));
            return arr;
        }

        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator)
        {
            int len = length;
            var arr = CollectionHelper.CreateNativeArray<T>(len, allocator, NativeArrayOptions.UninitializedMemory);
            if (len > 0) UnsafeUtility.MemCpy(arr.GetUnsafePtr(), Buffer, (long)len * sizeof(T));
            return arr;
        }

        public override int GetHashCode() => (int)CollectionHelper.Hash(Buffer, length * sizeof(T));

        private static int CompareBuffers(byte* a, int lenA, byte* b, int lenB)
        {
            int min = Math.Min(lenA, lenB);
            int c = UnsafeUtility.MemCmp(a, b, (long)min * sizeof(T));
            if (c != 0) return c;
            return lenA.CompareTo(lenB);
        }

        public int CompareTo(FixedList32Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList32Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList128Bytes<T> a, in FixedList32Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList128Bytes<T> a, in FixedList32Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList64Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList64Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList128Bytes<T> a, in FixedList64Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList128Bytes<T> a, in FixedList64Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList128Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList128Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList128Bytes<T> a, in FixedList128Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList128Bytes<T> a, in FixedList128Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList512Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList512Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList128Bytes<T> a, in FixedList512Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList128Bytes<T> a, in FixedList512Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList4096Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList4096Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList128Bytes<T> a, in FixedList4096Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList128Bytes<T> a, in FixedList4096Bytes<T> b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is FixedList32Bytes<T> f32) return Equals(f32);
            if (obj is FixedList64Bytes<T> f64) return Equals(f64);
            if (obj is FixedList128Bytes<T> f128) return Equals(f128);
            if (obj is FixedList512Bytes<T> f512) return Equals(f512);
            if (obj is FixedList4096Bytes<T> f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(ref this);
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            private FixedList128Bytes<T> m_List;
            private int m_Index;
            public Enumerator(ref FixedList128Bytes<T> list) { m_List = list; m_Index = -1; }
            public T Current => m_List[m_Index];
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++m_Index < m_List.Length;
            public void Reset() => m_Index = -1;
            public void Dispose() { }
        }
    }

    public static unsafe class FixedList128BytesExtensions
    {
        public static int IndexOf<T, U>(this ref FixedList128Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            T* ptr = (T*)list.Buffer;
            int len = list.Length;
            for (int i = 0; i < len; i++) if (ptr[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, U>(this ref FixedList128Bytes<T> list, U value) where T : unmanaged, IEquatable<U> => IndexOf(ref list, value) != -1;
        public static bool Remove<T, U>(this ref FixedList128Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAt(idx);
            return true;
        }
        public static bool RemoveSwapBack<T, U>(this ref FixedList128Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAtSwapBack(idx);
            return true;
        }
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 512)]
    public unsafe struct FixedList512Bytes<T> :
        INativeList<T>,
        IEnumerable<T>,
        IEquatable<FixedList32Bytes<T>>,
        IEquatable<FixedList64Bytes<T>>,
        IEquatable<FixedList128Bytes<T>>,
        IEquatable<FixedList512Bytes<T>>,
        IEquatable<FixedList4096Bytes<T>>,
        IComparable<FixedList32Bytes<T>>,
        IComparable<FixedList64Bytes<T>>,
        IComparable<FixedList128Bytes<T>>,
        IComparable<FixedList512Bytes<T>>,
        IComparable<FixedList4096Bytes<T>>
        where T : unmanaged
    {
        [SerializeField] internal FixedBytes512Align8 data;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int HeaderOffset()
        {
            int align = sizeof(T) & -sizeof(T);
            if (align > 8) align = 8;
            if (align < 2) align = 2;
            return align;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int MaxCapacity() => (512 - HeaderOffset()) / sizeof(T);

        internal ushort length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return *(ushort*)p; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { fixed (void* p = &data) *(ushort*)p = value; }
        }

        internal byte* Buffer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return (byte*)p + HeaderOffset(); }
        }

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => length;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > (uint)MaxCapacity())
                    throw new IndexOutOfRangeException($"Length {value} exceeds fixed capacity {MaxCapacity()}.");
                length = (ushort)value;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MaxCapacity();
            set
            {
                if (value < 0 || value < Length || value > MaxCapacity())
                    throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => length == 0; }

        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                return ((T*)Buffer)[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                ((T*)Buffer)[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T ElementAt(int index)
        {
            if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
            return ref ((T*)Buffer)[index];
        }

        public FixedList512Bytes(in FixedList32Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList512Bytes<T>(in FixedList32Bytes<T> other) => new FixedList512Bytes<T>(in other);
        public FixedList512Bytes(in FixedList64Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList512Bytes<T>(in FixedList64Bytes<T> other) => new FixedList512Bytes<T>(in other);
        public FixedList512Bytes(in FixedList128Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList512Bytes<T>(in FixedList128Bytes<T> other) => new FixedList512Bytes<T>(in other);
        public FixedList512Bytes(in FixedList4096Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList512Bytes<T>(in FixedList4096Bytes<T> other) => new FixedList512Bytes<T>(in other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => length = 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in T item)
        {
            int len = length;
            if (len >= MaxCapacity()) throw new IndexOutOfRangeException($"FixedList capacity {MaxCapacity()} exceeded.");
            ((T*)Buffer)[len] = item;
            length = (ushort)(len + 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddNoResize(in T item) => Add(in item);

        public void AddRange(void* ptr, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            UnsafeUtility.MemCpy((T*)Buffer + len, ptr, (long)count * sizeof(T));
            length = (ushort)(len + count);
        }
        public void AddRangeNoResize(void* ptr, int count) => AddRange(ptr, count);

        public void AddReplicate(in T value, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            for (int i = 0; i < count; i++) buf[len + i] = value;
            length = (ushort)(len + count);
        }

        public void InsertRangeWithBeginEnd(int begin, int end)
        {
            int count = end - begin;
            if (count <= 0) return;
            int len = length;
            if ((uint)begin > (uint)len || len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - begin;
            if (tail > 0) UnsafeUtility.MemMove(buf + end, buf + begin, (long)tail * sizeof(T));
            length = (ushort)(len + count);
        }
        public void InsertRange(int index, int count) => InsertRangeWithBeginEnd(index, index + count);
        public void Insert(int index, in T item) { InsertRangeWithBeginEnd(index, index + 1); this[index] = item; }

        public void RemoveRange(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - (index + count);
            if (tail > 0) UnsafeUtility.MemMove(buf + index, buf + index + count, (long)tail * sizeof(T));
            length = (ushort)(len - count);
        }
        public void RemoveAt(int index) => RemoveRange(index, 1);

        public void RemoveAtSwapBack(int index)
        {
            int len = length;
            if ((uint)index >= (uint)len) throw new IndexOutOfRangeException();
            int last = len - 1;
            T* buf = (T*)Buffer;
            if (index < last) buf[index] = buf[last];
            length = (ushort)last;
        }

        public void RemoveRangeSwapBack(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            int copyFrom = Math.Max(len - count, index + count);
            int copyCount = len - copyFrom;
            T* buf = (T*)Buffer;
            if (copyCount > 0) UnsafeUtility.MemCpy(buf + index, buf + copyFrom, (long)copyCount * sizeof(T));
            length = (ushort)(len - count);
        }

        public T[] ToArray()
        {
            int len = length;
            T[] arr = new T[len];
            if (len > 0) fixed (T* p = arr) UnsafeUtility.MemCpy(p, Buffer, (long)len * sizeof(T));
            return arr;
        }

        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator)
        {
            int len = length;
            var arr = CollectionHelper.CreateNativeArray<T>(len, allocator, NativeArrayOptions.UninitializedMemory);
            if (len > 0) UnsafeUtility.MemCpy(arr.GetUnsafePtr(), Buffer, (long)len * sizeof(T));
            return arr;
        }

        public override int GetHashCode() => (int)CollectionHelper.Hash(Buffer, length * sizeof(T));

        private static int CompareBuffers(byte* a, int lenA, byte* b, int lenB)
        {
            int min = Math.Min(lenA, lenB);
            int c = UnsafeUtility.MemCmp(a, b, (long)min * sizeof(T));
            if (c != 0) return c;
            return lenA.CompareTo(lenB);
        }

        public int CompareTo(FixedList32Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList32Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList512Bytes<T> a, in FixedList32Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList512Bytes<T> a, in FixedList32Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList64Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList64Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList512Bytes<T> a, in FixedList64Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList512Bytes<T> a, in FixedList64Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList128Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList128Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList512Bytes<T> a, in FixedList128Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList512Bytes<T> a, in FixedList128Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList512Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList512Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList512Bytes<T> a, in FixedList512Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList512Bytes<T> a, in FixedList512Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList4096Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList4096Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList512Bytes<T> a, in FixedList4096Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList512Bytes<T> a, in FixedList4096Bytes<T> b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is FixedList32Bytes<T> f32) return Equals(f32);
            if (obj is FixedList64Bytes<T> f64) return Equals(f64);
            if (obj is FixedList128Bytes<T> f128) return Equals(f128);
            if (obj is FixedList512Bytes<T> f512) return Equals(f512);
            if (obj is FixedList4096Bytes<T> f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(ref this);
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            private FixedList512Bytes<T> m_List;
            private int m_Index;
            public Enumerator(ref FixedList512Bytes<T> list) { m_List = list; m_Index = -1; }
            public T Current => m_List[m_Index];
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++m_Index < m_List.Length;
            public void Reset() => m_Index = -1;
            public void Dispose() { }
        }
    }

    public static unsafe class FixedList512BytesExtensions
    {
        public static int IndexOf<T, U>(this ref FixedList512Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            T* ptr = (T*)list.Buffer;
            int len = list.Length;
            for (int i = 0; i < len; i++) if (ptr[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, U>(this ref FixedList512Bytes<T> list, U value) where T : unmanaged, IEquatable<U> => IndexOf(ref list, value) != -1;
        public static bool Remove<T, U>(this ref FixedList512Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAt(idx);
            return true;
        }
        public static bool RemoveSwapBack<T, U>(this ref FixedList512Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAtSwapBack(idx);
            return true;
        }
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 4096)]
    public unsafe struct FixedList4096Bytes<T> :
        INativeList<T>,
        IEnumerable<T>,
        IEquatable<FixedList32Bytes<T>>,
        IEquatable<FixedList64Bytes<T>>,
        IEquatable<FixedList128Bytes<T>>,
        IEquatable<FixedList512Bytes<T>>,
        IEquatable<FixedList4096Bytes<T>>,
        IComparable<FixedList32Bytes<T>>,
        IComparable<FixedList64Bytes<T>>,
        IComparable<FixedList128Bytes<T>>,
        IComparable<FixedList512Bytes<T>>,
        IComparable<FixedList4096Bytes<T>>
        where T : unmanaged
    {
        [SerializeField] internal FixedBytes4096Align8 data;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int HeaderOffset()
        {
            int align = sizeof(T) & -sizeof(T);
            if (align > 8) align = 8;
            if (align < 2) align = 2;
            return align;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int MaxCapacity() => (4096 - HeaderOffset()) / sizeof(T);

        internal ushort length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return *(ushort*)p; }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { fixed (void* p = &data) *(ushort*)p = value; }
        }

        internal byte* Buffer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { fixed (void* p = &data) return (byte*)p + HeaderOffset(); }
        }

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => length;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > (uint)MaxCapacity())
                    throw new IndexOutOfRangeException($"Length {value} exceeds fixed capacity {MaxCapacity()}.");
                length = (ushort)value;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => MaxCapacity();
            set
            {
                if (value < 0 || value < Length || value > MaxCapacity())
                    throw new ArgumentOutOfRangeException(nameof(value));
            }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => length == 0; }

        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                return ((T*)Buffer)[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
                ((T*)Buffer)[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref T ElementAt(int index)
        {
            if ((uint)index >= (uint)length) throw new IndexOutOfRangeException();
            return ref ((T*)Buffer)[index];
        }

        public FixedList4096Bytes(in FixedList32Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList4096Bytes<T>(in FixedList32Bytes<T> other) => new FixedList4096Bytes<T>(in other);
        public FixedList4096Bytes(in FixedList64Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList4096Bytes<T>(in FixedList64Bytes<T> other) => new FixedList4096Bytes<T>(in other);
        public FixedList4096Bytes(in FixedList128Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList4096Bytes<T>(in FixedList128Bytes<T> other) => new FixedList4096Bytes<T>(in other);
        public FixedList4096Bytes(in FixedList512Bytes<T> other)
        {
            this = default;
            AddRange(other.Buffer, other.Length);
        }
        public static implicit operator FixedList4096Bytes<T>(in FixedList512Bytes<T> other) => new FixedList4096Bytes<T>(in other);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() => length = 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in T item)
        {
            int len = length;
            if (len >= MaxCapacity()) throw new IndexOutOfRangeException($"FixedList capacity {MaxCapacity()} exceeded.");
            ((T*)Buffer)[len] = item;
            length = (ushort)(len + 1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AddNoResize(in T item) => Add(in item);

        public void AddRange(void* ptr, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            UnsafeUtility.MemCpy((T*)Buffer + len, ptr, (long)count * sizeof(T));
            length = (ushort)(len + count);
        }
        public void AddRangeNoResize(void* ptr, int count) => AddRange(ptr, count);

        public void AddReplicate(in T value, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            for (int i = 0; i < count; i++) buf[len + i] = value;
            length = (ushort)(len + count);
        }

        public void InsertRangeWithBeginEnd(int begin, int end)
        {
            int count = end - begin;
            if (count <= 0) return;
            int len = length;
            if ((uint)begin > (uint)len || len + count > MaxCapacity()) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - begin;
            if (tail > 0) UnsafeUtility.MemMove(buf + end, buf + begin, (long)tail * sizeof(T));
            length = (ushort)(len + count);
        }
        public void InsertRange(int index, int count) => InsertRangeWithBeginEnd(index, index + count);
        public void Insert(int index, in T item) { InsertRangeWithBeginEnd(index, index + 1); this[index] = item; }

        public void RemoveRange(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            T* buf = (T*)Buffer;
            int tail = len - (index + count);
            if (tail > 0) UnsafeUtility.MemMove(buf + index, buf + index + count, (long)tail * sizeof(T));
            length = (ushort)(len - count);
        }
        public void RemoveAt(int index) => RemoveRange(index, 1);

        public void RemoveAtSwapBack(int index)
        {
            int len = length;
            if ((uint)index >= (uint)len) throw new IndexOutOfRangeException();
            int last = len - 1;
            T* buf = (T*)Buffer;
            if (index < last) buf[index] = buf[last];
            length = (ushort)last;
        }

        public void RemoveRangeSwapBack(int index, int count)
        {
            if (count <= 0) return;
            int len = length;
            if (index < 0 || index + count > len) throw new IndexOutOfRangeException();
            int copyFrom = Math.Max(len - count, index + count);
            int copyCount = len - copyFrom;
            T* buf = (T*)Buffer;
            if (copyCount > 0) UnsafeUtility.MemCpy(buf + index, buf + copyFrom, (long)copyCount * sizeof(T));
            length = (ushort)(len - count);
        }

        public T[] ToArray()
        {
            int len = length;
            T[] arr = new T[len];
            if (len > 0) fixed (T* p = arr) UnsafeUtility.MemCpy(p, Buffer, (long)len * sizeof(T));
            return arr;
        }

        public NativeArray<T> ToNativeArray(AllocatorManager.AllocatorHandle allocator)
        {
            int len = length;
            var arr = CollectionHelper.CreateNativeArray<T>(len, allocator, NativeArrayOptions.UninitializedMemory);
            if (len > 0) UnsafeUtility.MemCpy(arr.GetUnsafePtr(), Buffer, (long)len * sizeof(T));
            return arr;
        }

        public override int GetHashCode() => (int)CollectionHelper.Hash(Buffer, length * sizeof(T));

        private static int CompareBuffers(byte* a, int lenA, byte* b, int lenB)
        {
            int min = Math.Min(lenA, lenB);
            int c = UnsafeUtility.MemCmp(a, b, (long)min * sizeof(T));
            if (c != 0) return c;
            return lenA.CompareTo(lenB);
        }

        public int CompareTo(FixedList32Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList32Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList4096Bytes<T> a, in FixedList32Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList4096Bytes<T> a, in FixedList32Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList64Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList64Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList4096Bytes<T> a, in FixedList64Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList4096Bytes<T> a, in FixedList64Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList128Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList128Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList4096Bytes<T> a, in FixedList128Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList4096Bytes<T> a, in FixedList128Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList512Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList512Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList4096Bytes<T> a, in FixedList512Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList4096Bytes<T> a, in FixedList512Bytes<T> b) => !a.Equals(b);
        public int CompareTo(FixedList4096Bytes<T> other) => CompareBuffers(Buffer, length, other.Buffer, other.length);
        public bool Equals(FixedList4096Bytes<T> other) => length == other.length && (length == 0 || UnsafeUtility.MemCmp(Buffer, other.Buffer, (long)length * sizeof(T)) == 0);
        public static bool operator ==(in FixedList4096Bytes<T> a, in FixedList4096Bytes<T> b) => a.Equals(b);
        public static bool operator !=(in FixedList4096Bytes<T> a, in FixedList4096Bytes<T> b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is FixedList32Bytes<T> f32) return Equals(f32);
            if (obj is FixedList64Bytes<T> f64) return Equals(f64);
            if (obj is FixedList128Bytes<T> f128) return Equals(f128);
            if (obj is FixedList512Bytes<T> f512) return Equals(f512);
            if (obj is FixedList4096Bytes<T> f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(ref this);
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            private FixedList4096Bytes<T> m_List;
            private int m_Index;
            public Enumerator(ref FixedList4096Bytes<T> list) { m_List = list; m_Index = -1; }
            public T Current => m_List[m_Index];
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++m_Index < m_List.Length;
            public void Reset() => m_Index = -1;
            public void Dispose() { }
        }
    }

    public static unsafe class FixedList4096BytesExtensions
    {
        public static int IndexOf<T, U>(this ref FixedList4096Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            T* ptr = (T*)list.Buffer;
            int len = list.Length;
            for (int i = 0; i < len; i++) if (ptr[i].Equals(value)) return i;
            return -1;
        }
        public static bool Contains<T, U>(this ref FixedList4096Bytes<T> list, U value) where T : unmanaged, IEquatable<U> => IndexOf(ref list, value) != -1;
        public static bool Remove<T, U>(this ref FixedList4096Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAt(idx);
            return true;
        }
        public static bool RemoveSwapBack<T, U>(this ref FixedList4096Bytes<T> list, U value) where T : unmanaged, IEquatable<U>
        {
            int idx = IndexOf(ref list, value);
            if (idx < 0) return false;
            list.RemoveAtSwapBack(idx);
            return true;
        }
    }

    public static unsafe class FixedListExtensions
    {
        public static void Sort<T>(this ref FixedList32Bytes<T> list) where T : unmanaged, IComparable<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length);
        public static void Sort<T, U>(this ref FixedList32Bytes<T> list, U comp) where T : unmanaged, IComparable<T> where U : IComparer<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length, comp);
        public static void Sort<T>(this ref FixedList64Bytes<T> list) where T : unmanaged, IComparable<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length);
        public static void Sort<T, U>(this ref FixedList64Bytes<T> list, U comp) where T : unmanaged, IComparable<T> where U : IComparer<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length, comp);
        public static void Sort<T>(this ref FixedList128Bytes<T> list) where T : unmanaged, IComparable<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length);
        public static void Sort<T, U>(this ref FixedList128Bytes<T> list, U comp) where T : unmanaged, IComparable<T> where U : IComparer<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length, comp);
        public static void Sort<T>(this ref FixedList512Bytes<T> list) where T : unmanaged, IComparable<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length);
        public static void Sort<T, U>(this ref FixedList512Bytes<T> list, U comp) where T : unmanaged, IComparable<T> where U : IComparer<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length, comp);
        public static void Sort<T>(this ref FixedList4096Bytes<T> list) where T : unmanaged, IComparable<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length);
        public static void Sort<T, U>(this ref FixedList4096Bytes<T> list, U comp) where T : unmanaged, IComparable<T> where U : IComparer<T>
            => NativeSortExtension.Sort((T*)list.Buffer, list.Length, comp);
    }
}
