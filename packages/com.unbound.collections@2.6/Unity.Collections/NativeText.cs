using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace Unity.Collections.LowLevel.Unsafe
{
    public unsafe struct UnsafeText : INativeDisposable, IUTF8Bytes, INativeList<byte>
    {
        public const int MaxCapacity = int.MaxValue - 1;

        internal UnsafeList<byte> m_UntypedListData;

        public UnsafeText(int capacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_UntypedListData = new UnsafeList<byte>(capacity + 1, allocator, NativeArrayOptions.UninitializedMemory);
            m_UntypedListData.Resize(1, NativeArrayOptions.ClearMemory);
        }

        public bool IsCreated => m_UntypedListData.IsCreated;
        public bool IsEmpty => !IsCreated || Length == 0;

        public int Length
        {
            get => IsCreated ? Math.Max(0, m_UntypedListData.Length - 1) : 0;
            set
            {
                if (value < 0 || value > MaxCapacity)
                    throw new ArgumentOutOfRangeException(nameof(value));
                m_UntypedListData.Resize(value + 1, NativeArrayOptions.UninitializedMemory);
                m_UntypedListData[value] = 0;
            }
        }

        public int Capacity
        {
            get => IsCreated ? Math.Max(0, m_UntypedListData.Capacity - 1) : 0;
            set => m_UntypedListData.Capacity = value + 1;
        }

        public byte this[int index]
        {
            get => m_UntypedListData[index];
            set => m_UntypedListData[index] = value;
        }

        public ref byte ElementAt(int index) => ref m_UntypedListData.ElementAt(index);

        public byte* GetUnsafePtr() => m_UntypedListData.Ptr;

        public void Clear() => Length = 0;

        public bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory)
        {
            if (newLength < 0 || newLength > MaxCapacity) return false;
            int oldLen = Length;
            m_UntypedListData.Resize(newLength + 1, clearOptions);
            if (clearOptions == NativeArrayOptions.ClearMemory && newLength > oldLen)
                UnsafeUtility.MemClear(m_UntypedListData.Ptr + oldLen, newLength - oldLen);
            m_UntypedListData.Ptr[newLength] = 0;
            return true;
        }

        public void Dispose() => m_UntypedListData.Dispose();
        public JobHandle Dispose(JobHandle inputDeps) => m_UntypedListData.Dispose(inputDeps);

        public override string ToString()
        {
            if (!IsCreated || Length == 0) return string.Empty;
            return FixedStringMethods.ConvertToString(ref this);
        }
    }
}

namespace Unity.Collections
{
    internal unsafe struct NativeTextDisposeJob : IJob
    {
        [NativeDisableUnsafePtrRestriction]
        public UnsafeText* Data;
        public AllocatorManager.AllocatorHandle Allocator;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        public AtomicSafetyHandle Safety;
#endif

