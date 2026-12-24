// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    public partial class IESMetaData
    {
        public bool ApplyLightAttenuation;
        public global::UnityEditor.TextureImporterCompression CookieCompression;
        public string FileFormatVersion;
        public float IESMaximumIntensity;
        public string IESMaximumIntensityUnit;
        public string IESPhotometricType;
        public string LampCatalogNumber;
        public string LampDescription;
        public float LightAimAxisRotation;
        public string LuminaireCatalogNumber;
        public string LuminaireDescription;
        public string Manufacturer;
        public global::UnityEditor.Rendering.IESLightType PrefabLightType;
        public float SpotAngle;
        public bool UseIESMaximumIntensity;
        public global::UnityEditor.Rendering.IESResolution iesSize;
        public IESMetaData() {  }
        public override int GetHashCode() { return default; }
    }
}
