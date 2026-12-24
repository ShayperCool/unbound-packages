// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial class LightUI
    {
        public LightUI() {  }
        public static void DrawColor(global::UnityEditor.Rendering.ISerializedLight serialized, global::UnityEditor.Editor owner) {  }
        public static void DrawIntensityModifiers(global::UnityEditor.Rendering.ISerializedLight serialized, bool hideReflector = false) {  }
        public static void DrawIntensity(global::UnityEditor.Rendering.ISerializedLight serialized, global::UnityEditor.Editor owner) {  }
        public static global::UnityEngine.Rendering.LightUnit DrawLightIntensityUnitPopup(global::UnityEngine.Rect position, global::UnityEngine.Rendering.LightUnit selected, global::UnityEngine.LightType type) { return default; }
        public static partial class Styles
        {
            public static readonly global::UnityEngine.GUIContent color;
            public static readonly global::UnityEngine.GUIContent colorFilter;
            public static readonly global::UnityEngine.GUIContent colorTemperature;
            public static readonly global::UnityEngine.GUIContent emissionHeader;
            public static readonly global::UnityEngine.GUIContent enableSpotReflector;
            public static readonly global::UnityEngine.GUIContent generalHeader;
            public static readonly global::UnityEngine.GUIContent lightAppearance;
            public static readonly global::UnityEngine.GUIContent[] lightAppearanceOptions;
            public static readonly global::UnityEngine.GUIContent[] lightAppearanceUnits;
            public static readonly global::UnityEngine.GUIContent lightIntensity;
            public static readonly global::UnityEngine.GUIContent lightLayer;
            public static readonly global::UnityEngine.GUIContent luxAtDistance;
            public static readonly global::UnityEngine.GUIContent renderingHeader;
            public static readonly global::UnityEngine.GUIContent shadowHeader;
            public static readonly global::UnityEngine.GUIContent shapeHeader;
            public static readonly string unsupportedPresetPropertiesMessage;
        }
    }
}