        public void Execute()
        {
            if (Data != null)
            {
                Data->Dispose();
                AllocatorManager.Free(Allocator, Data, 1);
            }
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsDefaultValue(in Safety) && !AtomicSafetyHandle.IsTempMemoryHandle(Safety))
                AtomicSafetyHandle.Release(Safety);
#endif
        }
    }

    [NativeContainer]
    public unsafe struct NativeText :
        INativeDisposable,
        IUTF8Bytes,
        INativeList<byte>,
        IEquatable<string>,
        IComparable<string>,
        IEquatable<NativeText>,
        IComparable<NativeText>,
        IEquatable<FixedString32Bytes>,
        IComparable<FixedString32Bytes>,
        IEquatable<FixedString64Bytes>,
        IComparable<FixedString64Bytes>,
        IEquatable<FixedString128Bytes>,
        IComparable<FixedString128Bytes>,
        IEquatable<FixedString512Bytes>,
        IComparable<FixedString512Bytes>,
        IEquatable<FixedString4096Bytes>,
        IComparable<FixedString4096Bytes>
    {
        public const int MaxCapacity = int.MaxValue - 1;

        [NativeDisableUnsafePtrRestriction]
        internal UnsafeText* m_Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        internal AtomicSafetyHandle m_Safety;
#endif

        public NativeText(int capacity, AllocatorManager.AllocatorHandle allocator)
        {
            m_Data = AllocatorManager.Allocate<UnsafeText>(allocator, 1);
            *m_Data = new UnsafeText(capacity, allocator);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            m_Safety = allocator.ToAllocator == Allocator.Temp
                ? AtomicSafetyHandle.GetTempMemoryHandle()
                : AtomicSafetyHandle.Create();
#endif
        }

        public NativeText(int capacity, Allocator allocator) : this(capacity, (AllocatorManager.AllocatorHandle)allocator) { }
        public NativeText(AllocatorManager.AllocatorHandle allocator) : this(512, allocator) { }
        public NativeText(Allocator allocator) : this(512, (AllocatorManager.AllocatorHandle)allocator) { }

        public NativeText(string source, AllocatorManager.AllocatorHandle allocator)
            : this(source != null ? source.Length * 3 + 1 : 16, allocator)
        {
            if (!string.IsNullOrEmpty(source))
                this.Append(source);
        }

        public NativeText(string source, Allocator allocator) : this(source, (AllocatorManager.AllocatorHandle)allocator) { }

        public NativeText(in FixedString32Bytes source, AllocatorManager.AllocatorHandle allocator) : this(source.Length, allocator) { this.Append(in source); }
        public NativeText(in FixedString32Bytes source, Allocator allocator) : this(in source, (AllocatorManager.AllocatorHandle)allocator) { }
        public NativeText(in FixedString64Bytes source, AllocatorManager.AllocatorHandle allocator) : this(source.Length, allocator) { this.Append(in source); }
        public NativeText(in FixedString64Bytes source, Allocator allocator) : this(in source, (AllocatorManager.AllocatorHandle)allocator) { }
        public NativeText(in FixedString128Bytes source, AllocatorManager.AllocatorHandle allocator) : this(source.Length, allocator) { this.Append(in source); }
        public NativeText(in FixedString128Bytes source, Allocator allocator) : this(in source, (AllocatorManager.AllocatorHandle)allocator) { }
        public NativeText(in FixedString512Bytes source, AllocatorManager.AllocatorHandle allocator) : this(source.Length, allocator) { this.Append(in source); }
        public NativeText(in FixedString512Bytes source, Allocator allocator) : this(in source, (AllocatorManager.AllocatorHandle)allocator) { }
        public NativeText(in FixedString4096Bytes source, AllocatorManager.AllocatorHandle allocator) : this(source.Length, allocator) { this.Append(in source); }
        public NativeText(in FixedString4096Bytes source, Allocator allocator) : this(in source, (AllocatorManager.AllocatorHandle)allocator) { }

        public bool IsCreated => m_Data != null && m_Data->IsCreated;
        public bool IsEmpty { get { if (!IsCreated) return true; CheckRead(); return m_Data->IsEmpty; } }
        public int Length { get { if (!IsCreated) return 0; CheckRead(); return m_Data->Length; } set { CheckWrite(); m_Data->Length = value; } }
        public int Capacity { get { if (!IsCreated) return 0; CheckRead(); return m_Data->Capacity; } set { CheckWrite(); m_Data->Capacity = value; } }
        public string Value => ToString();

        public byte this[int index]
        {
            get { CheckRead(); return (*m_Data)[index]; }
            set { CheckWrite(); (*m_Data)[index] = value; }
        }

        public ref byte ElementAt(int index) { CheckWrite(); return ref m_Data->ElementAt(index); }
        public byte* GetUnsafePtr() { CheckRead(); return m_Data != null ? m_Data->GetUnsafePtr() : null; }
        public void Clear() { CheckWrite(); m_Data->Clear(); }
        public void Add(in byte value) { CheckWrite(); int len = Length; TryResize(len + 1, NativeArrayOptions.UninitializedMemory); this[len] = value; }
        public bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory) { CheckWrite(); return m_Data->TryResize(newLength, clearOptions); }

        public ReadOnly AsReadOnly()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new ReadOnly(m_Data, m_Safety);
#else
            return new ReadOnly(m_Data);
