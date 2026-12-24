// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial interface IVolumeAdditionalGizmo
    {
        global::System.Type type { get; }
        void OnBoxColliderDraw(global::UnityEngine.Rendering.IVolume scr, global::UnityEngine.BoxCollider c);
        void OnMeshColliderDraw(global::UnityEngine.Rendering.IVolume scr, global::UnityEngine.MeshCollider c);
        void OnSphereColliderDraw(global::UnityEngine.Rendering.IVolume scr, global::UnityEngine.SphereCollider c);
    }
}
