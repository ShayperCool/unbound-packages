using System;
using Unity.Collections;

namespace UnityEngine.U2D.Common.UAi
{
    internal struct MatrixMxN<T> : IDisposable where T : struct
    {
        internal NativeArray<T> m_Array;
        internal int m_Width;
        internal int m_Height;

        public int DimensionX => m_Width;
        public int DimensionY => m_Height;
        public int Length => m_Array.IsCreated ? m_Array.Length : 0;
        public bool IsCreated => m_Array.IsCreated;

        public MatrixMxN(int width, int height, Allocator allocMode, NativeArrayOptions options)
        {
            m_Width = width;
            m_Height = height;
            m_Array = new NativeArray<T>(width * height, allocMode, options);
        }

        public T Get(int x, int y) => m_Array[y * m_Width + x];
        public void Set(int x, int y, T v) => m_Array[y * m_Width + x] = v;

        public NativeArray<T> GetArray() => m_Array;

        public void Dispose()
        {
            if (m_Array.IsCreated)
                m_Array.Dispose();
            m_Array = default;
            m_Width = 0;
            m_Height = 0;
        }
    }
}
