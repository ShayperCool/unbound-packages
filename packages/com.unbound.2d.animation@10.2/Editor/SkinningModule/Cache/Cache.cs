using System.Collections.Generic;
using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class Cache : BaseObject
    {
        [SerializeField]
        private List<CacheObject> m_CacheObjects = new List<CacheObject>();

        [SerializeField]
        private List<CacheObject> m_RemovedCacheObjects = new List<CacheObject>();
    }
}
