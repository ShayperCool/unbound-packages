// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class DebugDisplaySettingsRendering : global::UnityEngine.Rendering.IDebugDisplaySettingsData
    {
        public bool AreAnySettingsActive { get => default; }
        public bool IsLightingActive { get => default; }
        public bool IsPostProcessingAllowed { get => default; }
        public bool enableHDR { get; set; }
        public bool enableMsaa { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugFullScreenMode fullScreenDebugMode { get; set; }
        public int fullScreenDebugModeOutputSizeScreenPercent { get; set; }
        public int maxOverdrawCount { get; set; }
        public int mipDebugMaterialTextureSlot { get; set; }
        public float mipDebugOpacity { get; set; }
        public float mipDebugRecentUpdateCooldown { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugMipMapStatusMode mipDebugStatusMode { get; set; }
        public bool mipDebugStatusShowCode { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugMipMapModeTerrainTexture mipDebugTerrainTexture { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugMipInfoMode mipInfoMode { get; set; }
        public bool overdraw { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugOverdrawMode overdrawMode { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugPostProcessingMode postProcessingDebugMode { get; set; }
        public bool showInfoForAllSlots { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugDisplaySettingsRendering.TaaDebugMode taaDebugMode { get; set; }
        public global::UnityEngine.Rendering.Universal.PixelValidationChannels validationChannels { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugValidationMode validationMode { get; set; }
        public float validationRangeMax { get; set; }
        public float validationRangeMin { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugWireframeMode wireframeMode { get; set; }
        public DebugDisplaySettingsRendering() {  }
        public bool TryGetScreenClearColor(ref global::UnityEngine.Color color) { return default; }
        global::UnityEngine.Rendering.IDebugDisplaySettingsPanelDisposable UnityEngine.Rendering.IDebugDisplaySettingsData.CreatePanel() { return default; }

        public enum TaaDebugMode
        {
            None = 0,
            ShowRawFrame = 1,
            ShowRawFrameNoJitter = 2,
            ShowClampedHistory = 3,
        }
    }

}
