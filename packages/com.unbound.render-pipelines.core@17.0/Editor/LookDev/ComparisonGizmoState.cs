// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering.LookDev
{
    [global::System.Serializable]
    public partial class ComparisonGizmoState
    {
        public ComparisonGizmoState() {  }
        [field: global::UnityEngine.SerializeField]
        public float angle { get; private set; }
        [field: global::UnityEngine.SerializeField]
        public float blendFactor { get; set; }
        [field: global::UnityEngine.SerializeField]
        public global::UnityEngine.Vector2 center { get; private set; }
        [field: global::UnityEngine.SerializeField]
        public float length { get; private set; }
        public global::UnityEngine.Vector2 point1 { get => default; }
        public global::UnityEngine.Vector2 point2 { get => default; }
        public void Update(global::UnityEngine.Vector2 center, float length, float angle) {  }
        public void Update(global::UnityEngine.Vector2 point1, global::UnityEngine.Vector2 point2) {  }
    }
}
