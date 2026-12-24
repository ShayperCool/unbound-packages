using System;
using System.Collections.Generic;

namespace UnityEngine.ResourceManagement.Util
{
    public interface IAllocationStrategy
    {
        object New(Type type, int typeHash);
        void Release(int typeHash, object obj);
    }

    public class DefaultAllocationStrategy : IAllocationStrategy
    {
        public object New(Type type, int typeHash)
        {
            return Activator.CreateInstance(type);
        }

        public void Release(int typeHash, object obj)
        {
        }
    }

    public class LRUCacheAllocationStrategy : IAllocationStrategy
    {
        private readonly int m_PoolMaxSize;
        private readonly int m_PoolInitialCapacity;
        private readonly int m_PoolCacheMaxSize;
        private readonly List<List<object>> m_PoolCache;
        private readonly Dictionary<int, List<object>> m_Cache;

        public LRUCacheAllocationStrategy(int poolMaxSize, int poolCapacity, int poolCacheMaxSize, int initialPoolCacheCapacity)
        {
            m_PoolMaxSize = poolMaxSize;
            m_PoolInitialCapacity = poolCapacity;
            m_PoolCacheMaxSize = poolCacheMaxSize;
            m_Cache = new Dictionary<int, List<object>>();
            m_PoolCache = new List<List<object>>(initialPoolCacheCapacity);
            for (int i = 0; i < initialPoolCacheCapacity; i++)
                m_PoolCache.Add(new List<object>(m_PoolInitialCapacity));
        }

        private List<object> GetPool()
        {
            int count = m_PoolCache.Count;
            if (count == 0)
                return new List<object>(m_PoolInitialCapacity);
            var pool = m_PoolCache[count - 1];
            m_PoolCache.RemoveAt(count - 1);
            return pool;
        }

        private void ReleasePool(List<object> pool)
        {
            if (m_PoolCache.Count < m_PoolCacheMaxSize)
                m_PoolCache.Add(pool);
        }

        public object New(Type type, int typeHash)
        {
            if (m_Cache.TryGetValue(typeHash, out var pool))
            {
                int count = pool.Count;
                var val = pool[count - 1];
                pool.RemoveAt(count - 1);
                if (count == 1)
                {
                    m_Cache.Remove(typeHash);
                    ReleasePool(pool);
                }
                return val;
            }
            return Activator.CreateInstance(type);
        }

        public void Release(int typeHash, object obj)
        {
            if (obj == null)
                return;
            if (!m_Cache.TryGetValue(typeHash, out var pool))
            {
                pool = GetPool();
                m_Cache.Add(typeHash, pool);
            }
            if (pool.Count < m_PoolMaxSize)
                pool.Add(obj);
        }
    }

    public class LinkedListNodeCache<T>
    {
        private int m_NodesCreated;
        private LinkedList<T> m_NodeCache;
        private readonly int m_MaxNodesAllowed;

        public LinkedListNodeCache()
        {
            m_MaxNodesAllowed = int.MaxValue;
        }

        public LinkedListNodeCache(int maxNodesAllowed, int initialCapacity, int initialPreallocateCount)
        {
            m_MaxNodesAllowed = maxNodesAllowed;
            if (initialPreallocateCount > 0)
            {
                m_NodeCache = new LinkedList<T>();
                int toCreate = Math.Min(maxNodesAllowed, initialPreallocateCount);
                for (int i = 0; i < toCreate; i++)
                {
                    m_NodeCache.AddLast(new LinkedListNode<T>(default));
                    m_NodesCreated++;
                }
            }
        }

        public LinkedListNode<T> Acquire(T val)
        {
            if (m_NodeCache != null)
            {
                var n = m_NodeCache.First;
                if (n != null)
                {
                    m_NodeCache.RemoveFirst();
                    n.Value = val;
                    return n;
                }
            }
            m_NodesCreated++;
            return new LinkedListNode<T>(val);
        }

        public void Release(LinkedListNode<T> node)
        {
            if (node == null)
                return;
            node.Value = default;
            if (m_NodeCache == null)
                m_NodeCache = new LinkedList<T>();
            if (m_NodeCache.Count < m_MaxNodesAllowed)
                m_NodeCache.AddLast(node);
        }
    }
}
