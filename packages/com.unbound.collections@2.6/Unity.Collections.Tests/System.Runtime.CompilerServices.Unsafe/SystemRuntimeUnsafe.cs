#pragma warning disable CS0436
using System;

namespace System.Runtime.CompilerServices
{
    public static unsafe class Unsafe
    {
        public static T Read<T>(void* source) => throw new NotImplementedException();
        public static T ReadUnaligned<T>(void* source) => throw new NotImplementedException();
        public static T ReadUnaligned<T>(ref byte source) => throw new NotImplementedException();
        public static void Write<T>(void* destination, T value) => throw new NotImplementedException();
        public static void WriteUnaligned<T>(void* destination, T value) => throw new NotImplementedException();
        public static void WriteUnaligned<T>(ref byte destination, T value) => throw new NotImplementedException();
        public static void Copy<T>(void* destination, ref T source) => throw new NotImplementedException();
        public static void Copy<T>(ref T destination, void* source) => throw new NotImplementedException();
        public static void* AsPointer<T>(ref T value) => throw new NotImplementedException();
        public static void SkipInit<T>(out T value) => throw new NotImplementedException();
        public static int SizeOf<T>() => throw new NotImplementedException();
        public static void CopyBlock(void* destination, void* source, uint byteCount) => Buffer.MemoryCopy(source, destination, byteCount, byteCount);
        public static void CopyBlock(ref byte destination, ref byte source, uint byteCount) => throw new NotImplementedException();
        public static void CopyBlockUnaligned(void* destination, void* source, uint byteCount) => Buffer.MemoryCopy(source, destination, byteCount, byteCount);
        public static void CopyBlockUnaligned(ref byte destination, ref byte source, uint byteCount) => throw new NotImplementedException();
        public static void InitBlock(void* startAddress, byte value, uint byteCount) { byte* p = (byte*)startAddress; for (uint i = 0; i < byteCount; i++) p[i] = value; }
        public static void InitBlock(ref byte startAddress, byte value, uint byteCount) => throw new NotImplementedException();
        public static void InitBlockUnaligned(void* startAddress, byte value, uint byteCount) { byte* p = (byte*)startAddress; for (uint i = 0; i < byteCount; i++) p[i] = value; }
        public static void InitBlockUnaligned(ref byte startAddress, byte value, uint byteCount) => throw new NotImplementedException();
        public static T As<T>(object o) where T : class => (T)o;
        public static ref T AsRef<T>(void* source) => throw new NotImplementedException();
        public static ref T AsRef<T>(in T source) => throw new NotImplementedException();
        public static ref TTo As<TFrom, TTo>(ref TFrom source) => throw new NotImplementedException();
        public static ref T Unbox<T>(object box) where T : struct => throw new NotImplementedException();
        public static ref T Add<T>(ref T source, int elementOffset) => throw new NotImplementedException();
        public static void* Add<T>(void* source, int elementOffset) => throw new NotImplementedException();
        public static ref T Add<T>(ref T source, IntPtr elementOffset) => throw new NotImplementedException();
        public static ref T Add<T>(ref T source, UIntPtr elementOffset) => throw new NotImplementedException();
        public static ref T AddByteOffset<T>(ref T source, IntPtr byteOffset) => throw new NotImplementedException();
        public static ref T AddByteOffset<T>(ref T source, UIntPtr byteOffset) => throw new NotImplementedException();
        public static ref T Subtract<T>(ref T source, int elementOffset) => throw new NotImplementedException();
        public static void* Subtract<T>(void* source, int elementOffset) => throw new NotImplementedException();
        public static ref T Subtract<T>(ref T source, IntPtr elementOffset) => throw new NotImplementedException();
        public static ref T Subtract<T>(ref T source, UIntPtr elementOffset) => throw new NotImplementedException();
        public static ref T SubtractByteOffset<T>(ref T source, IntPtr byteOffset) => throw new NotImplementedException();
        public static ref T SubtractByteOffset<T>(ref T source, UIntPtr byteOffset) => throw new NotImplementedException();
        public static IntPtr ByteOffset<T>(ref T origin, ref T target) => throw new NotImplementedException();
        public static bool AreSame<T>(ref T left, ref T right) => throw new NotImplementedException();
        public static bool IsAddressGreaterThan<T>(ref T left, ref T right) => throw new NotImplementedException();
        public static bool IsAddressLessThan<T>(ref T left, ref T right) => throw new NotImplementedException();
        public static bool IsNullRef<T>(ref T source) => throw new NotImplementedException();
        public static ref T NullRef<T>() => throw new NotImplementedException();
    }
}
