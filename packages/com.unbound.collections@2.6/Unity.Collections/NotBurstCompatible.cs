using System;
using Unity.Collections.LowLevel.Unsafe;

namespace Unity.Collections.NotBurstCompatible
{
    public static class Extensions
    {
        public static T[] ToArray<T>(this NativeHashSet<T> set) where T : unmanaged, IEquatable<T>
        {
            using var arr = set.ToNativeArray(Allocator.Temp);
            return arr.ToArray();
        }

        public static T[] ToArray<T>(this NativeParallelHashSet<T> set) where T : unmanaged, IEquatable<T>
        {
            using var arr = set.ToNativeArray(Allocator.Temp);
            return arr.ToArray();
        }

        public static T[] ToArrayNBC<T>(this NativeList<T> list) where T : unmanaged
        {
            return list.AsArray().ToArray();
        }

        public static void CopyFromNBC<T>(this NativeList<T> list, T[] array) where T : unmanaged
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            list.ResizeUninitialized(array.Length);
            list.AsArray().CopyFrom(array);
        }
    }
}

namespace Unity.Collections.LowLevel.Unsafe.NotBurstCompatible
{
    public static unsafe class Extensions
    {
        public static T[] ToArray<T>(this UnsafeParallelHashSet<T> set) where T : unmanaged, IEquatable<T>
        {
            using var arr = set.ToNativeArray(Allocator.Temp);
            return arr.ToArray();
        }

        public static void AddNBC(this ref UnsafeAppendBuffer buffer, string value)
        {
            if (value == null)
            {
                buffer.Add(-1);
                return;
            }
            buffer.Add(value.Length);
            if (value.Length > 0)
            {
                fixed (char* ptr = value)
                    buffer.Add(ptr, value.Length * sizeof(char));
            }
        }

        public static void ReadNextNBC(this ref UnsafeAppendBuffer.Reader reader, out string value)
        {
            reader.ReadNext(out int length);
            if (length < 0)
            {
                value = null;
                return;
            }
            if (length == 0)
            {
                value = string.Empty;
                return;
            }
            char* ptr = (char*)reader.ReadNext(length * sizeof(char));
            value = new string(ptr, 0, length);
        }

        public static byte[] ToBytesNBC(this ref UnsafeAppendBuffer buffer)
        {
            byte[] dst = new byte[buffer.Length];
            if (buffer.Length > 0)
            {
                fixed (byte* p = dst)
                    UnsafeUtility.MemCpy(p, buffer.Ptr, buffer.Length);
            }
            return dst;
        }
    }
}
