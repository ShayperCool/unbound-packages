// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public unsafe partial struct ListBuffer<T> where T : unmanaged
    {
        private T* m_BufferPtr;
        private int m_Capacity;
        private int* m_CountPtr;

        internal T* BufferPtr => m_BufferPtr;
        public int Count => m_CountPtr != null ? *m_CountPtr : 0;
        public int Capacity => m_Capacity;

        public ListBuffer(T* bufferPtr, int* countPtr, int capacity)
        {
            m_BufferPtr = bufferPtr;
            m_Capacity = capacity;
            m_CountPtr = countPtr;
        }

        public T this[in int index]
        {
            get
            {
                if (index < 0 || index >= Count)
                    throw new global::System.IndexOutOfRangeException($"Expected a value between 0 and {Count}.");
                return m_BufferPtr[index];
            }
        }

        public T GetUnchecked(in int index) => m_BufferPtr[index];

        public bool TryAdd(in T value)
        {
            if (m_CountPtr == null || *m_CountPtr >= m_Capacity)
                return false;
            m_BufferPtr[*m_CountPtr] = value;
            (*m_CountPtr)++;
            return true;
        }

        public void CopyTo(T* dstBuffer, int startDstIndex, int copyCount)
        {
            if (dstBuffer == null || m_BufferPtr == null || copyCount <= 0)
                return;
            global::System.Buffer.MemoryCopy(m_BufferPtr, dstBuffer + startDstIndex, (long)copyCount * sizeof(T), (long)copyCount * sizeof(T));
        }

        public bool TryCopyTo(global::UnityEngine.Rendering.ListBuffer<T> other)
        {
            if (other.m_CountPtr == null || other.Count + Count > other.Capacity)
                return false;
            CopyTo(other.m_BufferPtr, other.Count, Count);
            *other.m_CountPtr += Count;
            return true;
        }

        public bool TryCopyFrom(T* srcPtr, int count)
        {
            if (m_CountPtr == null || count + Count > m_Capacity)
                return false;
            if (count > 0 && srcPtr != null)
                global::System.Buffer.MemoryCopy(srcPtr, m_BufferPtr + Count, (long)count * sizeof(T), (long)count * sizeof(T));
            *m_CountPtr += count;
            return true;
        }
    }
}
