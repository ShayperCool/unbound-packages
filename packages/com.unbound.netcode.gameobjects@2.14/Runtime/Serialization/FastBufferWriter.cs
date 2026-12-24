using System;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Unity.Netcode
{
    public unsafe struct FastBufferWriter : IDisposable
    {
        public struct ForPrimitives { }
        public struct ForEnums { }
        public struct ForStructs { }
        public struct ForNetworkSerializable { }
        public struct ForFixedStrings { }
        public struct ForGeneric { }

        internal struct WriterHandle
        {
            public byte* BufferPointer;
            public int Position;
            public int Length;
            public int Capacity;
            public int MaxCapacity;
            public int AllowedWriteMark;
            public Allocator Allocator;
            public int InBitwiseContext;
        }

        internal WriterHandle* Handle;

        public int Length => Handle != null ? Handle->Length : 0;
        public int Position => Handle != null ? Handle->Position : 0;
        public int Capacity => Handle != null ? Handle->Capacity : 0;
        public int MaxCapacity => Handle != null ? Handle->MaxCapacity : 0;
        public bool IsInitialized => Handle != null;

        public FastBufferWriter(int size, Allocator allocator, int maxSize = -1)
        {
            if (size < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(size), "Size must be non-negative.");
            }

            int maxCap = maxSize < 0 ? size : (maxSize < size ? size : maxSize);
            Handle = (WriterHandle*)UnsafeUtility.Malloc(sizeof(WriterHandle), UnsafeUtility.AlignOf<WriterHandle>(), allocator);
            Handle->BufferPointer = size > 0
                ? (byte*)UnsafeUtility.Malloc(size, 8, allocator)
                : null;
            Handle->Position = 0;
            Handle->Length = 0;
            Handle->Capacity = size;
            Handle->MaxCapacity = maxCap;
            Handle->AllowedWriteMark = 0;
            Handle->Allocator = allocator;
            Handle->InBitwiseContext = 0;
        }

        public void Dispose()
        {
            if (Handle != null)
            {
                Allocator alloc = Handle->Allocator;
                if (Handle->BufferPointer != null)
                {
                    UnsafeUtility.Free(Handle->BufferPointer, alloc);
                    Handle->BufferPointer = null;
                }
                UnsafeUtility.Free(Handle, alloc);
                Handle = null;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte* GetUnsafePtr()
        {
            return Handle != null ? Handle->BufferPointer : null;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte* GetUnsafePtrAtCurrentPosition()
        {
            return Handle != null && Handle->BufferPointer != null
                ? Handle->BufferPointer + Handle->Position
                : null;
        }

        public void Seek(int where)
        {
            if (Handle == null) return;
            if (where < 0 || where > Handle->Capacity)
            {
                throw new OverflowException($"Seek position {where} is outside buffer capacity {Handle->Capacity}.");
            }
            Handle->Position = where;
            Handle->AllowedWriteMark = where;
        }

        public void Truncate(int where = -1)
        {
            if (Handle == null) return;
            int target = where < 0 ? Handle->Position : where;
            if (target < 0 || target > Handle->Capacity)
            {
                throw new OverflowException($"Truncate position {target} is outside buffer capacity {Handle->Capacity}.");
            }
            Handle->Length = target;
            if (Handle->Position > target)
            {
                Handle->Position = target;
            }
            Handle->AllowedWriteMark = Handle->Position;
        }

        public byte[] ToArray()
        {
            if (Handle == null || Handle->Length <= 0 || Handle->BufferPointer == null)
            {
                return Array.Empty<byte>();
            }
            byte[] arr = new byte[Handle->Length];
            fixed (byte* dst = arr)
            {
                UnsafeUtility.MemCpy(dst, Handle->BufferPointer, Handle->Length);
            }
            return arr;
        }

        public void CopyFrom(FastBufferWriter other)
        {
            if (Handle == null || other.Handle == null || other.Handle->Length == 0) return;
            if (!TryBeginWriteInternal(other.Handle->Length))
            {
                throw new OverflowException("Not enough capacity to copy from source FastBufferWriter.");
            }
            WriteBytes(other.Handle->BufferPointer, other.Handle->Length);
        }

        public void CopyTo(FastBufferWriter other)
        {
            other.CopyFrom(this);
        }

        internal bool EnsureCapacity(int requiredTotalBytes)
        {
            if (Handle == null) return false;
            if (requiredTotalBytes <= Handle->Capacity) return true;
            if (requiredTotalBytes > Handle->MaxCapacity) return false;

            int newCap = Handle->Capacity > 0 ? Handle->Capacity * 2 : 64;
            if (newCap < requiredTotalBytes) newCap = requiredTotalBytes;
            if (newCap > Handle->MaxCapacity) newCap = Handle->MaxCapacity;

            byte* newBuf = (byte*)UnsafeUtility.Malloc(newCap, 8, Handle->Allocator);
            if (Handle->BufferPointer != null)
            {
                int bytesToCopy = Math.Max(Handle->Length, Handle->Position);
                if (bytesToCopy > Handle->Capacity) bytesToCopy = Handle->Capacity;
                if (bytesToCopy > 0)
                {
                    UnsafeUtility.MemCpy(newBuf, Handle->BufferPointer, bytesToCopy);
                }
                UnsafeUtility.Free(Handle->BufferPointer, Handle->Allocator);
            }
            Handle->BufferPointer = newBuf;
            Handle->Capacity = newCap;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryBeginWrite(int bytes)
        {
            if (Handle == null || bytes < 0) return false;
            long needed = (long)Handle->Position + bytes;
            if (needed > Handle->Capacity)
            {
                if (needed > Handle->MaxCapacity || !EnsureCapacity((int)needed))
                {
                    return false;
                }
            }
            Handle->AllowedWriteMark = (int)needed;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryBeginWriteInternal(int bytes) => TryBeginWrite(bytes);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryBeginWriteValue<T>(in T value) where T : unmanaged
        {
            return TryBeginWrite(sizeof(T));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckWriteAllowed(int bytes)
        {
            if (Handle == null || Handle->Position + bytes > Handle->AllowedWriteMark)
            {
                throw new OverflowException($"Attempted to write {bytes} bytes past AllowedWriteMark (Position={Position}, AllowedWriteMark={(Handle != null ? Handle->AllowedWriteMark : 0)}). Call TryBeginWrite first or use *Safe methods.");
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Advance(int bytes)
        {
            Handle->Position += bytes;
            if (Handle->Position > Handle->Length)
            {
                Handle->Length = Handle->Position;
            }
        }

        public BitWriter EnterBitwiseContext()
        {
            return new BitWriter(this);
        }

        // ---- Raw Bytes ----

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteByte(byte value)
        {
            CheckWriteAllowed(1);
            Handle->BufferPointer[Handle->Position] = value;
            Advance(1);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteByteSafe(byte value)
        {
            if (!TryBeginWrite(1)) throw new OverflowException("FastBufferWriter overflow writing byte.");
            WriteByte(value);
        }

        public void WriteBytes(byte* value, int size, int offset = 0)
        {
            if (size <= 0) return;
            CheckWriteAllowed(size);
            UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, value + offset, size);
            Advance(size);
        }

        public void WriteBytesSafe(byte* value, int size, int offset = 0)
        {
            if (size <= 0) return;
            if (!TryBeginWrite(size)) throw new OverflowException("FastBufferWriter overflow writing bytes.");
            WriteBytes(value, size, offset);
        }

        public void WriteBytes(byte[] value, int size = -1, int offset = 0)
        {
            if (value == null) return;
            int count = size < 0 ? value.Length - offset : size;
            if (count <= 0) return;
            CheckWriteAllowed(count);
            fixed (byte* src = value)
            {
                UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, src + offset, count);
            }
            Advance(count);
        }

        public void WriteBytesSafe(byte[] value, int size = -1, int offset = 0)
        {
            if (value == null) return;
            int count = size < 0 ? value.Length - offset : size;
            if (count <= 0) return;
            if (!TryBeginWrite(count)) throw new OverflowException("FastBufferWriter overflow writing byte array.");
            WriteBytes(value, count, offset);
        }

        public void WriteBytes(NativeArray<byte> value, int size = -1, int offset = 0)
        {
            int count = size < 0 ? value.Length - offset : size;
            if (count <= 0) return;
            WriteBytes((byte*)value.GetUnsafeReadOnlyPtr(), count, offset);
        }

        public void WriteBytesSafe(NativeArray<byte> value, int size = -1, int offset = 0)
        {
            int count = size < 0 ? value.Length - offset : size;
            if (count <= 0) return;
            WriteBytesSafe((byte*)value.GetUnsafeReadOnlyPtr(), count, offset);
        }

        public void WriteBytes(NativeList<byte> value, int size = -1, int offset = 0)
        {
            int count = size < 0 ? value.Length - offset : size;
            if (count <= 0) return;
            WriteBytes((byte*)value.GetUnsafeReadOnlyPtr(), count, offset);
        }

        public void WriteBytesSafe(NativeList<byte> value, int size = -1, int offset = 0)
        {
            int count = size < 0 ? value.Length - offset : size;
            if (count <= 0) return;
            WriteBytesSafe((byte*)value.GetUnsafeReadOnlyPtr(), count, offset);
        }

        public void WritePartialValue<T>(T value, int bytesToWrite, int offsetBytes = 0) where T : unmanaged
        {
            if (bytesToWrite <= 0) return;
            CheckWriteAllowed(bytesToWrite);
            byte* src = (byte*)&value;
            UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, src + offsetBytes, bytesToWrite);
            Advance(bytesToWrite);
        }

        // ---- Unmanaged Helpers ----

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void WriteUnmanaged<T>(in T value) where T : unmanaged
        {
            int sz = sizeof(T);
            CheckWriteAllowed(sz);
            *(T*)(Handle->BufferPointer + Handle->Position) = value;
            Advance(sz);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void WriteUnmanagedSafe<T>(in T value) where T : unmanaged
        {
            int sz = sizeof(T);
            if (!TryBeginWrite(sz)) throw new OverflowException($"FastBufferWriter overflow writing {typeof(T).Name}.");
            *(T*)(Handle->BufferPointer + Handle->Position) = value;
            Advance(sz);
        }

        private void WriteUnmanagedArray<T>(T[] value, bool safe) where T : unmanaged
        {
            int len = value == null ? -1 : value.Length;
            int totalBytes = sizeof(int) + (len > 0 ? len * sizeof(T) : 0);
            if (safe)
            {
                if (!TryBeginWrite(totalBytes)) throw new OverflowException($"FastBufferWriter overflow writing {typeof(T).Name}[].");
            }
            else
            {
                CheckWriteAllowed(totalBytes);
            }
            WriteUnmanaged(in len);
            if (len > 0)
            {
                int byteLen = len * sizeof(T);
                fixed (T* src = value)
                {
                    UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, src, byteLen);
                }
                Advance(byteLen);
            }
        }

        // ---- Strings ----

        public void WriteValue(string s, bool oneByteChars = false)
        {
            if (s == null)
            {
                int neg = -1;
                WriteUnmanaged(in neg);
                return;
            }
            int len = s.Length;
            int charBytes = oneByteChars ? len : len * sizeof(char);
            CheckWriteAllowed(sizeof(int) + charBytes);
            WriteUnmanaged(in len);
            if (len > 0)
            {
                if (oneByteChars)
                {
                    byte* dst = Handle->BufferPointer + Handle->Position;
                    for (int i = 0; i < len; i++)
                    {
                        dst[i] = (byte)s[i];
                    }
                }
                else
                {
                    fixed (char* src = s)
                    {
                        UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, src, charBytes);
                    }
                }
                Advance(charBytes);
            }
        }

        public void WriteValueSafe(string s, bool oneByteChars = false)
        {
            int size = GetWriteSize(s, oneByteChars);
            if (!TryBeginWrite(size)) throw new OverflowException("FastBufferWriter overflow writing string.");
            WriteValue(s, oneByteChars);
        }

        // ---- Unity Types (WriteValue) ----

        public void WriteValue(in Color value) => WriteUnmanaged(in value);
        public void WriteValue(in Color32 value) => WriteUnmanaged(in value);
        public void WriteValue(Color[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(Color32[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Pose value) => WriteUnmanaged(in value);
        public void WriteValue(Pose[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Quaternion value) => WriteUnmanaged(in value);
        public void WriteValue(Quaternion[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Ray value) => WriteUnmanaged(in value);
        public void WriteValue(Ray[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Ray2D value) => WriteUnmanaged(in value);
        public void WriteValue(Ray2D[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Vector2 value) => WriteUnmanaged(in value);
        public void WriteValue(Vector2[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Vector2Int value) => WriteUnmanaged(in value);
        public void WriteValue(Vector2Int[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Vector3 value) => WriteUnmanaged(in value);
        public void WriteValue(Vector3[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Vector3Int value) => WriteUnmanaged(in value);
        public void WriteValue(Vector3Int[] value) => WriteUnmanagedArray(value, false);
        public void WriteValue(in Vector4 value) => WriteUnmanaged(in value);
        public void WriteValue(Vector4[] value) => WriteUnmanagedArray(value, false);

        // ---- Unity Types (WriteValueSafe) ----

        public void WriteValueSafe(in Color value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(in Color32 value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Color[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(Color32[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Pose value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Pose[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Quaternion value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Quaternion[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Ray value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Ray[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Ray2D value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Ray2D[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Vector2 value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Vector2[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Vector2Int value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Vector2Int[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Vector3 value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Vector3[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Vector3Int value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Vector3Int[] value) => WriteUnmanagedArray(value, true);
        public void WriteValueSafe(in Vector4 value) => WriteUnmanagedSafe(in value);
        public void WriteValueSafe(Vector4[] value) => WriteUnmanagedArray(value, true);

        // ---- Generic WriteValue ----

        public void WriteValue<T>(in T value, ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T>
            => WriteUnmanaged(in value);

        public void WriteValue<T>(in T value, ForEnums unused = default) where T : unmanaged, Enum
            => WriteUnmanaged(in value);

        public void WriteValue<T>(in T value, ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy
            => WriteUnmanaged(in value);

        public void WriteValue<T>(in T value, ForNetworkSerializable unused = default) where T : INetworkSerializable
            => WriteNetworkSerializable(in value);

        public void WriteValue<T>(in T value, ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            T copy = value;
            int len = copy.Length;
            CheckWriteAllowed(sizeof(int) + len);
            WriteUnmanaged(in len);
            if (len > 0)
            {
                UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, copy.GetUnsafePtr(), len);
                Advance(len);
            }
        }

        public void WriteValue<T>(T[] value, ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T>
            => WriteUnmanagedArray(value, false);

        public void WriteValue<T>(T[] value, ForEnums unused = default) where T : unmanaged, Enum
            => WriteUnmanagedArray(value, false);

        public void WriteValue<T>(T[] value, ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy
            => WriteUnmanagedArray(value, false);

        public void WriteValue<T>(T[] value, ForNetworkSerializable unused = default) where T : INetworkSerializable
            => WriteNetworkSerializable(value);

        public void WriteValue<T>(T[] value, ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = value == null ? -1 : value.Length;
            WriteUnmanaged(in len);
            if (len > 0)
            {
                for (int i = 0; i < len; i++)
                {
                    WriteValue(in value[i], default(ForFixedStrings));
                }
            }
        }

        public void WriteValue<T>(in NativeArray<T> value, ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = value.IsCreated ? value.Length : -1;
            WriteUnmanaged(in len);
            if (len > 0)
            {
                for (int i = 0; i < len; i++)
                {
                    T elem = value[i];
                    WriteValue(in elem, default(ForFixedStrings));
                }
            }
        }

        public void WriteValue<T>(NativeArray<T> value, ForGeneric unused = default) where T : unmanaged
        {
            int len = value.IsCreated ? value.Length : -1;
            int totalBytes = sizeof(int) + (len > 0 ? len * sizeof(T) : 0);
            CheckWriteAllowed(totalBytes);
            WriteUnmanaged(in len);
            if (len > 0)
            {
                int byteLen = len * sizeof(T);
                UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, value.GetUnsafeReadOnlyPtr(), byteLen);
                Advance(byteLen);
            }
        }

        // ---- Generic WriteValueSafe ----

        public void WriteValueSafe<T>(in T value, ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T>
            => WriteUnmanagedSafe(in value);

        public void WriteValueSafe<T>(in T value, ForEnums unused = default) where T : unmanaged, Enum
            => WriteUnmanagedSafe(in value);

        public void WriteValueSafe<T>(in T value, ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy
            => WriteUnmanagedSafe(in value);

        public void WriteValueSafe<T>(in T value, ForNetworkSerializable unused = default) where T : INetworkSerializable
            => WriteNetworkSerializable(in value);

        public void WriteValueSafe<T>(in T value, ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            T copy = value;
            int len = copy.Length;
            if (!TryBeginWrite(sizeof(int) + len)) throw new OverflowException("FastBufferWriter overflow writing FixedString.");
            WriteUnmanaged(in len);
            if (len > 0)
            {
                UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, copy.GetUnsafePtr(), len);
                Advance(len);
            }
        }

        public void WriteValueSafe<T>(T[] value, ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T>
            => WriteUnmanagedArray(value, true);

        public void WriteValueSafe<T>(T[] value, ForEnums unused = default) where T : unmanaged, Enum
            => WriteUnmanagedArray(value, true);

        public void WriteValueSafe<T>(T[] value, ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy
            => WriteUnmanagedArray(value, true);

        public void WriteValueSafe<T>(T[] value, ForNetworkSerializable unused = default) where T : INetworkSerializable
            => WriteNetworkSerializable(value);

        public void WriteValueSafe<T>(T[] value, ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = value == null ? -1 : value.Length;
            WriteUnmanagedSafe(in len);
            if (len > 0)
            {
                for (int i = 0; i < len; i++)
                {
                    WriteValueSafe(in value[i], default(ForFixedStrings));
                }
            }
        }

        public void WriteValueSafe<T>(in NativeArray<T> value) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            int len = value.IsCreated ? value.Length : -1;
            WriteUnmanagedSafe(in len);
            if (len > 0)
            {
                for (int i = 0; i < len; i++)
                {
                    T elem = value[i];
                    WriteValueSafe(in elem, default(ForFixedStrings));
                }
            }
        }

        public void WriteValueSafe<T>(NativeArray<T> value, ForGeneric unused = default) where T : unmanaged
        {
            int len = value.IsCreated ? value.Length : -1;
            int totalBytes = sizeof(int) + (len > 0 ? len * sizeof(T) : 0);
            if (!TryBeginWrite(totalBytes)) throw new OverflowException($"FastBufferWriter overflow writing NativeArray<{typeof(T).Name}>.");
            WriteUnmanaged(in len);
            if (len > 0)
            {
                int byteLen = len * sizeof(T);
                UnsafeUtility.MemCpy(Handle->BufferPointer + Handle->Position, value.GetUnsafeReadOnlyPtr(), byteLen);
                Advance(byteLen);
            }
        }

        // ---- INetworkSerializable ----

        public void WriteNetworkSerializable<T>(in T value) where T : INetworkSerializable
        {
            var serializerWriter = new BufferSerializerWriter(this);
            var serializer = new BufferSerializer<BufferSerializerWriter>(ref serializerWriter);
            if (typeof(T).IsValueType)
            {
                T copy = value;
                copy.NetworkSerialize(serializer);
            }
            else
            {
                bool isNotNull = value != null;
                WriteUnmanagedSafe(in isNotNull);
                if (isNotNull)
                {
                    value.NetworkSerialize(serializer);
                }
            }
        }

        public void WriteNetworkSerializable<T>(T[] array, int count = -1, int offset = 0) where T : INetworkSerializable
        {
            if (array == null)
            {
                int neg = -1;
                WriteUnmanagedSafe(in neg);
                return;
            }
            int len = count < 0 ? array.Length - offset : count;
            WriteUnmanagedSafe(in len);
            for (int i = 0; i < len; i++)
            {
                WriteNetworkSerializable(in array[offset + i]);
            }
        }

        public void WriteNetworkSerializable<T>(NativeArray<T> array, int count = -1, int offset = 0) where T : unmanaged, INetworkSerializable
        {
            if (!array.IsCreated)
            {
                int neg = -1;
                WriteUnmanagedSafe(in neg);
                return;
            }
            int len = count < 0 ? array.Length - offset : count;
            WriteUnmanagedSafe(in len);
            for (int i = 0; i < len; i++)
            {
                T item = array[offset + i];
                WriteNetworkSerializable(in item);
            }
        }

        // ---- GetWriteSize ----

        public static int GetWriteSize(string s, bool oneByteChars = false)
        {
            if (s == null) return sizeof(int);
            return sizeof(int) + (oneByteChars ? s.Length : s.Length * sizeof(char));
        }

        public static int GetWriteSize<T>() where T : unmanaged => sizeof(T);

        public static int GetWriteSize<T>(in T value) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            return sizeof(int) + value.Length;
        }

        public static int GetWriteSize<T>(in T value, ForStructs unused = default) where T : unmanaged => sizeof(T);

        public static int GetWriteSize<T>(T[] array, int count = -1, int offset = 0) where T : unmanaged
        {
            if (array == null) return sizeof(int);
            int len = count < 0 ? array.Length - offset : count;
            return sizeof(int) + Math.Max(0, len) * sizeof(T);
        }

        public static int GetWriteSize<T>(in NativeArray<T> value) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            if (!value.IsCreated) return sizeof(int);
            int total = sizeof(int);
            for (int i = 0; i < value.Length; i++)
            {
                total += sizeof(int) + value[i].Length;
            }
            return total;
        }

        public static int GetWriteSize<T>(NativeArray<T> array, int count = -1, int offset = 0) where T : unmanaged
        {
            if (!array.IsCreated) return sizeof(int);
            int len = count < 0 ? array.Length - offset : count;
            return sizeof(int) + Math.Max(0, len) * sizeof(T);
        }
    }

    public unsafe ref struct BitWriter
    {
        private FastBufferWriter m_Writer;
        private int m_BitPosition;
        private int m_AllowedBitMark;
        private int m_ZeroedUpToByte;
        private bool m_Disposed;

        public bool BitAligned => (m_BitPosition & 7) == 0;

        internal BitWriter(FastBufferWriter writer)
        {
            m_Writer = writer;
            int startByte = writer.Position;
            m_BitPosition = startByte << 3;
            m_AllowedBitMark = m_BitPosition;
            m_ZeroedUpToByte = startByte;
            m_Disposed = false;
            if (m_Writer.Handle != null)
            {
                m_Writer.Handle->InBitwiseContext++;
            }
        }

        public bool TryBeginWriteBits(int bitCount)
        {
            if (m_Disposed || m_Writer.Handle == null || bitCount < 0) return false;
            int targetBitEnd = m_BitPosition + bitCount;
            int requiredEndByte = (targetBitEnd + 7) >> 3;

            // Ensure Length reflects all bytes touched so far before any growth reallocation
            int touchedBytes = (m_BitPosition + 7) >> 3;
            if (touchedBytes > m_Writer.Handle->Length)
            {
                m_Writer.Handle->Length = touchedBytes;
            }

            if (requiredEndByte > m_Writer.Handle->Capacity)
            {
                if (!m_Writer.EnsureCapacity(requiredEndByte))
                {
                    return false;
                }
            }

            if (requiredEndByte > m_ZeroedUpToByte && m_Writer.Handle->BufferPointer != null)
            {
                UnsafeUtility.MemClear(m_Writer.Handle->BufferPointer + m_ZeroedUpToByte, requiredEndByte - m_ZeroedUpToByte);
                m_ZeroedUpToByte = requiredEndByte;
            }

            m_AllowedBitMark = targetBitEnd;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteBit(bool bit)
        {
            if (m_BitPosition + 1 > m_AllowedBitMark)
            {
                throw new OverflowException("BitWriter overflow writing bit. Call TryBeginWriteBits first.");
            }
            if (bit)
            {
                int byteIdx = m_BitPosition >> 3;
                int bitOffset = m_BitPosition & 7;
                m_Writer.Handle->BufferPointer[byteIdx] |= (byte)(1 << bitOffset);
            }
            m_BitPosition++;
        }

        public void WriteBits(byte value, uint bitCount)
        {
            WriteBits((ulong)value, bitCount);
        }

        public void WriteBits(ulong value, uint bitCount)
        {
            if (bitCount == 0u) return;
            if (bitCount > 64u) throw new ArgumentOutOfRangeException(nameof(bitCount));
            if (m_BitPosition + (int)bitCount > m_AllowedBitMark)
            {
                throw new OverflowException("BitWriter overflow writing bits. Call TryBeginWriteBits first.");
            }

            byte* buf = m_Writer.Handle->BufferPointer;
            int remaining = (int)bitCount;
            int shift = 0;
            while (remaining > 0)
            {
                int byteIdx = m_BitPosition >> 3;
                int bitOffset = m_BitPosition & 7;
                int chunk = Math.Min(remaining, 8 - bitOffset);
                ulong mask = (1UL << chunk) - 1UL;
                byte bits = (byte)((value >> shift) & mask);
                buf[byteIdx] |= (byte)(bits << bitOffset);
                m_BitPosition += chunk;
                shift += chunk;
                remaining -= chunk;
            }
        }

        public void Dispose()
        {
            if (m_Disposed || m_Writer.Handle == null) return;
            m_Disposed = true;
            int endByte = (m_BitPosition + 7) >> 3;
            m_Writer.Handle->Position = endByte;
            if (endByte > m_Writer.Handle->Length)
            {
                m_Writer.Handle->Length = endByte;
            }
            m_Writer.Handle->AllowedWriteMark = endByte;
            if (m_Writer.Handle->InBitwiseContext > 0)
            {
                m_Writer.Handle->InBitwiseContext--;
            }
        }
    }
}
