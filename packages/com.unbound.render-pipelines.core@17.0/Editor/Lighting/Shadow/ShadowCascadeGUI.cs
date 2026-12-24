// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class ShadowCascadeGUI
    {
        public static void DrawCascades(ref global::UnityEditor.Rendering.ShadowCascadeGUI.Cascade[] cascades, bool useMetric, float baseMetric) {  }
        public partial struct Cascade
        {
            public global::UnityEditor.Rendering.ShadowCascadeGUI.HandleState borderHandleState;
            public float borderSize;
            public global::UnityEditor.Rendering.ShadowCascadeGUI.HandleState cascadeHandleState;
            public float size;
        }
        public enum HandleState
        {
            Hidden = 0,
            Disabled = 1,
            Enabled = 2,
        }
    }
}
