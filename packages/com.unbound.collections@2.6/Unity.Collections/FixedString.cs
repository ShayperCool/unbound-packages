using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Properties;
using UnityEngine;

namespace Unity.Collections
{
    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 32)]
    public unsafe struct FixedString32Bytes :
        INativeList<byte>,
        IUTF8Bytes,
        IEquatable<string>,
        IComparable<string>,
        IEquatable<FixedString32Bytes>,
        IEquatable<FixedString64Bytes>,
        IEquatable<FixedString128Bytes>,
        IEquatable<FixedString512Bytes>,
        IEquatable<FixedString4096Bytes>,
        IComparable<FixedString32Bytes>,
        IComparable<FixedString64Bytes>,
        IComparable<FixedString128Bytes>,
        IComparable<FixedString512Bytes>,
        IComparable<FixedString4096Bytes>
    {
        [SerializeField] internal ushort utf8LengthInBytes;
        [SerializeField] internal FixedBytes30 bytes;

        public static int UTF8MaxLengthInBytes => 29;

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => utf8LengthInBytes;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > 29u) throw new ArgumentOutOfRangeException(nameof(value));
                utf8LengthInBytes = (ushort)value;
                GetUnsafePtr()[utf8LengthInBytes] = 0;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => 29;
            set { if (value != 29) throw new ArgumentOutOfRangeException(nameof(value)); }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => utf8LengthInBytes == 0; }

        [CreateProperty]
        public string Value => ToString();

        public byte this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                return GetUnsafePtr()[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                GetUnsafePtr()[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref byte ElementAt(int index)
        {
            if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
            return ref GetUnsafePtr()[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly byte* GetUnsafePtr()
        {
            fixed (void* p = &bytes) return (byte*)p;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory)
        {
            if (newLength < 0 || newLength > 29) return false;
            int oldLen = utf8LengthInBytes;
            if (clearOptions == NativeArrayOptions.ClearMemory && newLength > oldLen)
                UnsafeUtility.MemClear(GetUnsafePtr() + oldLen, newLength - oldLen);
            utf8LengthInBytes = (ushort)newLength;
            GetUnsafePtr()[newLength] = 0;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() { utf8LengthInBytes = 0; GetUnsafePtr()[0] = 0; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in byte value)
        {
            if (utf8LengthInBytes >= 29) throw new IndexOutOfRangeException();
            byte* p = GetUnsafePtr();
            p[utf8LengthInBytes++] = value;
            p[utf8LengthInBytes] = 0;
        }

        public FixedList32Bytes<byte> AsFixedList()
        {
            var list = default(FixedList32Bytes<byte>);
            list.AddRange(GetUnsafePtr(), utf8LengthInBytes);
            return list;
        }

        public FixedString32Bytes(string source)
        {
            this = default;
            if (!string.IsNullOrEmpty(source)) this.CopyFromTruncated(source);
        }
        public FixedString32Bytes(Unicode.Rune rune, int count = 1)
        {
            this = default;
            this.Append(rune, count);
        }
        public FixedString32Bytes(in FixedString32Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString32Bytes(in FixedString64Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString32Bytes(in FixedString128Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString32Bytes(in FixedString512Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString32Bytes(in FixedString4096Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString32Bytes(in UnsafeText other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString32Bytes(NativeText.ReadOnly other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }

        public static implicit operator FixedString32Bytes(string b) => new FixedString32Bytes(b);
        public static implicit operator FixedString64Bytes(in FixedString32Bytes fs) => new FixedString64Bytes(in fs);
        public static implicit operator FixedString128Bytes(in FixedString32Bytes fs) => new FixedString128Bytes(in fs);
        public static implicit operator FixedString512Bytes(in FixedString32Bytes fs) => new FixedString512Bytes(in fs);
        public static implicit operator FixedString4096Bytes(in FixedString32Bytes fs) => new FixedString4096Bytes(in fs);

        public override string ToString() => FixedStringMethods.ConvertToString(ref this);
        public override int GetHashCode() => FixedStringMethods.ComputeHashCode(ref this);

        public int CompareTo(string other) => FixedStringMethods.CompareTo(ref this, other);
        public bool Equals(string other) => other != null && CompareTo(other) == 0;
        public static bool operator ==(in FixedString32Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString32Bytes a, string b) => !a.Equals(b);
        public int CompareTo(FixedString32Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString32Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString32Bytes a, in FixedString32Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString32Bytes a, in FixedString32Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString64Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString64Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString32Bytes a, in FixedString64Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString32Bytes a, in FixedString64Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString128Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString128Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString32Bytes a, in FixedString128Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString32Bytes a, in FixedString128Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString512Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString512Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString32Bytes a, in FixedString512Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString32Bytes a, in FixedString512Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString4096Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString4096Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString32Bytes a, in FixedString4096Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString32Bytes a, in FixedString4096Bytes b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is string s) return Equals(s);
            if (obj is FixedString32Bytes f32) return Equals(f32);
            if (obj is FixedString64Bytes f64) return Equals(f64);
            if (obj is FixedString128Bytes f128) return Equals(f128);
            if (obj is FixedString512Bytes f512) return Equals(f512);
            if (obj is FixedString4096Bytes f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        public struct Enumerator : IEnumerator
        {
            private FixedString32Bytes m_Target;
            private int m_Offset;
            private Unicode.Rune m_Current;
            public Enumerator(FixedString32Bytes other) { m_Target = other; m_Offset = 0; m_Current = Unicode.BadRune; }
            public Unicode.Rune Current => m_Current;
            object IEnumerator.Current => Current;
            public bool MoveNext()
            {
                if (m_Offset >= m_Target.Length) return false;
                Unicode.Utf8ToUcs(out m_Current, m_Target.GetUnsafePtr(), ref m_Offset, m_Target.Length);
                return true;
            }
            public void Reset() { m_Offset = 0; m_Current = Unicode.BadRune; }
            public void Dispose() { }
        }
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 64)]
    public unsafe struct FixedString64Bytes :
        INativeList<byte>,
        IUTF8Bytes,
        IEquatable<string>,
        IComparable<string>,
        IEquatable<FixedString32Bytes>,
        IEquatable<FixedString64Bytes>,
        IEquatable<FixedString128Bytes>,
        IEquatable<FixedString512Bytes>,
        IEquatable<FixedString4096Bytes>,
        IComparable<FixedString32Bytes>,
        IComparable<FixedString64Bytes>,
        IComparable<FixedString128Bytes>,
        IComparable<FixedString512Bytes>,
        IComparable<FixedString4096Bytes>
    {
        [SerializeField] internal ushort utf8LengthInBytes;
        [SerializeField] internal FixedBytes62 bytes;

        public static int UTF8MaxLengthInBytes => 61;

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => utf8LengthInBytes;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > 61u) throw new ArgumentOutOfRangeException(nameof(value));
                utf8LengthInBytes = (ushort)value;
                GetUnsafePtr()[utf8LengthInBytes] = 0;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => 61;
            set { if (value != 61) throw new ArgumentOutOfRangeException(nameof(value)); }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => utf8LengthInBytes == 0; }

        [CreateProperty]
        public string Value => ToString();

        public byte this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                return GetUnsafePtr()[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                GetUnsafePtr()[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref byte ElementAt(int index)
        {
            if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
            return ref GetUnsafePtr()[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly byte* GetUnsafePtr()
        {
            fixed (void* p = &bytes) return (byte*)p;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory)
        {
            if (newLength < 0 || newLength > 61) return false;
            int oldLen = utf8LengthInBytes;
            if (clearOptions == NativeArrayOptions.ClearMemory && newLength > oldLen)
                UnsafeUtility.MemClear(GetUnsafePtr() + oldLen, newLength - oldLen);
            utf8LengthInBytes = (ushort)newLength;
            GetUnsafePtr()[newLength] = 0;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() { utf8LengthInBytes = 0; GetUnsafePtr()[0] = 0; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in byte value)
        {
            if (utf8LengthInBytes >= 61) throw new IndexOutOfRangeException();
            byte* p = GetUnsafePtr();
            p[utf8LengthInBytes++] = value;
            p[utf8LengthInBytes] = 0;
        }

        public FixedList64Bytes<byte> AsFixedList()
        {
            var list = default(FixedList64Bytes<byte>);
            list.AddRange(GetUnsafePtr(), utf8LengthInBytes);
            return list;
        }

        public FixedString64Bytes(string source)
        {
            this = default;
            if (!string.IsNullOrEmpty(source)) this.CopyFromTruncated(source);
        }
        public FixedString64Bytes(Unicode.Rune rune, int count = 1)
        {
            this = default;
            this.Append(rune, count);
        }
        public FixedString64Bytes(in FixedString32Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString64Bytes(in FixedString64Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString64Bytes(in FixedString128Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString64Bytes(in FixedString512Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString64Bytes(in FixedString4096Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString64Bytes(in UnsafeText other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString64Bytes(NativeText.ReadOnly other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }

        public static implicit operator FixedString64Bytes(string b) => new FixedString64Bytes(b);
        public static implicit operator FixedString128Bytes(in FixedString64Bytes fs) => new FixedString128Bytes(in fs);
        public static implicit operator FixedString512Bytes(in FixedString64Bytes fs) => new FixedString512Bytes(in fs);
        public static implicit operator FixedString4096Bytes(in FixedString64Bytes fs) => new FixedString4096Bytes(in fs);

        public override string ToString() => FixedStringMethods.ConvertToString(ref this);
        public override int GetHashCode() => FixedStringMethods.ComputeHashCode(ref this);

        public int CompareTo(string other) => FixedStringMethods.CompareTo(ref this, other);
        public bool Equals(string other) => other != null && CompareTo(other) == 0;
        public static bool operator ==(in FixedString64Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString64Bytes a, string b) => !a.Equals(b);
        public int CompareTo(FixedString32Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString32Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString64Bytes a, in FixedString32Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString64Bytes a, in FixedString32Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString64Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString64Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString64Bytes a, in FixedString64Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString64Bytes a, in FixedString64Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString128Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString128Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString64Bytes a, in FixedString128Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString64Bytes a, in FixedString128Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString512Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString512Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString64Bytes a, in FixedString512Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString64Bytes a, in FixedString512Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString4096Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString4096Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString64Bytes a, in FixedString4096Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString64Bytes a, in FixedString4096Bytes b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is string s) return Equals(s);
            if (obj is FixedString32Bytes f32) return Equals(f32);
            if (obj is FixedString64Bytes f64) return Equals(f64);
            if (obj is FixedString128Bytes f128) return Equals(f128);
            if (obj is FixedString512Bytes f512) return Equals(f512);
            if (obj is FixedString4096Bytes f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        public struct Enumerator : IEnumerator
        {
            private FixedString64Bytes m_Target;
            private int m_Offset;
            private Unicode.Rune m_Current;
            public Enumerator(FixedString64Bytes other) { m_Target = other; m_Offset = 0; m_Current = Unicode.BadRune; }
            public Unicode.Rune Current => m_Current;
            object IEnumerator.Current => Current;
            public bool MoveNext()
            {
                if (m_Offset >= m_Target.Length) return false;
                Unicode.Utf8ToUcs(out m_Current, m_Target.GetUnsafePtr(), ref m_Offset, m_Target.Length);
                return true;
            }
            public void Reset() { m_Offset = 0; m_Current = Unicode.BadRune; }
            public void Dispose() { }
        }
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 128)]
    public unsafe struct FixedString128Bytes :
        INativeList<byte>,
        IUTF8Bytes,
        IEquatable<string>,
        IComparable<string>,
        IEquatable<FixedString32Bytes>,
        IEquatable<FixedString64Bytes>,
        IEquatable<FixedString128Bytes>,
        IEquatable<FixedString512Bytes>,
        IEquatable<FixedString4096Bytes>,
        IComparable<FixedString32Bytes>,
        IComparable<FixedString64Bytes>,
        IComparable<FixedString128Bytes>,
        IComparable<FixedString512Bytes>,
        IComparable<FixedString4096Bytes>
    {
        [SerializeField] internal ushort utf8LengthInBytes;
        [SerializeField] internal FixedBytes126 bytes;

        public static int UTF8MaxLengthInBytes => 125;

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => utf8LengthInBytes;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > 125u) throw new ArgumentOutOfRangeException(nameof(value));
                utf8LengthInBytes = (ushort)value;
                GetUnsafePtr()[utf8LengthInBytes] = 0;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => 125;
            set { if (value != 125) throw new ArgumentOutOfRangeException(nameof(value)); }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => utf8LengthInBytes == 0; }

        [CreateProperty]
        public string Value => ToString();

        public byte this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                return GetUnsafePtr()[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                GetUnsafePtr()[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref byte ElementAt(int index)
        {
            if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
            return ref GetUnsafePtr()[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly byte* GetUnsafePtr()
        {
            fixed (void* p = &bytes) return (byte*)p;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory)
        {
            if (newLength < 0 || newLength > 125) return false;
            int oldLen = utf8LengthInBytes;
            if (clearOptions == NativeArrayOptions.ClearMemory && newLength > oldLen)
                UnsafeUtility.MemClear(GetUnsafePtr() + oldLen, newLength - oldLen);
            utf8LengthInBytes = (ushort)newLength;
            GetUnsafePtr()[newLength] = 0;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() { utf8LengthInBytes = 0; GetUnsafePtr()[0] = 0; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in byte value)
        {
            if (utf8LengthInBytes >= 125) throw new IndexOutOfRangeException();
            byte* p = GetUnsafePtr();
            p[utf8LengthInBytes++] = value;
            p[utf8LengthInBytes] = 0;
        }

        public FixedList128Bytes<byte> AsFixedList()
        {
            var list = default(FixedList128Bytes<byte>);
            list.AddRange(GetUnsafePtr(), utf8LengthInBytes);
            return list;
        }

        public FixedString128Bytes(string source)
        {
            this = default;
            if (!string.IsNullOrEmpty(source)) this.CopyFromTruncated(source);
        }
        public FixedString128Bytes(Unicode.Rune rune, int count = 1)
        {
            this = default;
            this.Append(rune, count);
        }
        public FixedString128Bytes(in FixedString32Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString128Bytes(in FixedString64Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString128Bytes(in FixedString128Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString128Bytes(in FixedString512Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString128Bytes(in FixedString4096Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString128Bytes(in UnsafeText other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString128Bytes(NativeText.ReadOnly other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }

        public static implicit operator FixedString128Bytes(string b) => new FixedString128Bytes(b);
        public static implicit operator FixedString512Bytes(in FixedString128Bytes fs) => new FixedString512Bytes(in fs);
        public static implicit operator FixedString4096Bytes(in FixedString128Bytes fs) => new FixedString4096Bytes(in fs);

        public override string ToString() => FixedStringMethods.ConvertToString(ref this);
        public override int GetHashCode() => FixedStringMethods.ComputeHashCode(ref this);

        public int CompareTo(string other) => FixedStringMethods.CompareTo(ref this, other);
        public bool Equals(string other) => other != null && CompareTo(other) == 0;
        public static bool operator ==(in FixedString128Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString128Bytes a, string b) => !a.Equals(b);
        public int CompareTo(FixedString32Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString32Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString128Bytes a, in FixedString32Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString128Bytes a, in FixedString32Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString64Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString64Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString128Bytes a, in FixedString64Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString128Bytes a, in FixedString64Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString128Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString128Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString128Bytes a, in FixedString128Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString128Bytes a, in FixedString128Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString512Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString512Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString128Bytes a, in FixedString512Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString128Bytes a, in FixedString512Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString4096Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString4096Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString128Bytes a, in FixedString4096Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString128Bytes a, in FixedString4096Bytes b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is string s) return Equals(s);
            if (obj is FixedString32Bytes f32) return Equals(f32);
            if (obj is FixedString64Bytes f64) return Equals(f64);
            if (obj is FixedString128Bytes f128) return Equals(f128);
            if (obj is FixedString512Bytes f512) return Equals(f512);
            if (obj is FixedString4096Bytes f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        public struct Enumerator : IEnumerator
        {
            private FixedString128Bytes m_Target;
            private int m_Offset;
            private Unicode.Rune m_Current;
            public Enumerator(FixedString128Bytes other) { m_Target = other; m_Offset = 0; m_Current = Unicode.BadRune; }
            public Unicode.Rune Current => m_Current;
            object IEnumerator.Current => Current;
            public bool MoveNext()
            {
                if (m_Offset >= m_Target.Length) return false;
                Unicode.Utf8ToUcs(out m_Current, m_Target.GetUnsafePtr(), ref m_Offset, m_Target.Length);
                return true;
            }
            public void Reset() { m_Offset = 0; m_Current = Unicode.BadRune; }
            public void Dispose() { }
        }
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 512)]
    public unsafe struct FixedString512Bytes :
        INativeList<byte>,
        IUTF8Bytes,
        IEquatable<string>,
        IComparable<string>,
        IEquatable<FixedString32Bytes>,
        IEquatable<FixedString64Bytes>,
        IEquatable<FixedString128Bytes>,
        IEquatable<FixedString512Bytes>,
        IEquatable<FixedString4096Bytes>,
        IComparable<FixedString32Bytes>,
        IComparable<FixedString64Bytes>,
        IComparable<FixedString128Bytes>,
        IComparable<FixedString512Bytes>,
        IComparable<FixedString4096Bytes>
    {
        [SerializeField] internal ushort utf8LengthInBytes;
        [SerializeField] internal FixedBytes510 bytes;

        public static int UTF8MaxLengthInBytes => 509;

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => utf8LengthInBytes;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > 509u) throw new ArgumentOutOfRangeException(nameof(value));
                utf8LengthInBytes = (ushort)value;
                GetUnsafePtr()[utf8LengthInBytes] = 0;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => 509;
            set { if (value != 509) throw new ArgumentOutOfRangeException(nameof(value)); }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => utf8LengthInBytes == 0; }

        [CreateProperty]
        public string Value => ToString();

        public byte this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                return GetUnsafePtr()[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                GetUnsafePtr()[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref byte ElementAt(int index)
        {
            if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
            return ref GetUnsafePtr()[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly byte* GetUnsafePtr()
        {
            fixed (void* p = &bytes) return (byte*)p;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory)
        {
            if (newLength < 0 || newLength > 509) return false;
            int oldLen = utf8LengthInBytes;
            if (clearOptions == NativeArrayOptions.ClearMemory && newLength > oldLen)
                UnsafeUtility.MemClear(GetUnsafePtr() + oldLen, newLength - oldLen);
            utf8LengthInBytes = (ushort)newLength;
            GetUnsafePtr()[newLength] = 0;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() { utf8LengthInBytes = 0; GetUnsafePtr()[0] = 0; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in byte value)
        {
            if (utf8LengthInBytes >= 509) throw new IndexOutOfRangeException();
            byte* p = GetUnsafePtr();
            p[utf8LengthInBytes++] = value;
            p[utf8LengthInBytes] = 0;
        }

        public FixedList512Bytes<byte> AsFixedList()
        {
            var list = default(FixedList512Bytes<byte>);
            list.AddRange(GetUnsafePtr(), utf8LengthInBytes);
            return list;
        }

        public FixedString512Bytes(string source)
        {
            this = default;
            if (!string.IsNullOrEmpty(source)) this.CopyFromTruncated(source);
        }
        public FixedString512Bytes(Unicode.Rune rune, int count = 1)
        {
            this = default;
            this.Append(rune, count);
        }
        public FixedString512Bytes(in FixedString32Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString512Bytes(in FixedString64Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString512Bytes(in FixedString128Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString512Bytes(in FixedString512Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString512Bytes(in FixedString4096Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString512Bytes(in UnsafeText other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString512Bytes(NativeText.ReadOnly other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }

        public static implicit operator FixedString512Bytes(string b) => new FixedString512Bytes(b);
        public static implicit operator FixedString4096Bytes(in FixedString512Bytes fs) => new FixedString4096Bytes(in fs);

        public override string ToString() => FixedStringMethods.ConvertToString(ref this);
        public override int GetHashCode() => FixedStringMethods.ComputeHashCode(ref this);

        public int CompareTo(string other) => FixedStringMethods.CompareTo(ref this, other);
        public bool Equals(string other) => other != null && CompareTo(other) == 0;
        public static bool operator ==(in FixedString512Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString512Bytes a, string b) => !a.Equals(b);
        public int CompareTo(FixedString32Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString32Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString512Bytes a, in FixedString32Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString512Bytes a, in FixedString32Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString64Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString64Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString512Bytes a, in FixedString64Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString512Bytes a, in FixedString64Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString128Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString128Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString512Bytes a, in FixedString128Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString512Bytes a, in FixedString128Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString512Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString512Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString512Bytes a, in FixedString512Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString512Bytes a, in FixedString512Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString4096Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString4096Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString512Bytes a, in FixedString4096Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString512Bytes a, in FixedString4096Bytes b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is string s) return Equals(s);
            if (obj is FixedString32Bytes f32) return Equals(f32);
            if (obj is FixedString64Bytes f64) return Equals(f64);
            if (obj is FixedString128Bytes f128) return Equals(f128);
            if (obj is FixedString512Bytes f512) return Equals(f512);
            if (obj is FixedString4096Bytes f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        public struct Enumerator : IEnumerator
        {
            private FixedString512Bytes m_Target;
            private int m_Offset;
            private Unicode.Rune m_Current;
            public Enumerator(FixedString512Bytes other) { m_Target = other; m_Offset = 0; m_Current = Unicode.BadRune; }
            public Unicode.Rune Current => m_Current;
            object IEnumerator.Current => Current;
            public bool MoveNext()
            {
                if (m_Offset >= m_Target.Length) return false;
                Unicode.Utf8ToUcs(out m_Current, m_Target.GetUnsafePtr(), ref m_Offset, m_Target.Length);
                return true;
            }
            public void Reset() { m_Offset = 0; m_Current = Unicode.BadRune; }
            public void Dispose() { }
        }
    }

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Size = 4096)]
    public unsafe struct FixedString4096Bytes :
        INativeList<byte>,
        IUTF8Bytes,
        IEquatable<string>,
        IComparable<string>,
        IEquatable<FixedString32Bytes>,
        IEquatable<FixedString64Bytes>,
        IEquatable<FixedString128Bytes>,
        IEquatable<FixedString512Bytes>,
        IEquatable<FixedString4096Bytes>,
        IComparable<FixedString32Bytes>,
        IComparable<FixedString64Bytes>,
        IComparable<FixedString128Bytes>,
        IComparable<FixedString512Bytes>,
        IComparable<FixedString4096Bytes>
    {
        [SerializeField] internal ushort utf8LengthInBytes;
        [SerializeField] internal FixedBytes4094 bytes;

        public static int UTF8MaxLengthInBytes => 4093;

        public int Length
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => utf8LengthInBytes;
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)value > 4093u) throw new ArgumentOutOfRangeException(nameof(value));
                utf8LengthInBytes = (ushort)value;
                GetUnsafePtr()[utf8LengthInBytes] = 0;
            }
        }

        public int Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => 4093;
            set { if (value != 4093) throw new ArgumentOutOfRangeException(nameof(value)); }
        }

        public bool IsEmpty { [MethodImpl(MethodImplOptions.AggressiveInlining)] get => utf8LengthInBytes == 0; }

        [CreateProperty]
        public string Value => ToString();

        public byte this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                return GetUnsafePtr()[index];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
                GetUnsafePtr()[index] = value;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref byte ElementAt(int index)
        {
            if ((uint)index >= utf8LengthInBytes) throw new IndexOutOfRangeException();
            return ref GetUnsafePtr()[index];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly byte* GetUnsafePtr()
        {
            fixed (void* p = &bytes) return (byte*)p;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory)
        {
            if (newLength < 0 || newLength > 4093) return false;
            int oldLen = utf8LengthInBytes;
            if (clearOptions == NativeArrayOptions.ClearMemory && newLength > oldLen)
                UnsafeUtility.MemClear(GetUnsafePtr() + oldLen, newLength - oldLen);
            utf8LengthInBytes = (ushort)newLength;
            GetUnsafePtr()[newLength] = 0;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear() { utf8LengthInBytes = 0; GetUnsafePtr()[0] = 0; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(in byte value)
        {
            if (utf8LengthInBytes >= 4093) throw new IndexOutOfRangeException();
            byte* p = GetUnsafePtr();
            p[utf8LengthInBytes++] = value;
            p[utf8LengthInBytes] = 0;
        }

        public FixedList4096Bytes<byte> AsFixedList()
        {
            var list = default(FixedList4096Bytes<byte>);
            list.AddRange(GetUnsafePtr(), utf8LengthInBytes);
            return list;
        }

        public FixedString4096Bytes(string source)
        {
            this = default;
            if (!string.IsNullOrEmpty(source)) this.CopyFromTruncated(source);
        }
        public FixedString4096Bytes(Unicode.Rune rune, int count = 1)
        {
            this = default;
            this.Append(rune, count);
        }
        public FixedString4096Bytes(in FixedString32Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString4096Bytes(in FixedString64Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString4096Bytes(in FixedString128Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString4096Bytes(in FixedString512Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString4096Bytes(in FixedString4096Bytes other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString4096Bytes(in UnsafeText other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }
        public FixedString4096Bytes(NativeText.ReadOnly other)
        {
            this = default;
            this.CopyFromTruncated(in other);
        }

        public static implicit operator FixedString4096Bytes(string b) => new FixedString4096Bytes(b);

        public override string ToString() => FixedStringMethods.ConvertToString(ref this);
        public override int GetHashCode() => FixedStringMethods.ComputeHashCode(ref this);

        public int CompareTo(string other) => FixedStringMethods.CompareTo(ref this, other);
        public bool Equals(string other) => other != null && CompareTo(other) == 0;
        public static bool operator ==(in FixedString4096Bytes a, string b) => a.Equals(b);
        public static bool operator !=(in FixedString4096Bytes a, string b) => !a.Equals(b);
        public int CompareTo(FixedString32Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString32Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString4096Bytes a, in FixedString32Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString4096Bytes a, in FixedString32Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString64Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString64Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString4096Bytes a, in FixedString64Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString4096Bytes a, in FixedString64Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString128Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString128Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString4096Bytes a, in FixedString128Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString4096Bytes a, in FixedString128Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString512Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString512Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString4096Bytes a, in FixedString512Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString4096Bytes a, in FixedString512Bytes b) => !a.Equals(b);
        public int CompareTo(FixedString4096Bytes other) => FixedStringMethods.CompareTo(ref this, in other);
        public bool Equals(FixedString4096Bytes other) => FixedStringMethods.Equals(ref this, in other);
        public static bool operator ==(in FixedString4096Bytes a, in FixedString4096Bytes b) => a.Equals(b);
        public static bool operator !=(in FixedString4096Bytes a, in FixedString4096Bytes b) => !a.Equals(b);

        public override bool Equals(object obj)
        {
            if (obj is string s) return Equals(s);
            if (obj is FixedString32Bytes f32) return Equals(f32);
            if (obj is FixedString64Bytes f64) return Equals(f64);
            if (obj is FixedString128Bytes f128) return Equals(f128);
            if (obj is FixedString512Bytes f512) return Equals(f512);
            if (obj is FixedString4096Bytes f4096) return Equals(f4096);
            return false;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        public struct Enumerator : IEnumerator
        {
            private FixedString4096Bytes m_Target;
            private int m_Offset;
            private Unicode.Rune m_Current;
            public Enumerator(FixedString4096Bytes other) { m_Target = other; m_Offset = 0; m_Current = Unicode.BadRune; }
            public Unicode.Rune Current => m_Current;
            object IEnumerator.Current => Current;
            public bool MoveNext()
            {
                if (m_Offset >= m_Target.Length) return false;
                Unicode.Utf8ToUcs(out m_Current, m_Target.GetUnsafePtr(), ref m_Offset, m_Target.Length);
                return true;
            }
            public void Reset() { m_Offset = 0; m_Current = Unicode.BadRune; }
            public void Dispose() { }
        }
    }

}
