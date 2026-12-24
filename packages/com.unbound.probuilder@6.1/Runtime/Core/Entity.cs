using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEngine.ProBuilder
{
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    internal sealed class Entity : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("_entityType")]
        private EntityType m_EntityType;

        public EntityType entityType => m_EntityType;

        public void Awake()
        {
            var mr = GetComponent<MeshRenderer>();
            if (!mr) return;
            switch (m_EntityType)
            {
                case EntityType.Trigger:
                case EntityType.Collider:
                    if (Application.isPlaying)
                        mr.enabled = false;
                    break;
            }
        }

        public void SetEntity(EntityType t)
        {
            m_EntityType = t;
        }
    }
}
