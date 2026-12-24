// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public static partial class ShaderInput
    {

        public partial struct LightData
        {
            public global::UnityEngine.Vector4 attenuation;
            public global::UnityEngine.Vector4 color;
            public uint layerMask;
            public global::UnityEngine.Vector4 occlusionProbeChannels;
            public global::UnityEngine.Vector4 position;
            public global::UnityEngine.Vector4 spotDirection;
        }

        public partial struct ShadowData
        {
            public global::UnityEngine.Vector4 shadowParams;
            public global::UnityEngine.Matrix4x4 worldToShadowMatrix;
        }
    }

}
