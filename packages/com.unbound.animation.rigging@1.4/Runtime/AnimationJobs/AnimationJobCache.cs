using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace UnityEngine.Animations.Rigging
{
    public struct CacheIndex
    {
        internal int idx;

        internal CacheIndex(int index)
        {
            idx = index;
        }
    }

    public struct AnimationJobCache : IDisposable
    {
        private NativeArray<float> m_Data;

        internal AnimationJobCache(NativeArray<float> data)
        {
            m_Data = data;
        }

        public void Dispose()
        {
            if (m_Data.IsCreated)
                m_Data.Dispose();
        }

        public float GetRaw(CacheIndex index, int offset = 0)
        {
            return m_Data[index.idx + offset];
        }

        public void SetRaw(float val, CacheIndex index, int offset = 0)
        {
            m_Data[index.idx + offset] = val;
        }

        public unsafe T Get<T>(CacheIndex index, int offset = 0) where T : unmanaged
        {
            byte* basePtr = (byte*)NativeArrayUnsafeUtility.GetUnsafeReadOnlyPtr(m_Data) + index.idx * sizeof(float);
            return UnsafeUtility.ReadArrayElement<T>(basePtr, offset);
        }

        public unsafe void Set<T>(T val, CacheIndex index, int offset = 0) where T : unmanaged
        {
            byte* basePtr = (byte*)NativeArrayUnsafeUtility.GetUnsafePtr(m_Data) + index.idx * sizeof(float);
            UnsafeUtility.WriteArrayElement(basePtr, offset, val);
        }

        public unsafe void SetArray<T>(T[] v, CacheIndex index, int offset = 0) where T : unmanaged
        {
            if (v == null || v.Length == 0)
                return;

            byte* basePtr = (byte*)NativeArrayUnsafeUtility.GetUnsafePtr(m_Data) + index.idx * sizeof(float);
            for (int i = 0; i < v.Length; i++)
                UnsafeUtility.WriteArrayElement(basePtr, offset + i, v[i]);
        }
    }

    public class AnimationJobCacheBuilder
    {
        private readonly List<float> m_Data = new List<float>();

        public CacheIndex Add(float v)
        {
            int idx = m_Data.Count;
            m_Data.Add(v);
            return new CacheIndex(idx);
        }

        public CacheIndex Add(Vector2 v)
        {
            int idx = m_Data.Count;
            m_Data.Add(v.x);
            m_Data.Add(v.y);
            return new CacheIndex(idx);
        }

        public CacheIndex Add(Vector3 v)
        {
            int idx = m_Data.Count;
            m_Data.Add(v.x);
            m_Data.Add(v.y);
            m_Data.Add(v.z);
            return new CacheIndex(idx);
        }

        public CacheIndex Add(Vector4 v)
        {
            int idx = m_Data.Count;
            m_Data.Add(v.x);
            m_Data.Add(v.y);
            m_Data.Add(v.z);
            m_Data.Add(v.w);
            return new CacheIndex(idx);
        }

        public CacheIndex Add(Quaternion v)
        {
            int idx = m_Data.Count;
            m_Data.Add(v.x);
            m_Data.Add(v.y);
            m_Data.Add(v.z);
            m_Data.Add(v.w);
            return new CacheIndex(idx);
        }

        public CacheIndex Add(AffineTransform tx)
        {
            int idx = m_Data.Count;
            m_Data.Add(tx.translation.x);
            m_Data.Add(tx.translation.y);
            m_Data.Add(tx.translation.z);
            m_Data.Add(tx.rotation.x);
            m_Data.Add(tx.rotation.y);
            m_Data.Add(tx.rotation.z);
            m_Data.Add(tx.rotation.w);
            return new CacheIndex(idx);
        }

        public CacheIndex AllocateChunk(int size)
        {
            int idx = m_Data.Count;
            for (int i = 0; i < size; i++)
                m_Data.Add(0f);
            return new CacheIndex(idx);
        }

        public void SetValue(CacheIndex index, int offset, float value)
        {
            m_Data[index.idx + offset] = value;
        }

        public AnimationJobCache Build()
        {
            var data = new NativeArray<float>(m_Data.Count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            for (int i = 0; i < m_Data.Count; i++)
                data[i] = m_Data[i];
            return new AnimationJobCache(data);
        }
    }
}
