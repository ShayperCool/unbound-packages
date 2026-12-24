using UnityEngine;

namespace UnityEditor.U2D.Animation
{
    internal class CacheObject : BaseObject, ISerializationCallbackReceiver
    {
        [SerializeField]
        private Cache m_Owner;

        public virtual void OnBeforeSerialize() { }
        public virtual void OnAfterDeserialize() { }
    }
}
