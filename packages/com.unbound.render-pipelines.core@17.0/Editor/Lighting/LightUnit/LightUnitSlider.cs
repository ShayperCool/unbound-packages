// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial class LightUnitSlider
    {
        protected readonly global::UnityEditor.Rendering.LightUnitSliderUIDescriptor m_Descriptor;
        protected global::UnityEditor.SerializedObject m_SerializedObject;
        public LightUnitSlider(global::UnityEditor.Rendering.LightUnitSliderUIDescriptor descriptor) {  }
        protected virtual void DoSlider(global::UnityEngine.Rect rect, ref float value, global::UnityEngine.Vector2 sliderRange) {  }
        protected virtual void DoSlider(global::UnityEngine.Rect rect, ref float value, global::UnityEngine.Vector2 sliderRange, global::UnityEngine.Vector2 _) {  }
        public virtual void Draw(global::UnityEngine.Rect rect, global::UnityEditor.SerializedProperty value, ref float floatValue) {  }
        protected virtual global::UnityEngine.GUIContent GetLightUnitTooltip(string baseTooltip, float value, string unit) { return default; }
        protected virtual float GetPositionOnSlider(float value) { return default; }
        protected virtual float GetPositionOnSlider(float value, global::UnityEngine.Vector2 valueRange) { return default; }
        public void SetSerializedObject(global::UnityEditor.SerializedObject serialized) {  }
        protected virtual void SetValueToPreset(global::UnityEditor.SerializedProperty value, global::UnityEditor.Rendering.LightUnitSliderUIRange preset) {  }
        protected static partial class SliderStyles
        {
            public static global::UnityEngine.GUIStyle k_IconButton;
            public static global::UnityEngine.GUIStyle k_TemperatureBorder;
            public static global::UnityEngine.GUIStyle k_TemperatureThumb;
        }
    }
}
