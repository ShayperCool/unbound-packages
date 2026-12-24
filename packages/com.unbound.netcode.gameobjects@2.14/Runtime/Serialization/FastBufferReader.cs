using System;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Unity.Netcode
{
    public unsafe struct FastBufferReader : IDisposable
    {
        internal struct ReaderHandle
        {
            public byte* BufferPointer;
            public int Position;
            public int Length;
            public int AllowedReadMark;
            public Allocator CopyAllocator;
            public Allocator InternalAllocator;
            public byte OwnsBuffer;
            public byte AllocMode; // 0 = separate, 1 = single malloc, 2 = thread-local temp slab
        }

        private const int k_TempSlabSize = 512;
        private const int k_TempPoolCapacity = 4;

        private unsafe struct TempSlabPool
        {
            public byte* Slot0;
            public byte* Slot1;
            public byte* Slot2;
            public byte* Slot3;
            public int Count;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public byte* Rent()
            {
                if (Count > 0)
                {
                    int idx = --Count;
                    byte* ptr = idx switch
                    {
                        0 => Slot0,
                        1 => Slot1,
                        2 => Slot2,
                        _ => Slot3,
                    };
                    return ptr;
                }
                return (byte*)UnsafeUtility.Malloc(k_TempSlabSize, 8, Allocator.Persistent);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Return(byte* ptr)
            {
                if (Count < k_TempPoolCapacity)
                {
                    switch (Count++)
                    {
                        case 0: Slot0 = ptr; break;
                        case 1: Slot1 = ptr; break;
                        case 2: Slot2 = ptr; break;
                        default: Slot3 = ptr; break;
                    }
                    return;
                }
                UnsafeUtility.Free(ptr, Allocator.Persistent);
            }

            public void Clear()
            {
                while (Count > 0)
                {
                    byte* p = Rent();
                    UnsafeUtility.Free(p, Allocator.Persistent);
                }
            }
        }

        [ThreadStatic]
        private static TempSlabPool s_TempPool;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetTempSlabPool()
        {
            s_TempPool.Clear();
        }

        internal ReaderHandle* Handle;

        public int Length => Handle != null ? Handle->Length : 0;
        public int Position => Handle != null ? Handle->Position : 0;
        public bool IsInitialized => Handle != null;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void InitFromPtr(byte* srcPtr, int length, Allocator copyAllocator, Allocator internalAllocator)
        {
            if (length < 0) length = 0;
            if (copyAllocator == Allocator.None)
            {
                Allocator hAlloc = internalAllocator == Allocator.None ? Allocator.Temp : internalAllocator;
                Handle = (ReaderHandle*)UnsafeUtility.Malloc(sizeof(ReaderHandle), UnsafeUtility.AlignOf<ReaderHandle>(), hAlloc);
                Handle->BufferPointer = srcPtr;
                Handle->Position = 0;
                Handle->Length = length;
                Handle->AllowedReadMark = 0;
                Handle->CopyAllocator = Allocator.None;
                Handle->InternalAllocator = hAlloc;
                Handle->OwnsBuffer = 0;
                Handle->AllocMode = 0;
            }
            else
            {
                int headerSize = (sizeof(ReaderHandle) + 7) & ~7;
                int totalSize = headerSize + length;
                byte* raw;
                byte mode;
                if (copyAllocator == Allocator.Temp && totalSize <= k_TempSlabSize)
                {
                    raw = s_TempPool.Rent();
                    mode = 2;
                }
                else
                {
                    raw = (byte*)UnsafeUtility.Malloc(totalSize, 8, copyAllocator);
                    mode = 1;
                }
                Handle = (ReaderHandle*)raw;
                byte* dataPtr = length > 0 ? raw + headerSize : null;
                if (length > 0 && srcPtr != null)
                {
                    Buffer.MemoryCopy(srcPtr, dataPtr, length, length);
                }
                Handle->BufferPointer = dataPtr;
                Handle->Position = 0;
                Handle->Length = length;
                Handle->AllowedReadMark = 0;
                Handle->CopyAllocator = copyAllocator;
                Handle->InternalAllocator = copyAllocator;
                Handle->OwnsBuffer = 1;
                Handle->AllocMode = mode;
            }
        }

        public FastBufferReader(FastBufferWriter writer, Allocator copyAllocator, int length = -1, int offset = 0, Allocator internalAllocator = Allocator.Temp)
        {
            Handle = null;
            int srcLen = writer.Length;
            int actualLen = length < 0 ? Math.Max(0, srcLen - offset) : Math.Min(length, Math.Max(0, srcLen - offset));
            byte* src = writer.GetUnsafePtr();
            InitFromPtr(src != null ? src + offset : null, actualLen, copyAllocator, internalAllocator);
        }

        public FastBufferReader(FastBufferReader reader, Allocator copyAllocator, int length = -1, int offset = 0, Allocator internalAllocator = Allocator.Temp)
        {
            Handle = null;
            int srcLen = reader.Length;
            int actualLen = length < 0 ? Math.Max(0, srcLen - offset) : Math.Min(length, Math.Max(0, srcLen - offset));
            byte* src = reader.GetUnsafePtr();
            InitFromPtr(src != null ? src + offset : null, actualLen, copyAllocator, internalAllocator);
        }

        public FastBufferReader(byte* buffer, Allocator copyAllocator, int length, int offset = 0, Allocator internalAllocator = Allocator.Temp)
        {
            Handle = null;
            InitFromPtr(buffer != null ? buffer + offset : null, length, copyAllocator, internalAllocator);
        }

        public FastBufferReader(byte[] buffer, Allocator copyAllocator, int length = -1, int offset = 0)
        {
            Handle = null;
            if (buffer == null)
            {
                InitFromPtr(null, 0, copyAllocator, Allocator.Temp);
                return;
            }
            int avail = Math.Max(0, buffer.Length - offset);
            int actualLen = length < 0 ? avail : Math.Min(length, avail);
            Allocator effectiveCopy = copyAllocator == Allocator.None ? Allocator.Temp : copyAllocator;
            fixed (byte* src = buffer)
            {
                InitFromPtr(actualLen > 0 ? src + offset : null, actualLen, effectiveCopy, effectiveCopy);
            }
        }

        public FastBufferReader(ArraySegment<byte> buffer, Allocator copyAllocator)
            : this(buffer, copyAllocator, -1, 0)
        {
        }

        public FastBufferReader(ArraySegment<byte> buffer, Allocator copyAllocator, int length = -1)
            : this(buffer, copyAllocator, length, 0)
        {
        }

        public FastBufferReader(ArraySegment<byte> buffer, Allocator copyAllocator, int length = -1, int offset = 0)
        {
            Handle = null;
            if (buffer.Array == null || offset < 0 || offset > buffer.Count)
            {
                InitFromPtr(null, 0, copyAllocator == Allocator.None ? Allocator.Temp : copyAllocator, Allocator.Temp);
                return;
            }
            int avail = buffer.Count - offset;
            int actualLen = length < 0 ? avail : Math.Min(length, avail);
            int absoluteOffset = buffer.Offset + offset;
            Allocator effectiveCopy = copyAllocator == Allocator.None ? Allocator.Temp : copyAllocator;
            fixed (byte* src = buffer.Array)
            {
                InitFromPtr(actualLen > 0 ? src + absoluteOffset : null, actualLen, effectiveCopy, effectiveCopy);
            }
        }

        public FastBufferReader(NativeArray<byte> buffer, Allocator copyAllocator, int length = -1, int offset = 0, Allocator internalAllocator = Allocator.Temp)
        {
            Handle = null;
            if (!buffer.IsCreated)
            {
                InitFromPtr(null, 0, copyAllocator, internalAllocator);
                return;
            }
            int avail = Math.Max(0, buffer.Length - offset);
            int actualLen = length < 0 ? avail : Math.Min(length, avail);
            byte* src = (byte*)buffer.GetUnsafeReadOnlyPtr();
            InitFromPtr(src + offset, actualLen, copyAllocator, internalAllocator);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose()
        {
            if (Handle != null)
            {
                byte mode = Handle->AllocMode;
                if (mode == 2)
                {
                    s_TempPool.Return((byte*)Handle);
                }
                else if (mode == 1)
                {
                    Allocator alloc = Handle->CopyAllocator;
                    UnsafeUtility.Free(Handle, alloc);
                }
                else
                {
                    if (Handle->OwnsBuffer != 0 && Handle->BufferPointer != null)
                    {
                        UnsafeUtility.Free(Handle->BufferPointer, Handle->CopyAllocator);
                    }
                    UnsafeUtility.Free(Handle, Handle->InternalAllocator);
                }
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
            if (where < 0 || where > Handle->Length)
            {
                throw new OverflowException($"Seek position {where} is outside buffer length {Handle->Length}.");
            }
            Handle->Position = where;
            Handle->AllowedReadMark = where;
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryBeginRead(int bytes)
        {
            if (Handle == null || bytes < 0) return false;
            long needed = (long)Handle->Position + bytes;
            if (needed > Handle->Length) return false;
            Handle->AllowedReadMark = (int)needed;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool TryBeginReadValue<T>(in T value) where T : unmanaged
        {
            return TryBeginRead(sizeof(T));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void CheckReadAllowed(int bytes)
        {
            if (Handle == null || Handle->Position + bytes > Handle->AllowedReadMark)
            {
                throw new OverflowException($"Attempted to read {bytes} bytes past AllowedReadMark (Position={Position}, AllowedReadMark={(Handle != null ? Handle->AllowedReadMark : 0)}, Length={Length}).");
            }
        }

        public BitReader EnterBitwiseContext()
        {
            return new BitReader(this);
        }

        // ---- Raw Bytes ----

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReadByte(out byte value)
        {
            CheckReadAllowed(1);
            value = Handle->BufferPointer[Handle->Position++];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReadByteSafe(out byte value)
        {
            if (!TryBeginRead(1)) throw new OverflowException("FastBufferReader overflow reading byte.");
            ReadByte(out value);
        }

        public void ReadBytes(byte* value, int size, int offset = 0)
        {
            if (size <= 0) return;
            CheckReadAllowed(size);
            UnsafeUtility.MemCpy(value + offset, Handle->BufferPointer + Handle->Position, size);
            Handle->Position += size;
        }

        public void ReadBytesSafe(byte* value, int size, int offset = 0)
        {
            if (size <= 0) return;
            if (!TryBeginRead(size)) throw new OverflowException("FastBufferReader overflow reading bytes.");
            ReadBytes(value, size, offset);
        }

        public void ReadBytes(ref byte[] value, int size, int offset = 0)
        {
            if (size <= 0) return;
            CheckReadAllowed(size);
            if (value == null || value.Length < offset + size)
            {
                value = new byte[offset + size];
            }
            fixed (byte* dst = value)
            {
                UnsafeUtility.MemCpy(dst + offset, Handle->BufferPointer + Handle->Position, size);
            }
            Handle->Position += size;
        }

        public void ReadBytesSafe(ref byte[] value, int size, int offset = 0)
        {
            if (size <= 0) return;
            if (!TryBeginRead(size)) throw new OverflowException("FastBufferReader overflow reading byte array.");
            ReadBytes(ref value, size, offset);
        }

        public void ReadPartialValue<T>(out T value, int bytesToRead, int offsetBytes = 0) where T : unmanaged
        {
            value = default;
            if (bytesToRead <= 0) return;
            CheckReadAllowed(bytesToRead);
            fixed (T* dst = &value)
            {
                UnsafeUtility.MemCpy(((byte*)dst) + offsetBytes, Handle->BufferPointer + Handle->Position, bytesToRead);
            }
            Handle->Position += bytesToRead;
        }

        // ---- Unmanaged Helpers ----

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void ReadUnmanaged<T>(out T value) where T : unmanaged
        {
            int sz = sizeof(T);
            CheckReadAllowed(sz);
            value = *(T*)(Handle->BufferPointer + Handle->Position);
            Handle->Position += sz;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void ReadUnmanagedSafe<T>(out T value) where T : unmanaged
        {
            int sz = sizeof(T);
            if (!TryBeginRead(sz)) throw new OverflowException($"FastBufferReader overflow reading {typeof(T).Name}.");
            value = *(T*)(Handle->BufferPointer + Handle->Position);
            Handle->Position += sz;
        }

        private void ReadUnmanagedArray<T>(out T[] value, bool safe) where T : unmanaged
        {
            int len;
            if (safe) ReadUnmanagedSafe(out len);
            else ReadUnmanaged(out len);

            if (len < 0)
            {
                value = null;
                return;
            }
            if (len == 0)
            {
                value = Array.Empty<T>();
                return;
            }
            int byteLen = len * sizeof(T);
            if (safe)
            {
                if (!TryBeginRead(byteLen)) throw new OverflowException($"FastBufferReader overflow reading {typeof(T).Name}[].");
            }
            else
            {
                CheckReadAllowed(byteLen);
            }
            value = new T[len];
            fixed (T* dst = value)
            {
                UnsafeUtility.MemCpy(dst, Handle->BufferPointer + Handle->Position, byteLen);
            }
            Handle->Position += byteLen;
        }

        // ---- Strings ----

        public void ReadValue(out string s, bool oneByteChars = false)
        {
            ReadUnmanaged(out int len);
            if (len < 0)
            {
                s = null;
                return;
            }
            if (len == 0)
            {
                s = string.Empty;
                return;
            }
            int byteLen = oneByteChars ? len : len * sizeof(char);
            CheckReadAllowed(byteLen);
            if (oneByteChars)
            {
                byte* src = Handle->BufferPointer + Handle->Position;
                char[] chars = new char[len];
                for (int i = 0; i < len; i++) chars[i] = (char)src[i];
                s = new string(chars);
            }
            else
            {
                s = new string((char*)(Handle->BufferPointer + Handle->Position), 0, len);
            }
            Handle->Position += byteLen;
        }

        public void ReadValueSafe(out string s, bool oneByteChars = false)
        {
            ReadUnmanagedSafe(out int len);
            if (len < 0)
            {
                s = null;
                return;
            }
            if (len == 0)
            {
                s = string.Empty;
                return;
            }
            int byteLen = oneByteChars ? len : len * sizeof(char);
            if (!TryBeginRead(byteLen)) throw new OverflowException("FastBufferReader overflow reading string.");
            if (oneByteChars)
            {
                byte* src = Handle->BufferPointer + Handle->Position;
                char[] chars = new char[len];
                for (int i = 0; i < len; i++) chars[i] = (char)src[i];
                s = new string(chars);
            }
            else
            {
                s = new string((char*)(Handle->BufferPointer + Handle->Position), 0, len);
            }
            Handle->Position += byteLen;
        }

        // ---- Unity Types (ReadValue) ----

        public void ReadValue(out Color value) => ReadUnmanaged(out value);
        public void ReadValue(out Color32 value) => ReadUnmanaged(out value);
        public void ReadValue(out Color[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Color32[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Pose value) => ReadUnmanaged(out value);
        public void ReadValue(out Pose[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Quaternion value) => ReadUnmanaged(out value);
        public void ReadValue(out Quaternion[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Ray value) => ReadUnmanaged(out value);
        public void ReadValue(out Ray[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Ray2D value) => ReadUnmanaged(out value);
        public void ReadValue(out Ray2D[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Vector2 value) => ReadUnmanaged(out value);
        public void ReadValue(out Vector2[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Vector2Int value) => ReadUnmanaged(out value);
        public void ReadValue(out Vector2Int[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Vector3 value) => ReadUnmanaged(out value);
        public void ReadValue(out Vector3[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Vector3Int value) => ReadUnmanaged(out value);
        public void ReadValue(out Vector3Int[] value) => ReadUnmanagedArray(out value, false);
        public void ReadValue(out Vector4 value) => ReadUnmanaged(out value);
        public void ReadValue(out Vector4[] value) => ReadUnmanagedArray(out value, false);

        // ---- Unity Types (ReadValueSafe) ----

        public void ReadValueSafe(out Color value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Color32 value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Color[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Color32[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Pose value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Pose[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Quaternion value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Quaternion[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Ray value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Ray[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Ray2D value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Ray2D[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Vector2 value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Vector2[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Vector2Int value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Vector2Int[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Vector3 value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Vector3[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Vector3Int value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Vector3Int[] value) => ReadUnmanagedArray(out value, true);
        public void ReadValueSafe(out Vector4 value) => ReadUnmanagedSafe(out value);
        public void ReadValueSafe(out Vector4[] value) => ReadUnmanagedArray(out value, true);

        // ---- Generic ReadValue ----

        public void ReadValue<T>(out T value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T>
            => ReadUnmanaged(out value);

        public void ReadValue<T>(out T value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum
            => ReadUnmanaged(out value);

        public void ReadValue<T>(out T value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy
            => ReadUnmanaged(out value);

        public void ReadValue<T>(out T value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new()
            => ReadNetworkSerializable(out value);

        public void ReadValue<T>(out T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            value = default;
            ReadUnmanaged(out int len);
            if (len > 0)
            {
                CheckReadAllowed(len);
                value.TryResize(len, NativeArrayOptions.UninitializedMemory);
                UnsafeUtility.MemCpy(value.GetUnsafePtr(), Handle->BufferPointer + Handle->Position, len);
                Handle->Position += len;
            }
            else
            {
                value.TryResize(0, NativeArrayOptions.UninitializedMemory);
            }
        }

        public void ReadValue<T>(out T[] value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T>
            => ReadUnmanagedArray(out value, false);

        public void ReadValue<T>(out T[] value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum
            => ReadUnmanagedArray(out value, false);

        public void ReadValue<T>(out T[] value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy
            => ReadUnmanagedArray(out value, false);

        public void ReadValue<T>(out T[] value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new()
            => ReadNetworkSerializable(out value);

        public void ReadValue<T>(out NativeArray<T> value, Allocator allocator, FastBufferWriter.ForGeneric unused = default) where T : unmanaged
        {
            ReadUnmanaged(out int len);
            if (len < 0)
            {
                value = default;
                return;
            }
            int byteLen = len * sizeof(T);
            CheckReadAllowed(byteLen);
            value = new NativeArray<T>(len, allocator, NativeArrayOptions.UninitializedMemory);
            if (byteLen > 0)
            {
                UnsafeUtility.MemCpy(value.GetUnsafePtr(), Handle->BufferPointer + Handle->Position, byteLen);
                Handle->Position += byteLen;
            }
        }

        public void ReadValueTemp<T>(out NativeArray<T> value, FastBufferWriter.ForGeneric unused = default) where T : unmanaged
            => ReadValue(out value, Allocator.Temp, unused);

        // ---- Generic ReadValueSafe ----

        public void ReadValueSafe<T>(out T value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T>
            => ReadUnmanagedSafe(out value);

        public void ReadValueSafe<T>(out T value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum
            => ReadUnmanagedSafe(out value);

        public void ReadValueSafe<T>(out T value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy
            => ReadUnmanagedSafe(out value);

        public void ReadValueSafe<T>(out T value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new()
            => ReadNetworkSerializable(out value);

        public void ReadValueSafe<T>(out T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            value = default;
            ReadValueSafeInPlace(ref value, unused);
        }

        public void ReadValueSafeInPlace<T>(ref T value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ReadUnmanagedSafe(out int len);
            if (len > 0)
            {
                if (!TryBeginRead(len)) throw new OverflowException("FastBufferReader overflow reading FixedString.");
                value.TryResize(len, NativeArrayOptions.UninitializedMemory);
                UnsafeUtility.MemCpy(value.GetUnsafePtr(), Handle->BufferPointer + Handle->Position, len);
                Handle->Position += len;
            }
            else
            {
                value.TryResize(0, NativeArrayOptions.UninitializedMemory);
            }
        }

        public void ReadValueSafe<T>(out T[] value, FastBufferWriter.ForPrimitives unused = default) where T : unmanaged, IComparable, IConvertible, IComparable<T>, IEquatable<T>
            => ReadUnmanagedArray(out value, true);

        public void ReadValueSafe<T>(out T[] value, FastBufferWriter.ForEnums unused = default) where T : unmanaged, Enum
            => ReadUnmanagedArray(out value, true);

        public void ReadValueSafe<T>(out T[] value, FastBufferWriter.ForStructs unused = default) where T : unmanaged, INetworkSerializeByMemcpy
            => ReadUnmanagedArray(out value, true);

        public void ReadValueSafe<T>(out T[] value, FastBufferWriter.ForNetworkSerializable unused = default) where T : INetworkSerializable, new()
            => ReadNetworkSerializable(out value);

        public void ReadValueSafe<T>(out T[] value, FastBufferWriter.ForFixedStrings unused = default) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ReadUnmanagedSafe(out int len);
            if (len < 0)
            {
                value = null;
                return;
            }
            value = new T[len];
            for (int i = 0; i < len; i++)
            {
                ReadValueSafe(out value[i], default(FastBufferWriter.ForFixedStrings));
            }
        }

        public void ReadValueSafe<T>(out NativeArray<T> value, Allocator allocator) where T : unmanaged, INativeList<byte>, IUTF8Bytes
        {
            ReadUnmanagedSafe(out int len);
            if (len < 0)
            {
                value = default;
                return;
            }
            value = new NativeArray<T>(len, allocator);
            for (int i = 0; i < len; i++)
            {
                ReadValueSafe(out T item, default(FastBufferWriter.ForFixedStrings));
                value[i] = item;
            }
        }

        public void ReadValueSafe<T>(out NativeArray<T> value, Allocator allocator, FastBufferWriter.ForGeneric unused = default) where T : unmanaged
        {
            ReadUnmanagedSafe(out int len);
            if (len < 0)
            {
                value = default;
                return;
            }
            int byteLen = len * sizeof(T);
            if (!TryBeginRead(byteLen)) throw new OverflowException($"FastBufferReader overflow reading NativeArray<{typeof(T).Name}>.");
            value = new NativeArray<T>(len, allocator, NativeArrayOptions.UninitializedMemory);
            if (byteLen > 0)
            {
                UnsafeUtility.MemCpy(value.GetUnsafePtr(), Handle->BufferPointer + Handle->Position, byteLen);
                Handle->Position += byteLen;
            }
        }

        public void ReadValueSafe<T>(out NativeArray<T> value, Allocator allocator, FastBufferWriter.ForNetworkSerializable unused = default) where T : unmanaged, INetworkSerializable
        {
            ReadNetworkSerializable(out value, allocator);
        }

        public void ReadValueSafeTemp<T>(out NativeArray<T> value) where T : unmanaged, INativeList<byte>, IUTF8Bytes
            => ReadValueSafe(out value, Allocator.Temp);

        public void ReadValueSafeTemp<T>(out NativeArray<T> value, FastBufferWriter.ForGeneric unused = default) where T : unmanaged
            => ReadValueSafe(out value, Allocator.Temp, unused);

        // ---- INetworkSerializable ----

        public void ReadNetworkSerializable<T>(out T value) where T : INetworkSerializable, new()
        {
            var serializerReader = new BufferSerializerReader(this);
            var serializer = new BufferSerializer<BufferSerializerReader>(ref serializerReader);
            if (typeof(T).IsValueType)
            {
                value = default;
                value.NetworkSerialize(serializer);
            }
            else
            {
                ReadUnmanagedSafe(out bool isNotNull);
                if (!isNotNull)
                {
                    value = default;
                    return;
                }
                value = new T();
                value.NetworkSerialize(serializer);
            }
        }

        public void ReadNetworkSerializableInPlace<T>(ref T value) where T : INetworkSerializable
        {
            var serializerReader = new BufferSerializerReader(this);
            var serializer = new BufferSerializer<BufferSerializerReader>(ref serializerReader);
            if (typeof(T).IsValueType)
            {
                value.NetworkSerialize(serializer);
            }
            else
            {
                ReadUnmanagedSafe(out bool isNotNull);
                if (isNotNull && value != null)
                {
                    value.NetworkSerialize(serializer);
                }
            }
        }

        public void ReadNetworkSerializable<T>(out T[] value) where T : INetworkSerializable, new()
        {
            ReadUnmanagedSafe(out int len);
            if (len < 0)
            {
                value = null;
                return;
            }
            value = new T[len];
            for (int i = 0; i < len; i++)
            {
                ReadNetworkSerializable(out value[i]);
            }
        }

        public void ReadNetworkSerializable<T>(out NativeArray<T> value, Allocator allocator) where T : unmanaged, INetworkSerializable
        {
            ReadUnmanagedSafe(out int len);
            if (len < 0)
            {
                value = default;
                return;
            }
            value = new NativeArray<T>(len, allocator);
            var serializerReader = new BufferSerializerReader(this);
            var serializer = new BufferSerializer<BufferSerializerReader>(ref serializerReader);
            for (int i = 0; i < len; i++)
            {
                T item = default;
                item.NetworkSerialize(serializer);
                value[i] = item;
            }
        }
    }

    public unsafe ref struct BitReader
    {
        private FastBufferReader m_Reader;
        private int m_BitPosition;
        private int m_AllowedBitMark;
        private bool m_Disposed;

        public bool BitAligned => (m_BitPosition & 7) == 0;

        internal BitReader(FastBufferReader reader)
        {
            m_Reader = reader;
            m_BitPosition = reader.Position << 3;
            m_AllowedBitMark = m_BitPosition;
            m_Disposed = false;
        }

        public bool TryBeginReadBits(uint bitCount)
        {
            if (m_Disposed || m_Reader.Handle == null) return false;
            long targetBitEnd = (long)m_BitPosition + bitCount;
            long requiredEndByte = (targetBitEnd + 7L) >> 3;
            if (requiredEndByte > m_Reader.Handle->Length)
            {
                return false;
            }
            m_AllowedBitMark = (int)targetBitEnd;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReadBit(out bool bit)
        {
            if (m_BitPosition + 1 > m_AllowedBitMark)
            {
                throw new OverflowException("BitReader overflow reading bit. Call TryBeginReadBits first.");
            }
            int byteIdx = m_BitPosition >> 3;
            int bitOffset = m_BitPosition & 7;
            bit = ((m_Reader.Handle->BufferPointer[byteIdx] >> bitOffset) & 1) != 0;
            m_BitPosition++;
        }

        public void ReadBits(out byte value, uint bitCount)
        {
            ReadBits(out ulong tmp, bitCount);
            value = (byte)tmp;
        }

        public void ReadBits(out ulong value, uint bitCount)
        {
            value = 0UL;
            if (bitCount == 0u) return;
            if (bitCount > 64u) throw new ArgumentOutOfRangeException(nameof(bitCount));
            if (m_BitPosition + (int)bitCount > m_AllowedBitMark)
            {
                throw new OverflowException("BitReader overflow reading bits. Call TryBeginReadBits first.");
            }

            byte* buf = m_Reader.Handle->BufferPointer;
            int remaining = (int)bitCount;
            int shift = 0;
            while (remaining > 0)
            {
                int byteIdx = m_BitPosition >> 3;
                int bitOffset = m_BitPosition & 7;
                int chunk = Math.Min(remaining, 8 - bitOffset);
                ulong mask = (1UL << chunk) - 1UL;
                ulong bits = ((ulong)buf[byteIdx] >> bitOffset) & mask;
                value |= bits << shift;
                m_BitPosition += chunk;
                shift += chunk;
                remaining -= chunk;
            }
        }

        public void Dispose()
        {
            if (m_Disposed || m_Reader.Handle == null) return;
            m_Disposed = true;
            int endByte = (m_BitPosition + 7) >> 3;
            if (endByte > m_Reader.Handle->Length) endByte = m_Reader.Handle->Length;
            m_Reader.Handle->Position = endByte;
            m_Reader.Handle->AllowedReadMark = endByte;
        }
    }
}
