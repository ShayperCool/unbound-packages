// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial class DebugDisplayGPUResidentDrawer : global::UnityEngine.Rendering.IDebugDisplaySettingsData
    {
        public bool occluderDebugViewEnable;
        public DebugDisplayGPUResidentDrawer() {  }
        public bool AreAnySettingsActive { get => default; }
        public bool IsLightingActive { get => default; }
        public bool IsPostProcessingAllowed { get => default; }
        public bool TryGetScreenClearColor(ref global::UnityEngine.Color color) { return default; }
        global::UnityEngine.Rendering.IDebugDisplaySettingsPanelDisposable UnityEngine.Rendering.IDebugDisplaySettingsData.CreatePanel() { return default; }
    }
}
