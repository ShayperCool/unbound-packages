// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public partial class XRSRPSettings
    {
        public XRSRPSettings() {  }
        public static bool enabled { get => default; }
        public static global::UnityEngine.RenderTextureDescriptor eyeTextureDesc { get => default; }
        public static int eyeTextureHeight { get => default; }
        public static int eyeTextureWidth { get => default; }
        public static bool isDeviceActive { get => default; }
        public static string loadedDeviceName { get => default; }
        public static int mirrorViewMode { get; set; }
        public static float occlusionMeshScale { get; set; }
        public static string[] supportedDevices { get => default; }
        public static bool tryEnable { get => default; }
    }
}
