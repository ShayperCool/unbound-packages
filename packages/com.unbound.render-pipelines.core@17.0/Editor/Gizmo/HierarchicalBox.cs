// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial class HierarchicalBox
    {
        public HierarchicalBox(global::UnityEngine.Color baseColor, global::UnityEngine.Color[] polychromeHandleColors = default, global::UnityEditor.Rendering.HierarchicalBox parent = default) {  }
        public bool allowNegativeSize { get; set; }
        public global::UnityEngine.Color baseColor { get; set; }
        public global::UnityEngine.Vector3 center { get; set; }
        public bool monoHandle { get; set; }
        public global::UnityEngine.Vector3 size { get; set; }
        public void DrawHandle() {  }
        public void DrawHull(bool filled) {  }
        public void SetBaseColor(global::UnityEngine.Color color) {  }
    }
}
