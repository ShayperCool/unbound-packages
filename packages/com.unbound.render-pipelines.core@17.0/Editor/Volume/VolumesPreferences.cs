// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public partial class VolumesPreferences : global::UnityEditor.Rendering.ICoreRenderPipelinePreferencesProvider
    {
        public VolumesPreferences() {  }
        public static bool drawSolid { get => default; }
        public static bool drawWireFrame { get => default; }
        public global::System.Collections.Generic.List<string> keywords { get => default; }
        public static global::UnityEngine.Color volumeGizmoColor { get => default; }
        public static global::UnityEditor.Rendering.VolumesPreferences.VolumeGizmoVisibility volumeGizmosVisibilityOption { get; set; }
        public void PreferenceGUI() {  }
        [global::System.Flags]
        public enum VolumeGizmoVisibility
        {
            Wireframe = 1,
            Solid = 2,
            Everything = 3,
        }
    }
}
