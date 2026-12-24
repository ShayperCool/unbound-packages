using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEngine.ProBuilder
{
    [DisallowMultipleComponent]
    internal sealed class ColliderBehaviour : EntityBehaviour
    {
        public override void Initialize()
        {
            var col = GetComponent<Collider>();
            if (col == null)
                col = gameObject.AddComponent<MeshCollider>();
            col.isTrigger = false;
            SetMaterial(BuiltinMaterials.colliderMaterial);
        }

        public override void OnEnterPlayMode()
        {
            var mr = GetComponent<MeshRenderer>();
            if (mr != null && manageVisibility)
                mr.enabled = false;
        }

        public override void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var mr = GetComponent<MeshRenderer>();
            if (mr != null && manageVisibility)
                mr.enabled = false;
        }
    }
}
