using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.U2D.Common.UTess
{
    [DebuggerDisplay("Length = {Length}")]
    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct ArraySlice<T> : IEquatable<ArraySlice<T>> where T : struct
    {
        internal byte* m_Buffer;
        internal int m_Stride;
        internal int m_Length;

        public ArraySlice(NativeArray<T> array, int start, int length)
        {
            m_Stride = UnsafeUtility.SizeOf<T>();
            m_Buffer = (byte*)NativeArrayUnsafeUtility.GetUnsafeBufferPointerWithoutChecks(array) + (long)start * m_Stride;
            m_Length = length;
        }

        public int Length => m_Length;
        public int Stride => m_Stride;

        public T this[int index]
        {
            get => UnsafeUtility.ReadArrayElementWithStride<T>(m_Buffer, index, m_Stride);
            set => UnsafeUtility.WriteArrayElementWithStride(m_Buffer, index, m_Stride, value);
        }

        public void* GetUnsafeReadOnlyPtr() => m_Buffer;

        public void CopyTo(T[] array)
        {
            for (int i = 0; i < m_Length; i++)
                array[i] = this[i];
        }

        public bool Equals(ArraySlice<T> other) =>
            m_Buffer == other.m_Buffer && m_Stride == other.m_Stride && m_Length == other.m_Length;

        public override bool Equals(object obj) => obj is ArraySlice<T> other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = ((IntPtr)m_Buffer).GetHashCode();
                hash = (hash * 397) ^ m_Stride;
                hash = (hash * 397) ^ m_Length;
                return hash;
            }
        }
    }
}
