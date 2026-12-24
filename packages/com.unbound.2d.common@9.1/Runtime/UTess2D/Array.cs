using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.U2D.Common.UTess
{
    [DebuggerDisplay("Length = {Length}")]
    [DebuggerTypeProxy(typeof(ArrayDebugView<>))]
    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct Array<T> : IDisposable where T : struct
    {
        internal NativeArray<T> m_Array;
        internal int m_MaxSize;
        internal Allocator m_AllocLabel;
        internal NativeArrayOptions m_Options;

        public Array(int length, int maxSize, Allocator allocMode, NativeArrayOptions options)
        {
            if (length < 0)
                throw new ArgumentOutOfRangeException(nameof(length), "Length must be non-negative.");
            if (maxSize < length)
                maxSize = length;

            m_MaxSize = maxSize;
            m_AllocLabel = allocMode;
            m_Options = options;
            m_Array = new NativeArray<T>(length, allocMode, options);
        }

        public bool IsCreated => m_Array.IsCreated;

        public int Length => m_Array.IsCreated ? m_Array.Length : 0;

        public int MaxSize => m_MaxSize;

        public void* UnsafePtr => NativeArrayUnsafeUtility.GetUnsafePtr(m_Array);

        public void* UnsafeReadOnlyPtr => NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(m_Array);

        private void ResizeIfRequired(int index)
        {
            if (index < 0 || index >= m_MaxSize)
                throw new IndexOutOfRangeException($"Index {index} is out of range for Array<{typeof(T).Name}> with MaxSize {m_MaxSize}.");

            int currentLength = m_Array.IsCreated ? m_Array.Length : 0;
            if (index < currentLength)
                return;

            int newLength = currentLength > 0 ? currentLength : 1;
            while (newLength <= index)
            {
                int doubled = newLength * 2;
                newLength = (doubled <= 0 || doubled > m_MaxSize) ? m_MaxSize : doubled;
                if (newLength == m_MaxSize)
                    break;
            }

            var grown = new NativeArray<T>(newLength, m_AllocLabel, m_Options);
            if (currentLength > 0)
            {
                long byteCount = (long)currentLength * UnsafeUtility.SizeOf<T>();
                UnsafeUtility.MemCpy(
                    NativeArrayUnsafeUtility.GetUnsafePtr(grown),
                    NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(m_Array),
                    byteCount);
            }

            if (m_Array.IsCreated)
                m_Array.Dispose();
            m_Array = grown;
        }

        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= Length)
                    throw new IndexOutOfRangeException($"Index {index} is out of range for length {Length}.");
                return m_Array[index];
            }
            set
            {
                ResizeIfRequired(index);
                m_Array[index] = value;
            }
        }

        public void CopyTo(T[] array)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));
            int len = Length;
            if (array.Length < len)
                throw new ArgumentException("Destination array is shorter than source Array<T>.", nameof(array));
            for (int i = 0; i < len; i++)
                array[i] = m_Array[i];
        }

        public void Dispose()
        {
            if (m_Array.IsCreated)
                m_Array.Dispose();
            m_Array = default;
            m_MaxSize = 0;
        }
    }

    internal sealed class ArrayDebugView<T> where T : struct
    {
        private Array<T> m_Array;

        public ArrayDebugView(Array<T> array)
        {
            m_Array = array;
        }

        public T[] Items
        {
            get
            {
                var result = new T[m_Array.Length];
                m_Array.CopyTo(result);
                return result;
            }
        }
    }
}
