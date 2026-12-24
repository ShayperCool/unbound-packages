// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class DebugDisplaySettingsMaterial : global::UnityEngine.Rendering.IDebugDisplaySettingsData
    {
        public global::UnityEngine.Vector4[] debugRenderingLayersColors;
        public bool AreAnySettingsActive { get => default; }
        public bool IsLightingActive { get => default; }
        public bool IsPostProcessingAllowed { get => default; }
        public global::UnityEngine.Color albedoCompareColor { get; set; }
        public float albedoHueTolerance { get; set; }
        public float albedoMaxLuminance { get; set; }
        public float albedoMinLuminance { get; set; }
        public float albedoSaturationTolerance { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugDisplaySettingsMaterial.AlbedoDebugValidationPreset albedoValidationPreset { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugMaterialMode materialDebugMode { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugMaterialValidationMode materialValidationMode { get; set; }
        public float metallicMaxValue { get; set; }
        public float metallicMinValue { get; set; }
        public uint renderingLayerMask { get; set; }
        public bool renderingLayersSelectedLight { get; set; }
        public bool selectedLightShadowLayerMask { get; set; }
        public global::UnityEngine.Rendering.Universal.DebugVertexAttributeMode vertexAttributeDebugMode { get; set; }
        public DebugDisplaySettingsMaterial() {  }
        public uint GetDebugLightLayersMask() { return default; }
        global::UnityEngine.Rendering.IDebugDisplaySettingsPanelDisposable UnityEngine.Rendering.IDebugDisplaySettingsData.CreatePanel() { return default; }

        public enum AlbedoDebugValidationPreset
        {
            DefaultLuminance = 0,
            BlackAcrylicPaint = 1,
            DarkSoil = 2,
            WornAsphalt = 3,
            DryClaySoil = 4,
            GreenGrass = 5,
            OldConcrete = 6,
            RedClayTile = 7,
            DrySand = 8,
            NewConcrete = 9,
            WhiteAcrylicPaint = 10,
            FreshSnow = 11,
            BlueSky = 12,
            Foliage = 13,
            Custom = 14,
        }
    }

}
