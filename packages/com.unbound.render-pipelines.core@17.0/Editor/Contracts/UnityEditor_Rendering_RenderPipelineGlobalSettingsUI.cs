// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class RenderPipelineGlobalSettingsUI
    {
        public static void DrawShaderStrippingSettings(global::UnityEditor.Rendering.ISerializedRenderPipelineGlobalSettings serialized, global::UnityEditor.Editor owner, global::UnityEditor.Rendering.CoreEditorDrawer<global::UnityEditor.Rendering.ISerializedRenderPipelineGlobalSettings>.IDrawer additionalShaderStrippingSettings = default) {  }
        public static global::UnityEngine.Rendering.VolumeProfile DrawVolumeProfileAssetField(global::UnityEditor.SerializedProperty volumeProfileSerializedProperty, global::UnityEngine.GUIContent volumeProfileLabel, global::System.Func<global::UnityEngine.Rendering.VolumeProfile> getOrCreateVolumeProfile, ref bool labelFoldoutExpanded) { return default; }
        [global::System.Obsolete("Use ShaderStrippingSettings instead. #from(23.2).", false)]
        public static partial class Styles
        {
            public const int labelWidth = 250;
            public static readonly global::UnityEngine.GUIContent exportShaderVariantsLabel;
            public static readonly global::UnityEngine.GUIContent shaderStrippingSettingsLabel;
            public static readonly global::UnityEngine.GUIContent shaderVariantLogLevelLabel;
            public static readonly global::UnityEngine.GUIContent stripRuntimeDebugShadersLabel;
        }
    }
}
