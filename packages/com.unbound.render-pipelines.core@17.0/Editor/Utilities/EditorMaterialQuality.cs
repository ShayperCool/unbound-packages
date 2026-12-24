// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering.Utilities
{
    public static partial class EditorMaterialQualityUtilities
    {
        private static readonly global::UnityEngine.Rendering.ShaderKeyword s_Low = new global::UnityEngine.Rendering.ShaderKeyword("MATERIAL_QUALITY_LOW");
        private static readonly global::UnityEngine.Rendering.ShaderKeyword s_Medium = new global::UnityEngine.Rendering.ShaderKeyword("MATERIAL_QUALITY_MEDIUM");
        private static readonly global::UnityEngine.Rendering.ShaderKeyword s_High = new global::UnityEngine.Rendering.ShaderKeyword("MATERIAL_QUALITY_HIGH");

        public static global::UnityEngine.Rendering.MaterialQuality GetMaterialQuality(this global::UnityEngine.Rendering.ShaderKeywordSet keywordSet)
        {
            if (keywordSet.IsEnabled(s_High)) return global::UnityEngine.Rendering.MaterialQuality.High;
            if (keywordSet.IsEnabled(s_Medium)) return global::UnityEngine.Rendering.MaterialQuality.Medium;
            if (keywordSet.IsEnabled(s_Low)) return global::UnityEngine.Rendering.MaterialQuality.Low;
            return (global::UnityEngine.Rendering.MaterialQuality)0;
        }
    }
}
