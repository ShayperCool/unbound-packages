// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::UnityEngine.ExecuteAlways]
    [global::System.Serializable]
    public partial class Volume : global::UnityEngine.MonoBehaviour, global::UnityEngine.Rendering.IVolume
    {
        public float blendDistance;
        public float priority;
        public global::UnityEngine.Rendering.VolumeProfile sharedProfile;
        public float weight;
        [global::UnityEngine.Serialization.FormerlySerializedAs("isGlobal")]
        [global::UnityEngine.SerializeField]
        private bool m_IsGlobal;
    }
}
