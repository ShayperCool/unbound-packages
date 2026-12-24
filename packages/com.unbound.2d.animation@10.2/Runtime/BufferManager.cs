using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace UnityEngine.U2D.Animation
{
    internal class VertexBuffer
    {
        private NativeArray<byte> m_Buffer;
        private readonly int m_Id;

        public int bufferCount => m_Buffer.IsCreated ? 1 : 0;

        public VertexBuffer(int id, int size)
        {
            m_Id = id;
            if (size > 0)
                m_Buffer = new NativeArray<byte>(size, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        }

        public NativeArray<byte> GetBuffer(int size)
        {
            if (!m_Buffer.IsCreated || m_Buffer.Length != size)
            {
                if (m_Buffer.IsCreated)
                    m_Buffer.Dispose();
                if (size > 0)
                    m_Buffer = new NativeArray<byte>(size, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            }
            return m_Buffer;
        }

        public void Dispose()
        {
            if (m_Buffer.IsCreated)
                m_Buffer.Dispose();
        }
    }

    internal class BufferManager : ScriptableObject
    {
        private static BufferManager s_Instance;
        private readonly Dictionary<int, VertexBuffer> m_Buffers = new Dictionary<int, VertexBuffer>();

        public static BufferManager instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = CreateInstance<BufferManager>();
                    s_Instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return s_Instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (s_Instance != null)
            {
                s_Instance.ReleaseAll();
                DestroyImmediate(s_Instance);
                s_Instance = null;
            }
        }

        private void OnDisable()
        {
            ReleaseAll();
        }

        public NativeArray<byte> GetBuffer(int id, int bufferSize)
        {
            if (!m_Buffers.TryGetValue(id, out var vb))
            {
                vb = new VertexBuffer(id, bufferSize);
                m_Buffers[id] = vb;
            }
            return vb.GetBuffer(bufferSize);
        }

        public void ReturnBuffer(int id)
        {
            if (m_Buffers.TryGetValue(id, out var vb))
            {
                vb.Dispose();
                m_Buffers.Remove(id);
            }
        }

        private void ReleaseAll()
        {
            foreach (var kv in m_Buffers)
                kv.Value.Dispose();
            m_Buffers.Clear();
        }
    }
}
