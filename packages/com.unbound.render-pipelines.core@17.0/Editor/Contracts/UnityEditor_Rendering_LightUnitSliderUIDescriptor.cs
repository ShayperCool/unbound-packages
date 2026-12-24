// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial struct LightUnitSliderUIDescriptor
    {
        public readonly string aboveRangeTooltip;
        public readonly string belowRangeTooltip;
        public readonly bool clampValue;
        public readonly bool hasMarkers;
        public readonly float[] sliderDistribution;
        public readonly global::UnityEngine.Vector2 sliderRange;
        public readonly string unitName;
        public readonly global::UnityEditor.Rendering.LightUnitSliderUIRange[] valueRanges;
        public LightUnitSliderUIDescriptor(global::UnityEditor.Rendering.LightUnitSliderUIRange[] valueRanges, float[] sliderDistribution, string cautionTooltip, string unitName, bool hasMarkers = true, bool clampValue = false) : this() {  }
        public LightUnitSliderUIDescriptor(global::UnityEditor.Rendering.LightUnitSliderUIRange[] valueRanges, float[] sliderDistribution, string belowRangeTooltip, string aboveRangeTooltip, string unitName, bool hasMarkers = true, bool clampValue = false) : this() {  }
    }
}
