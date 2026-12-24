// Clean-room RenderGraphObjectPool with zero-steady-state-allocation temp array and MaterialPropertyBlock pooling.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625
using System;
using System.Collections.Generic;

namespace UnityEngine.Rendering.RenderGraphModule
{
    public sealed partial class RenderGraphObjectPool
    {
        private readonly Dictionary<(Type, int), Stack<Array>> m_ArrayPool = new Dictionary<(Type, int), Stack<Array>>();
        private readonly List<(Type, Array)> m_AllocatedArrays = new List<(Type, Array)>(16);
        private readonly Stack<MaterialPropertyBlock> m_MpbPool = new Stack<MaterialPropertyBlock>(8);
        private readonly List<MaterialPropertyBlock> m_AllocatedMpbs = new List<MaterialPropertyBlock>(8);

        internal RenderGraphObjectPool() { }

        public T[] GetTempArray<T>(int size)
        {
            if (size < 0) size = 0;
            var key = (typeof(T), size);
            T[] arr;
            if (m_ArrayPool.TryGetValue(key, out var stack) && stack.Count > 0)
            {
                arr = (T[])stack.Pop();
                Array.Clear(arr, 0, arr.Length);
            }
            else
            {
                arr = new T[size];
            }
            m_AllocatedArrays.Add((typeof(T), arr));
            return arr;
        }

        public global::UnityEngine.MaterialPropertyBlock GetTempMaterialPropertyBlock()
        {
            MaterialPropertyBlock mpb;
            if (m_MpbPool.Count > 0)
            {
                mpb = m_MpbPool.Pop();
                mpb.Clear();
            }
            else
            {
                mpb = new MaterialPropertyBlock();
            }
            m_AllocatedMpbs.Add(mpb);
            return mpb;
        }

        internal void ReleaseAllTempAlloc()
        {
            for (int i = 0; i < m_AllocatedArrays.Count; i++)
            {
                var (type, arr) = m_AllocatedArrays[i];
                var key = (type, arr.Length);
                if (!m_ArrayPool.TryGetValue(key, out var stack))
                {
                    stack = new Stack<Array>(4);
                    m_ArrayPool[key] = stack;
                }
                stack.Push(arr);
            }
            m_AllocatedArrays.Clear();

            for (int i = 0; i < m_AllocatedMpbs.Count; i++)
            {
                var mpb = m_AllocatedMpbs[i];
                mpb.Clear();
                m_MpbPool.Push(mpb);
            }
            m_AllocatedMpbs.Clear();
        }
    }
}
