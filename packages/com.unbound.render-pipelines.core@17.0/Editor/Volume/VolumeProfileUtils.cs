// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public static partial class VolumeProfileUtils
    {
        public static void AddVolumeProfileContextMenuItems(ref global::UnityEditor.GenericMenu menu, global::UnityEngine.Rendering.VolumeProfile volumeProfile, global::System.Collections.Generic.List<global::UnityEditor.Rendering.VolumeComponentEditor> componentEditors, bool overrideStateOnReset, string defaultVolumeProfilePath, global::System.Action<global::UnityEngine.Rendering.VolumeProfile> onNewVolumeProfileCreated, global::System.Action onComponentEditorsExpandedCollapsed = default, bool canCreateNewProfile = true) {  }
        public static void EnsureAllOverridesForDefaultProfile(global::UnityEngine.Rendering.VolumeProfile profile, global::UnityEngine.Rendering.VolumeProfile defaultValueSource = default) {  }
        public static void OnVolumeProfileContextClick(global::UnityEngine.Vector2 position, global::UnityEngine.Rendering.VolumeProfile volumeProfile, global::System.Collections.Generic.List<global::UnityEditor.Rendering.VolumeComponentEditor> componentEditors, bool overrideStateOnReset, string defaultVolumeProfilePath, global::System.Action<global::UnityEngine.Rendering.VolumeProfile> onNewVolumeProfileCreated, global::System.Action onComponentEditorsExpandedCollapsed = default) {  }
        public static bool UpdateGlobalDefaultVolumeProfileWithConfirmation<TRenderPipeline>(global::UnityEngine.Rendering.VolumeProfile globalDefaultVolumeProfile, global::UnityEngine.Rendering.VolumeProfile defaultValueSource = default) where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline { return default; }
        public static void UpdateGlobalDefaultVolumeProfile<TRenderPipeline>(global::UnityEngine.Rendering.VolumeProfile globalDefaultVolumeProfile, global::UnityEngine.Rendering.VolumeProfile defaultValueSource = default) where TRenderPipeline : global::UnityEngine.Rendering.RenderPipeline {  }
    }
}
