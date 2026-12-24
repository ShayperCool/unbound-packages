using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEngine.ProBuilder
{
    [DisallowMultipleComponent]
    internal sealed class TriggerBehaviour : EntityBehaviour
    {
        public override void Initialize()
        {
            var col = GetComponent<Collider>();
            if (col == null)
            {
                var mc = gameObject.AddComponent<MeshCollider>();
                mc.convex = true;
                col = mc;
            }
            col.isTrigger = true;
            SetMaterial(BuiltinMaterials.triggerMaterial);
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
