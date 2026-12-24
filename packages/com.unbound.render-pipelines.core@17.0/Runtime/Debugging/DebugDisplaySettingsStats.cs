// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial class DebugDisplaySettingsStats<TProfileId> : global::UnityEngine.Rendering.IDebugDisplaySettingsData where TProfileId : global::System.Enum
    {
        public DebugDisplaySettingsStats(global::UnityEngine.Rendering.DebugDisplayStats<TProfileId> debugDisplayStats) {  }
        public bool AreAnySettingsActive { get => default; }
        public global::UnityEngine.Rendering.DebugDisplayStats<TProfileId> debugDisplayStats { get => default; }
        public global::UnityEngine.Rendering.IDebugDisplaySettingsPanelDisposable CreatePanel() { return default; }
    }
}