#endif
        }

        public Enumerator GetEnumerator() { CheckRead(); return new Enumerator(this); }

        public void Dispose()
        {
            if (m_Data == null) return;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            if (!AtomicSafetyHandle.IsTempMemoryHandle(m_Safety))
            {
                AtomicSafetyHandle.CheckDeallocateAndThrow(m_Safety);
                AtomicSafetyHandle.Release(m_Safety);
            }
            m_Safety = default;
#endif
            var alloc = m_Data->m_UntypedListData.Allocator;
            m_Data->Dispose();
            AllocatorManager.Free(alloc, m_Data, 1);
            m_Data = null;
        }

        public JobHandle Dispose(JobHandle inputDeps)
        {
            if (m_Data == null) return inputDeps;
            var alloc = m_Data->m_UntypedListData.Allocator;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var safety = m_Safety;
            m_Safety = default;
            var handle = new NativeTextDisposeJob { Data = m_Data, Allocator = alloc, Safety = safety }.Schedule(inputDeps);
#else
            var handle = new NativeTextDisposeJob { Data = m_Data, Allocator = alloc }.Schedule(inputDeps);
#endif
            m_Data = null;
            return handle;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckRead()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private readonly void CheckWrite()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
        }

        public override string ToString() => IsCreated ? m_Data->ToString() : string.Empty;
        public override int GetHashCode() => (int)CollectionHelper.Hash(GetUnsafePtr(), Length);

        public int CompareTo(string other) => other == null ? 1 : FixedStringMethods.CompareTo(ref this, other);
        public bool Equals(string other) => CompareTo(other) == 0;
        public int CompareTo(NativeText other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public bool Equals(NativeText other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public int CompareTo(ReadOnly other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public bool Equals(ReadOnly other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);

        public int CompareTo(FixedString32Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public bool Equals(FixedString32Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public int CompareTo(FixedString64Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public bool Equals(FixedString64Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public int CompareTo(FixedString128Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public bool Equals(FixedString128Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public int CompareTo(FixedString512Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public bool Equals(FixedString512Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public int CompareTo(FixedString4096Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
        public bool Equals(FixedString4096Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);

        public override bool Equals(object other)
        {
            if (other is string s) return Equals(s);
            if (other is NativeText nt) return Equals(nt);
            if (other is ReadOnly ro) return Equals(ro);
            if (other is FixedString32Bytes f32) return Equals(f32);
            if (other is FixedString64Bytes f64) return Equals(f64);
            if (other is FixedString128Bytes f128) return Equals(f128);
            if (other is FixedString512Bytes f512) return Equals(f512);
            if (other is FixedString4096Bytes f4096) return Equals(f4096);
            return false;
        }

        public static bool operator ==(in NativeText a, in FixedString32Bytes b) => a.Equals(b);
        public static bool operator !=(in NativeText a, in FixedString32Bytes b) => !a.Equals(b);
        public static bool operator ==(in NativeText a, in FixedString64Bytes b) => a.Equals(b);
        public static bool operator !=(in NativeText a, in FixedString64Bytes b) => !a.Equals(b);
        public static bool operator ==(in NativeText a, in FixedString128Bytes b) => a.Equals(b);
        public static bool operator !=(in NativeText a, in FixedString128Bytes b) => !a.Equals(b);
        public static bool operator ==(in NativeText a, in FixedString512Bytes b) => a.Equals(b);
        public static bool operator !=(in NativeText a, in FixedString512Bytes b) => !a.Equals(b);
        public static bool operator ==(in NativeText a, in FixedString4096Bytes b) => a.Equals(b);
        public static bool operator !=(in NativeText a, in FixedString4096Bytes b) => !a.Equals(b);

        public struct Enumerator : IEnumerator<Unicode.Rune>
        {
            private readonly ReadOnly m_Target;
            private int m_Offset;
            private Unicode.Rune m_Current;

            public Enumerator(NativeText source)
            {
                m_Target = source.AsReadOnly();
                m_Offset = 0;
                m_Current = Unicode.BadRune;
            }

            public Enumerator(ReadOnly source)
            {
                m_Target = source;
                m_Offset = 0;
                m_Current = Unicode.BadRune;
            }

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

        [NativeContainer]
        [NativeContainerIsReadOnly]
        public struct ReadOnly :
            IUTF8Bytes,
            INativeList<byte>,
            IEquatable<string>,
            IComparable<string>,
            IEquatable<NativeText>,
            IComparable<NativeText>,
            IEquatable<FixedString32Bytes>,
            IComparable<FixedString32Bytes>,
            IEquatable<FixedString64Bytes>,
            IComparable<FixedString64Bytes>,
            IEquatable<FixedString128Bytes>,
            IComparable<FixedString128Bytes>,
            IEquatable<FixedString512Bytes>,
            IComparable<FixedString512Bytes>,
            IEquatable<FixedString4096Bytes>,
            IComparable<FixedString4096Bytes>
        {
            [NativeDisableUnsafePtrRestriction]
            internal UnsafeText* m_Data;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            internal AtomicSafetyHandle m_Safety;
            internal ReadOnly(UnsafeText* data, AtomicSafetyHandle safety) { m_Data = data; m_Safety = safety; }
#else
            internal ReadOnly(UnsafeText* data) { m_Data = data; }
#endif
            public bool IsEmpty { get { CheckRead(); return m_Data == null || m_Data->IsEmpty; } set => throw new NotSupportedException(); }
            public int Length { get { CheckRead(); return m_Data != null ? m_Data->Length : 0; } set => throw new NotSupportedException(); }
            public int Capacity { get { CheckRead(); return m_Data != null ? m_Data->Capacity : 0; } set => throw new NotSupportedException(); }
            public string Value => ToString();
            public byte this[int index] { get { CheckRead(); return (*m_Data)[index]; } set => throw new NotSupportedException(); }
            public ref byte ElementAt(int index) => throw new NotSupportedException();
            public byte* GetUnsafePtr() { CheckRead(); return m_Data != null ? m_Data->GetUnsafePtr() : null; }
            public void Clear() => throw new NotSupportedException();
            public bool TryResize(int newLength, NativeArrayOptions clearOptions = NativeArrayOptions.ClearMemory) => false;
            public Enumerator GetEnumerator() { CheckRead(); return new Enumerator(this); }
            public override string ToString() { CheckRead(); return m_Data != null ? m_Data->ToString() : string.Empty; }
            [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
            private readonly void CheckRead()
            {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
                AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            }
            public override int GetHashCode() => (int)CollectionHelper.Hash(GetUnsafePtr(), Length);

            public int CompareTo(string other) => other == null ? 1 : FixedStringMethods.CompareTo(ref this, other);
            public bool Equals(string other) => CompareTo(other) == 0;
            public int CompareTo(NativeText other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public bool Equals(NativeText other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public int CompareTo(ReadOnly other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public bool Equals(ReadOnly other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public int CompareTo(FixedString32Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public bool Equals(FixedString32Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public int CompareTo(FixedString64Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public bool Equals(FixedString64Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public int CompareTo(FixedString128Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public bool Equals(FixedString128Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public int CompareTo(FixedString512Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public bool Equals(FixedString512Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public int CompareTo(FixedString4096Bytes other) => UTF8ArrayUnsafeUtility.StrCmp(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);
            public bool Equals(FixedString4096Bytes other) => UTF8ArrayUnsafeUtility.EqualsUTF8Bytes(GetUnsafePtr(), Length, other.GetUnsafePtr(), other.Length);

            public override bool Equals(object other)
            {
                if (other is string s) return Equals(s);
                if (other is NativeText nt) return Equals(nt);
                if (other is ReadOnly ro) return Equals(ro);
                if (other is FixedString32Bytes f32) return Equals(f32);
                if (other is FixedString64Bytes f64) return Equals(f64);
                if (other is FixedString128Bytes f128) return Equals(f128);
                if (other is FixedString512Bytes f512) return Equals(f512);
                if (other is FixedString4096Bytes f4096) return Equals(f4096);
                return false;
            }

            public static bool operator ==(in ReadOnly a, in FixedString32Bytes b) => a.Equals(b);
            public static bool operator !=(in ReadOnly a, in FixedString32Bytes b) => !a.Equals(b);
            public static bool operator ==(in ReadOnly a, in FixedString64Bytes b) => a.Equals(b);
            public static bool operator !=(in ReadOnly a, in FixedString64Bytes b) => !a.Equals(b);
            public static bool operator ==(in ReadOnly a, in FixedString128Bytes b) => a.Equals(b);
            public static bool operator !=(in ReadOnly a, in FixedString128Bytes b) => !a.Equals(b);
            public static bool operator ==(in ReadOnly a, in FixedString512Bytes b) => a.Equals(b);
            public static bool operator !=(in ReadOnly a, in FixedString512Bytes b) => !a.Equals(b);
            public static bool operator ==(in ReadOnly a, in FixedString4096Bytes b) => a.Equals(b);
            public static bool operator !=(in ReadOnly a, in FixedString4096Bytes b) => !a.Equals(b);
        }
    }
}
