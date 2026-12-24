// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Obsolete("BatchRendererGroupGlobals and associated cbuffer are now set automatically by Unity. Setting it manually is no longer necessary or supported.", false)]
    [global::System.Serializable]
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    public partial struct BatchRendererGroupGlobals : global::System.IEquatable<global::UnityEngine.Rendering.BatchRendererGroupGlobals>
    {
        public const string kGlobalsPropertyName = "unity_DOTSInstanceGlobalValues";
        public global::UnityEngine.Vector4 ProbesOcclusion;
        public global::UnityEngine.Rendering.SHCoefficients SHCoefficients;
        public global::UnityEngine.Vector4 SpecCube0_HDR;
        public global::UnityEngine.Vector4 SpecCube1_HDR;
        public static readonly int kGlobalsPropertyId;
        public static global::UnityEngine.Rendering.BatchRendererGroupGlobals Default { get => default; }
        public override bool Equals(object obj) { return default; }
        public bool Equals(global::UnityEngine.Rendering.BatchRendererGroupGlobals other) { return default; }
        public override int GetHashCode() { return default; }
        public static bool operator ==(global::UnityEngine.Rendering.BatchRendererGroupGlobals left, global::UnityEngine.Rendering.BatchRendererGroupGlobals right) => default;
        public static bool operator !=(global::UnityEngine.Rendering.BatchRendererGroupGlobals left, global::UnityEngine.Rendering.BatchRendererGroupGlobals right) => default;
    }
}
