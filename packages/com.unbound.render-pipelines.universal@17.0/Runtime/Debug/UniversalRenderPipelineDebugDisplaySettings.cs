// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalRenderPipelineDebugDisplaySettings : global::UnityEngine.Rendering.DebugDisplaySettings<global::UnityEngine.Rendering.Universal.UniversalRenderPipelineDebugDisplaySettings>
    {
        public override bool IsPostProcessingAllowed { get => default; }
        public global::UnityEngine.Rendering.Universal.DebugDisplaySettingsLighting lightingSettings { get => default; }
        public global::UnityEngine.Rendering.Universal.DebugDisplaySettingsMaterial materialSettings { get => default; }
        public global::UnityEngine.Rendering.Universal.DebugDisplaySettingsRendering renderingSettings { get => default; }
        public global::UnityEngine.Rendering.DebugDisplaySettingsVolume volumeSettings { get => default; }
        public UniversalRenderPipelineDebugDisplaySettings() {  }
        public override void Reset() {  }
    }

}
