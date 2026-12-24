// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    public partial class IESEngine
    {
        public IESEngine() {  }
        public global::UnityEditor.TextureImporterType TextureGenerationType { set { } }
        public global::System.ValueTuple<string, global::UnityEngine.Texture> Generate2DCookie(global::UnityEditor.TextureImporterCompression compression, float coneAngle, int textureSize, bool applyLightAttenuation) { return default; }
        public global::System.ValueTuple<string, global::UnityEngine.Texture> GenerateCubeCookie(global::UnityEditor.TextureImporterCompression compression, int textureSize) { return default; }
        public string GetKeywordValue(string keyword) { return default; }
        public global::System.ValueTuple<float, string> GetMaximumIntensity() { return default; }
        public string GetPhotometricType() { return default; }
        public string ReadFile(string iesFilePath) { return default; }
    }
}
