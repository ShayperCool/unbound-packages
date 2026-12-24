// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class DebugDisplaySettingsLighting : global::UnityEngine.Rendering.IDebugDisplaySettingsData
    {
        public bool AreAnySettingsActive { get => default; }
        public bool IsLightingActive { get => default; }
        public bool IsPostProcessingAllowed { get => default; }
        public global::UnityEngine.Rendering.Universal.HDRDebugMode hdrDebugMode { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugLightingMode lightingDebugMode { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugLightingFeatureFlags lightingFeatureFlags { get; set; }
        public DebugDisplaySettingsLighting() {  }
        global::UnityEngine.Rendering.IDebugDisplaySettingsPanelDisposable UnityEngine.Rendering.IDebugDisplaySettingsData.CreatePanel() { return default; }
    }

}
