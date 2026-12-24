// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial struct LightUnitSliderUIRange
    {
        public global::UnityEngine.GUIContent content;
        public float presetValue;
        public global::UnityEngine.Vector2 value;
        public LightUnitSliderUIRange(global::UnityEngine.Texture2D icon, string tooltip, global::UnityEngine.Vector2 value) : this() {  }
        public LightUnitSliderUIRange(global::UnityEngine.Texture2D icon, string tooltip, global::UnityEngine.Vector2 value, float presetValue) : this() {  }
        public static global::UnityEditor.Rendering.LightUnitSliderUIRange CautionRange(string tooltip, float value) { return default; }
    }
}
