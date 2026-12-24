// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    public partial struct SHCoefficients : global::System.IEquatable<global::UnityEngine.Rendering.SHCoefficients>
    {
        public global::UnityEngine.Vector4 ProbesOcclusion;
        public global::UnityEngine.Vector4 SHAb;
        public global::UnityEngine.Vector4 SHAg;
        public global::UnityEngine.Vector4 SHAr;
        public global::UnityEngine.Vector4 SHBb;
        public global::UnityEngine.Vector4 SHBg;
        public global::UnityEngine.Vector4 SHBr;
        public global::UnityEngine.Vector4 SHC;

        public SHCoefficients(global::UnityEngine.Rendering.SphericalHarmonicsL2 sh)
            : this(sh, global::UnityEngine.Vector4.one)
        {
        }

        public SHCoefficients(global::UnityEngine.Rendering.SphericalHarmonicsL2 sh, global::UnityEngine.Vector4 probesOcclusion)
        {
            SHAr = new global::UnityEngine.Vector4(sh[0, 3], sh[0, 1], sh[0, 2], sh[0, 0] - sh[0, 6]);
            SHAg = new global::UnityEngine.Vector4(sh[1, 3], sh[1, 1], sh[1, 2], sh[1, 0] - sh[1, 6]);
            SHAb = new global::UnityEngine.Vector4(sh[2, 3], sh[2, 1], sh[2, 2], sh[2, 0] - sh[2, 6]);
            SHBr = new global::UnityEngine.Vector4(sh[0, 4], sh[0, 5], sh[0, 6] * 3.0f, sh[0, 7]);
            SHBg = new global::UnityEngine.Vector4(sh[1, 4], sh[1, 5], sh[1, 6] * 3.0f, sh[1, 7]);
            SHBb = new global::UnityEngine.Vector4(sh[2, 4], sh[2, 5], sh[2, 6] * 3.0f, sh[2, 7]);
            SHC = new global::UnityEngine.Vector4(sh[0, 8], sh[1, 8], sh[2, 8], 1.0f);
            ProbesOcclusion = probesOcclusion;
        }

        public override bool Equals(object obj) => obj is SHCoefficients other && Equals(other);

        public bool Equals(global::UnityEngine.Rendering.SHCoefficients other) =>
            SHAr.Equals(other.SHAr) && SHAg.Equals(other.SHAg) && SHAb.Equals(other.SHAb) &&
            SHBr.Equals(other.SHBr) && SHBg.Equals(other.SHBg) && SHBb.Equals(other.SHBb) &&
            SHC.Equals(other.SHC) && ProbesOcclusion.Equals(other.ProbesOcclusion);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = SHAr.GetHashCode();
                hash = (hash * 397) ^ SHAg.GetHashCode();
                hash = (hash * 397) ^ SHAb.GetHashCode();
                hash = (hash * 397) ^ SHBr.GetHashCode();
                hash = (hash * 397) ^ SHBg.GetHashCode();
                hash = (hash * 397) ^ SHBb.GetHashCode();
                hash = (hash * 397) ^ SHC.GetHashCode();
                hash = (hash * 397) ^ ProbesOcclusion.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(global::UnityEngine.Rendering.SHCoefficients left, global::UnityEngine.Rendering.SHCoefficients right) => left.Equals(right);
        public static bool operator !=(global::UnityEngine.Rendering.SHCoefficients left, global::UnityEngine.Rendering.SHCoefficients right) => !left.Equals(right);
    }
}
