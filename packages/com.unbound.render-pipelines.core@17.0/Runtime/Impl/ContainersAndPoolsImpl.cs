// Clean-room zero-allocation containers, object pools, bit arrays, and serialization dictionaries.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace UnityEngine.Rendering
{
    public partial class DynamicArray<T> where T : new()
    {
        protected T[] m_Array;

        public int size { get; protected set; }
        public int capacity => m_Array.Length;
        public int version { get; protected set; }

        public DynamicArray()
        {
            m_Array = new T[32];
            size = 0;
        }

        public DynamicArray(int size)
        {
            m_Array = new T[size > 0 ? size : 0];
            this.size = size;
        }

        public DynamicArray(int capacity, bool resize)
        {
            m_Array = new T[capacity > 0 ? capacity : 0];
            size = resize ? capacity : 0;
        }

        public DynamicArray(DynamicArray<T> deepCopy)
        {
            if (deepCopy == null)
            {
                m_Array = new T[32];
                size = 0;
                return;
            }
            m_Array = new T[deepCopy.size];
            Array.Copy(deepCopy.m_Array, m_Array, deepCopy.size);
            size = deepCopy.size;
        }

        public void Clear()
        {
            size = 0;
            version++;
        }

        public bool Contains(T item) => IndexOf(item) != -1;

        public int Add(in T value)
        {
            int index = size;
            if (index >= m_Array.Length)
            {
                int newCap = m_Array.Length == 0 ? 4 : m_Array.Length * 2;
                Reserve(newCap, true);
            }
            m_Array[index] = value;
            size = index + 1;
            version++;
            return index;
        }

        public void AddRange(DynamicArray<T> array)
        {
            if (array == null || array.size == 0)
                return;
            int required = size + array.size;
            if (required > m_Array.Length)
                Reserve(Math.Max(required, m_Array.Length * 2), true);
            Array.Copy(array.m_Array, 0, m_Array, size, array.size);
            size = required;
            version++;
        }

        public void Insert(int index, T item)
        {
            if ((uint)index > (uint)size)
                throw new ArgumentOutOfRangeException(nameof(index));
            if (size >= m_Array.Length)
            {
                int newCap = m_Array.Length == 0 ? 4 : m_Array.Length * 2;
                Reserve(newCap, true);
            }
            if (index < size)
                Array.Copy(m_Array, index, m_Array, index + 1, size - index);
            m_Array[index] = item;
            size++;
            version++;
        }

        public bool Remove(T item)
        {
            int idx = IndexOf(item);
            if (idx < 0)
                return false;
            RemoveAt(idx);
            return true;
        }

        public void RemoveAt(int index)
        {
            if ((uint)index >= (uint)size)
                throw new IndexOutOfRangeException();
            size--;
            if (index < size)
                Array.Copy(m_Array, index + 1, m_Array, index, size - index);
            m_Array[size] = default;
            version++;
        }

        public void RemoveRange(int index, int count)
        {
            if (count == 0)
                return;
            if (index < 0 || count < 0 || index + count > size)
                throw new ArgumentOutOfRangeException();
            int remaining = size - (index + count);
            if (remaining > 0)
                Array.Copy(m_Array, index + count, m_Array, index, remaining);
            Array.Clear(m_Array, size - count, count);
            size -= count;
            version++;
        }

        public int FindIndex(int startIndex, int count, Predicate<T> match)
        {
            if (match == null)
                throw new ArgumentNullException(nameof(match));
            int end = Math.Min(startIndex + count, size);
            for (int i = startIndex; i < end; i++)
            {
                if (match(m_Array[i]))
                    return i;
            }
            return -1;
        }

        public int IndexOf(T item, int index, int count)
        {
            int end = Math.Min(index + count, size);
            var cmp = EqualityComparer<T>.Default;
            for (int i = index; i < end; i++)
            {
                if (cmp.Equals(m_Array[i], item))
                    return i;
            }
            return -1;
        }

        public int IndexOf(T item, int index) => IndexOf(item, index, size - index);
        public int IndexOf(T item) => IndexOf(item, 0, size);

        public void Resize(int newSize, bool keepContent = false)
        {
            Reserve(newSize, keepContent);
            size = newSize;
            version++;
        }

        public void ResizeAndClear(int newSize)
        {
            Reserve(newSize, false);
            size = newSize;
            if (newSize > 0)
                Array.Clear(m_Array, 0, newSize);
            version++;
        }

        public void Reserve(int newCapacity, bool keepContent = false)
        {
            if (newCapacity > m_Array.Length)
            {
                if (keepContent)
                {
                    var next = new T[newCapacity];
                    if (size > 0)
                        Array.Copy(m_Array, next, Math.Min(size, m_Array.Length));
                    m_Array = next;
                }
                else
                {
                    m_Array = new T[newCapacity];
                }
                version++;
            }
        }

        public ref T this[int index] => ref m_Array[index];

        public void BumpVersion() => version++;

        public Iterator GetEnumerator() => new Iterator(this);

        public RangeEnumerable SubRange(int first, int numItems) =>
            new RangeEnumerable { iterator = new RangeEnumerable.RangeIterator(this, first, numItems) };

        public static implicit operator T[](DynamicArray<T> array) => array.m_Array;
        public static implicit operator ReadOnlySpan<T>(DynamicArray<T> array) => new ReadOnlySpan<T>(array.m_Array, 0, array.size);
        public static implicit operator Span<T>(DynamicArray<T> array) => new Span<T>(array.m_Array, 0, array.size);

        public partial struct Iterator
        {
            private readonly DynamicArray<T> m_Owner;
            private int m_Index;

            public Iterator(DynamicArray<T> setOwner)
            {
                m_Owner = setOwner;
                m_Index = -1;
            }

            public ref T Current => ref m_Owner[m_Index];

            public bool MoveNext()
            {
                m_Index++;
                return m_Index < m_Owner.size;
            }

            public void Reset() => m_Index = -1;
        }

        public partial struct RangeEnumerable
        {
            public RangeIterator iterator;
            public RangeIterator GetEnumerator() => iterator;

            public partial struct RangeIterator
            {
                private readonly DynamicArray<T> m_Owner;
                private int m_Index;
                private readonly int m_First;
                private readonly int m_Last;

                public RangeIterator(DynamicArray<T> setOwner, int first, int numItems)
                {
                    m_Owner = setOwner;
                    m_First = first;
                    m_Index = first - 1;
                    m_Last = Math.Min(first + numItems, setOwner.size);
                }

                public ref T Current => ref m_Owner[m_Index];

                public bool MoveNext()
                {
                    m_Index++;
                    return m_Index < m_Last;
                }

                public void Reset() => m_Index = m_First - 1;
            }
        }
    }

    public partial class ObjectPool<T> where T : new()
    {
        private readonly Stack<T> m_Stack = new Stack<T>();
        private readonly UnityAction<T> m_ActionOnGet;
        private readonly UnityAction<T> m_ActionOnRelease;
        private readonly bool m_CollectionCheck;

        public int countAll { get; private set; }
        public int countActive => countAll - countInactive;
        public int countInactive => m_Stack.Count;

        public ObjectPool(UnityAction<T> actionOnGet, UnityAction<T> actionOnRelease, bool collectionCheck = true)
        {
            m_ActionOnGet = actionOnGet;
            m_ActionOnRelease = actionOnRelease;
            m_CollectionCheck = collectionCheck;
        }

        public T Get()
        {
            T element;
            if (m_Stack.Count == 0)
            {
                element = new T();
                countAll++;
            }
            else
            {
                element = m_Stack.Pop();
            }
            m_ActionOnGet?.Invoke(element);
            return element;
        }

        public PooledObject Get(out T v) => new PooledObject(v = Get(), this);

        public void Release(T element)
        {
            if (m_CollectionCheck && m_Stack.Count > 0 && m_Stack.Contains(element))
            {
                Debug.LogError("Internal error. Trying to destroy object that is already released to pool.");
                return;
            }
            m_ActionOnRelease?.Invoke(element);
            m_Stack.Push(element);
        }

        public partial struct PooledObject : IDisposable
        {
            private readonly T m_ToReturn;
            private readonly ObjectPool<T> m_Pool;

            public PooledObject(T value, ObjectPool<T> pool)
            {
                m_ToReturn = value;
                m_Pool = pool;
            }

            void System.IDisposable.Dispose() => m_Pool?.Release(m_ToReturn);
        }
    }

    public static partial class ListPool<T>
    {
        private static readonly ObjectPool<List<T>> s_Pool = new ObjectPool<List<T>>(null, l => l.Clear());
        public static List<T> Get() => s_Pool.Get();
        public static ObjectPool<List<T>>.PooledObject Get(out List<T> value) => s_Pool.Get(out value);
        public static void Release(List<T> toRelease) => s_Pool.Release(toRelease);
    }

    public static partial class DictionaryPool<TKey, TValue>
    {
        private static readonly ObjectPool<Dictionary<TKey, TValue>> s_Pool = new ObjectPool<Dictionary<TKey, TValue>>(null, d => d.Clear());
        public static Dictionary<TKey, TValue> Get() => s_Pool.Get();
        public static ObjectPool<Dictionary<TKey, TValue>>.PooledObject Get(out Dictionary<TKey, TValue> value) => s_Pool.Get(out value);
        public static void Release(Dictionary<TKey, TValue> toRelease) => s_Pool.Release(toRelease);
    }

    public static partial class HashSetPool<T>
    {
        private static readonly ObjectPool<HashSet<T>> s_Pool = new ObjectPool<HashSet<T>>(null, s => s.Clear());
        public static HashSet<T> Get() => s_Pool.Get();
        public static ObjectPool<HashSet<T>>.PooledObject Get(out HashSet<T> value) => s_Pool.Get(out value);
        public static void Release(HashSet<T> toRelease) => s_Pool.Release(toRelease);
    }

    public static partial class GenericPool<T> where T : new()
    {
        private static readonly ObjectPool<T> s_Pool = new ObjectPool<T>(null, null);
        public static T Get() => s_Pool.Get();
        public static ObjectPool<T>.PooledObject Get(out T value) => s_Pool.Get(out value);
        public static void Release(T toRelease) => s_Pool.Release(toRelease);
    }

    public static partial class UnsafeGenericPool<T> where T : new()
    {
        private static readonly ObjectPool<T> s_Pool = new ObjectPool<T>(null, null, false);
        public static T Get() => s_Pool.Get();
        public static ObjectPool<T>.PooledObject Get(out T value) => s_Pool.Get(out value);
        public static void Release(T toRelease) => s_Pool.Release(toRelease);
    }

    public partial struct BitArray8 : IBitArray
    {
        public uint capacity => 8u;
        public bool allFalse => data == 0;
        public bool allTrue => data == byte.MaxValue;
        public string humanizedData => Convert.ToString(data, 2).PadLeft(8, '0');
        public bool this[uint index]
        {
            get => (data & (1 << (int)index)) != 0;
            set
            {
                if (value) data |= (byte)(1 << (int)index);
                else data &= (byte)~(1 << (int)index);
            }
        }
        public BitArray8(byte initValue) { data = initValue; }
        public BitArray8(IEnumerable<uint> bitIndexTrue)
        {
            data = 0;
            if (bitIndexTrue != null) foreach (var i in bitIndexTrue) if (i < 8u) this[i] = true;
        }
        public static BitArray8 operator ~(BitArray8 a) => new BitArray8((byte)~a.data);
        public static BitArray8 operator |(BitArray8 a, BitArray8 b) => new BitArray8((byte)(a.data | b.data));
        public static BitArray8 operator &(BitArray8 a, BitArray8 b) => new BitArray8((byte)(a.data & b.data));
        public IBitArray BitAnd(IBitArray other) => this & (BitArray8)other;
        public IBitArray BitOr(IBitArray other) => this | (BitArray8)other;
        public IBitArray BitNot() => ~this;
        public static bool operator ==(BitArray8 a, BitArray8 b) => a.data == b.data;
        public static bool operator !=(BitArray8 a, BitArray8 b) => a.data != b.data;
        public override bool Equals(object obj) => obj is BitArray8 other && data == other.data;
        public override int GetHashCode() => data.GetHashCode();
    }

    public partial struct BitArray16 : IBitArray
    {
        public uint capacity => 16u;
        public bool allFalse => data == 0;
        public bool allTrue => data == ushort.MaxValue;
        public string humanizedData => Convert.ToString(data, 2).PadLeft(16, '0');
        public bool this[uint index]
        {
            get => (data & (1 << (int)index)) != 0;
            set
            {
                if (value) data |= (ushort)(1 << (int)index);
                else data &= (ushort)~(1 << (int)index);
            }
        }
        public BitArray16(ushort initValue) { data = initValue; }
        public BitArray16(IEnumerable<uint> bitIndexTrue)
        {
            data = 0;
            if (bitIndexTrue != null) foreach (var i in bitIndexTrue) if (i < 16u) this[i] = true;
        }
        public static BitArray16 operator ~(BitArray16 a) => new BitArray16((ushort)~a.data);
        public static BitArray16 operator |(BitArray16 a, BitArray16 b) => new BitArray16((ushort)(a.data | b.data));
        public static BitArray16 operator &(BitArray16 a, BitArray16 b) => new BitArray16((ushort)(a.data & b.data));
        public IBitArray BitAnd(IBitArray other) => this & (BitArray16)other;
        public IBitArray BitOr(IBitArray other) => this | (BitArray16)other;
        public IBitArray BitNot() => ~this;
        public static bool operator ==(BitArray16 a, BitArray16 b) => a.data == b.data;
        public static bool operator !=(BitArray16 a, BitArray16 b) => a.data != b.data;
        public override bool Equals(object obj) => obj is BitArray16 other && data == other.data;
        public override int GetHashCode() => data.GetHashCode();
    }

    public partial struct BitArray32 : IBitArray
    {
        public uint capacity => 32u;
        public bool allFalse => data == 0u;
        public bool allTrue => data == uint.MaxValue;
        public string humanizedData => Convert.ToString(data, 2).PadLeft(32, '0');
        public bool this[uint index]
        {
            get => (data & (1u << (int)index)) != 0u;
            set
            {
                if (value) data |= 1u << (int)index;
                else data &= ~(1u << (int)index);
            }
        }
        public BitArray32(uint initValue) { data = initValue; }
        public BitArray32(IEnumerable<uint> bitIndexTrue)
        {
            data = 0u;
            if (bitIndexTrue != null) foreach (var i in bitIndexTrue) if (i < 32u) this[i] = true;
        }
        public static BitArray32 operator ~(BitArray32 a) => new BitArray32(~a.data);
        public static BitArray32 operator |(BitArray32 a, BitArray32 b) => new BitArray32(a.data | b.data);
        public static BitArray32 operator &(BitArray32 a, BitArray32 b) => new BitArray32(a.data & b.data);
        public IBitArray BitAnd(IBitArray other) => this & (BitArray32)other;
        public IBitArray BitOr(IBitArray other) => this | (BitArray32)other;
        public IBitArray BitNot() => ~this;
        public static bool operator ==(BitArray32 a, BitArray32 b) => a.data == b.data;
        public static bool operator !=(BitArray32 a, BitArray32 b) => a.data != b.data;
        public override bool Equals(object obj) => obj is BitArray32 other && data == other.data;
        public override int GetHashCode() => data.GetHashCode();
    }

    public partial struct BitArray64 : IBitArray
    {
        public uint capacity => 64u;
        public bool allFalse => data == 0UL;
        public bool allTrue => data == ulong.MaxValue;
        public string humanizedData => Convert.ToString((long)data, 2).PadLeft(64, '0');
        public bool this[uint index]
        {
            get => (data & (1UL << (int)index)) != 0UL;
            set
            {
                if (value) data |= 1UL << (int)index;
                else data &= ~(1UL << (int)index);
            }
        }
        public BitArray64(ulong initValue) { data = initValue; }
        public BitArray64(IEnumerable<uint> bitIndexTrue)
        {
            data = 0UL;
            if (bitIndexTrue != null) foreach (var i in bitIndexTrue) if (i < 64u) this[i] = true;
        }
        public static BitArray64 operator ~(BitArray64 a) => new BitArray64(~a.data);
        public static BitArray64 operator |(BitArray64 a, BitArray64 b) => new BitArray64(a.data | b.data);
        public static BitArray64 operator &(BitArray64 a, BitArray64 b) => new BitArray64(a.data & b.data);
        public IBitArray BitAnd(IBitArray other) => this & (BitArray64)other;
        public IBitArray BitOr(IBitArray other) => this | (BitArray64)other;
        public IBitArray BitNot() => ~this;
        public static bool operator ==(BitArray64 a, BitArray64 b) => a.data == b.data;
        public static bool operator !=(BitArray64 a, BitArray64 b) => a.data != b.data;
        public override bool Equals(object obj) => obj is BitArray64 other && data == other.data;
        public override int GetHashCode() => data.GetHashCode();
    }

    public partial struct BitArray128 : IBitArray
    {
        public uint capacity => 128u;
        public bool allFalse => data1 == 0UL && data2 == 0UL;
        public bool allTrue => data1 == ulong.MaxValue && data2 == ulong.MaxValue;
        public string humanizedData => Convert.ToString((long)data2, 2).PadLeft(64, '0') + Convert.ToString((long)data1, 2).PadLeft(64, '0');
        public bool this[uint index]
        {
            get => index < 64u ? (data1 & (1UL << (int)index)) != 0UL : (data2 & (1UL << (int)(index - 64u))) != 0UL;
            set
            {
                if (index < 64u)
                {
                    if (value) data1 |= 1UL << (int)index;
                    else data1 &= ~(1UL << (int)index);
                }
                else
                {
                    if (value) data2 |= 1UL << (int)(index - 64u);
                    else data2 &= ~(1UL << (int)(index - 64u));
                }
            }
        }
        public BitArray128(ulong initValue1, ulong initValue2) { data1 = initValue1; data2 = initValue2; }
        public BitArray128(IEnumerable<uint> bitIndexTrue)
        {
            data1 = 0UL; data2 = 0UL;
            if (bitIndexTrue != null) foreach (var i in bitIndexTrue) if (i < 128u) this[i] = true;
        }
        public static BitArray128 operator ~(BitArray128 a) => new BitArray128(~a.data1, ~a.data2);
        public static BitArray128 operator |(BitArray128 a, BitArray128 b) => new BitArray128(a.data1 | b.data1, a.data2 | b.data2);
        public static BitArray128 operator &(BitArray128 a, BitArray128 b) => new BitArray128(a.data1 & b.data1, a.data2 & b.data2);
        public IBitArray BitAnd(IBitArray other) => this & (BitArray128)other;
        public IBitArray BitOr(IBitArray other) => this | (BitArray128)other;
        public IBitArray BitNot() => ~this;
        public static bool operator ==(BitArray128 a, BitArray128 b) => a.data1 == b.data1 && a.data2 == b.data2;
        public static bool operator !=(BitArray128 a, BitArray128 b) => !(a == b);
        public override bool Equals(object obj) => obj is BitArray128 other && this == other;
        public override int GetHashCode() => HashCode.Combine(data1, data2);
    }

    public partial struct BitArray256 : IBitArray
    {
        public uint capacity => 256u;
        public bool allFalse => data1 == 0UL && data2 == 0UL && data3 == 0UL && data4 == 0UL;
        public bool allTrue => data1 == ulong.MaxValue && data2 == ulong.MaxValue && data3 == ulong.MaxValue && data4 == ulong.MaxValue;
        public string humanizedData =>
            Convert.ToString((long)data4, 2).PadLeft(64, '0') +
            Convert.ToString((long)data3, 2).PadLeft(64, '0') +
            Convert.ToString((long)data2, 2).PadLeft(64, '0') +
            Convert.ToString((long)data1, 2).PadLeft(64, '0');
        public bool this[uint index]
        {
            get
            {
                if (index < 64u) return (data1 & (1UL << (int)index)) != 0UL;
                if (index < 128u) return (data2 & (1UL << (int)(index - 64u))) != 0UL;
                if (index < 192u) return (data3 & (1UL << (int)(index - 128u))) != 0UL;
                return (data4 & (1UL << (int)(index - 192u))) != 0UL;
            }
            set
            {
                if (index < 64u)
                {
                    if (value) data1 |= 1UL << (int)index; else data1 &= ~(1UL << (int)index);
                }
                else if (index < 128u)
                {
                    int b = (int)(index - 64u);
                    if (value) data2 |= 1UL << b; else data2 &= ~(1UL << b);
                }
                else if (index < 192u)
                {
                    int b = (int)(index - 128u);
                    if (value) data3 |= 1UL << b; else data3 &= ~(1UL << b);
                }
                else
                {
                    int b = (int)(index - 192u);
                    if (value) data4 |= 1UL << b; else data4 &= ~(1UL << b);
                }
            }
        }
        public BitArray256(ulong initValue1, ulong initValue2, ulong initValue3, ulong initValue4)
        {
            data1 = initValue1; data2 = initValue2; data3 = initValue3; data4 = initValue4;
        }
        public BitArray256(IEnumerable<uint> bitIndexTrue)
        {
            data1 = 0UL; data2 = 0UL; data3 = 0UL; data4 = 0UL;
            if (bitIndexTrue != null) foreach (var i in bitIndexTrue) if (i < 256u) this[i] = true;
        }
        public static BitArray256 operator ~(BitArray256 a) => new BitArray256(~a.data1, ~a.data2, ~a.data3, ~a.data4);
        public static BitArray256 operator |(BitArray256 a, BitArray256 b) => new BitArray256(a.data1 | b.data1, a.data2 | b.data2, a.data3 | b.data3, a.data4 | b.data4);
        public static BitArray256 operator &(BitArray256 a, BitArray256 b) => new BitArray256(a.data1 & b.data1, a.data2 & b.data2, a.data3 & b.data3, a.data4 & b.data4);
        public IBitArray BitAnd(IBitArray other) => this & (BitArray256)other;
        public IBitArray BitOr(IBitArray other) => this | (BitArray256)other;
        public IBitArray BitNot() => ~this;
        public static bool operator ==(BitArray256 a, BitArray256 b) => a.data1 == b.data1 && a.data2 == b.data2 && a.data3 == b.data3 && a.data4 == b.data4;
        public static bool operator !=(BitArray256 a, BitArray256 b) => !(a == b);
        public override bool Equals(object obj) => obj is BitArray256 other && this == other;
        public override int GetHashCode() => HashCode.Combine(data1, data2, data3, data4);
    }

    public partial class ObservableList<T>
    {
        private readonly List<T> m_List;

        public ObservableList() : this(0) { }
        public ObservableList(int capacity) => m_List = new List<T>(capacity);
        public ObservableList(IEnumerable<T> collection) => m_List = new List<T>(collection);

        public T this[int index]
        {
            get => m_List[index];
            set
            {
                var old = m_List[index];
                m_List[index] = value;
                ItemRemoved?.Invoke(this, new ListChangedEventArgs<T>(index, old));
                ItemAdded?.Invoke(this, new ListChangedEventArgs<T>(index, value));
            }
        }

        public int Count => m_List.Count;
        public bool IsReadOnly => false;

        public void Add(T item)
        {
            m_List.Add(item);
            ItemAdded?.Invoke(this, new ListChangedEventArgs<T>(m_List.Count - 1, item));
        }

        public void Add(params T[] items)
        {
            if (items == null) return;
            for (int i = 0; i < items.Length; i++) Add(items[i]);
        }

        public void Insert(int index, T item)
        {
            m_List.Insert(index, item);
            ItemAdded?.Invoke(this, new ListChangedEventArgs<T>(index, item));
        }

        public bool Remove(T item)
        {
            int idx = m_List.IndexOf(item);
            if (idx < 0) return false;
            RemoveAt(idx);
            return true;
        }

        public int Remove(params T[] items)
        {
            if (items == null) return 0;
            int removed = 0;
            for (int i = 0; i < items.Length; i++)
                if (Remove(items[i])) removed++;
            return removed;
        }

        public void RemoveAt(int index)
        {
            var old = m_List[index];
            m_List.RemoveAt(index);
            ItemRemoved?.Invoke(this, new ListChangedEventArgs<T>(index, old));
        }

        public void Clear()
        {
            for (int i = m_List.Count - 1; i >= 0; i--)
                RemoveAt(i);
        }

        public bool Contains(T item) => m_List.Contains(item);
        public int IndexOf(T item) => m_List.IndexOf(item);
        public void CopyTo(T[] array, int arrayIndex) => m_List.CopyTo(array, arrayIndex);
        public IEnumerator<T> GetEnumerator() => m_List.GetEnumerator();
        IEnumerator System.Collections.IEnumerable.GetEnumerator() => m_List.GetEnumerator();
    }

    public abstract partial class SerializedDictionary<K, V, SK, SV>
    {
        [SerializeField]
        private List<SK> m_Keys = new List<SK>();
        [SerializeField]
        private List<SV> m_Values = new List<SV>();

        public void OnBeforeSerialize()
        {
            if (m_Keys == null) m_Keys = new List<SK>();
            if (m_Values == null) m_Values = new List<SV>();
            m_Keys.Clear();
            m_Values.Clear();
            foreach (var kv in this)
            {
                m_Keys.Add(SerializeKey(kv.Key));
                m_Values.Add(SerializeValue(kv.Value));
            }
        }

        public void OnAfterDeserialize()
        {
            Clear();
            if (m_Keys == null || m_Values == null)
                return;
            int count = Math.Min(m_Keys.Count, m_Values.Count);
            for (int i = 0; i < count; i++)
                this[DeserializeKey(m_Keys[i])] = DeserializeValue(m_Values[i]);
        }
    }

    public partial class SerializedDictionary<K, V>
    {
        public override K SerializeKey(K key) => key;
        public override V SerializeValue(V val) => val;
        public override K DeserializeKey(K key) => key;
        public override V DeserializeValue(V val) => val;
    }
}
