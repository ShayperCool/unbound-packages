// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public static partial class TemporalAA
    {

        [global::System.Serializable]
        public partial struct Settings
        {
            [global::UnityEngine.SerializeField]
            [global::UnityEngine.Serialization.FormerlySerializedAs("quality")]
            internal global::UnityEngine.Rendering.Universal.TemporalAAQuality m_Quality;
            [global::UnityEngine.SerializeField]
            [global::UnityEngine.Serialization.FormerlySerializedAs("frameInfluence")]
            internal float m_FrameInfluence;
            [global::UnityEngine.SerializeField]
            [global::UnityEngine.Serialization.FormerlySerializedAs("jitterScale")]
            internal float m_JitterScale;
            [global::UnityEngine.SerializeField]
            [global::UnityEngine.Serialization.FormerlySerializedAs("mipBias")]
            internal float m_MipBias;
            [global::UnityEngine.SerializeField]
            [global::UnityEngine.Serialization.FormerlySerializedAs("varianceClampScale")]
            internal float m_VarianceClampScale;
            [global::UnityEngine.SerializeField]
            [global::UnityEngine.Serialization.FormerlySerializedAs("contrastAdaptiveSharpening")]
            internal float m_ContrastAdaptiveSharpening;
            public float baseBlendFactor { get => default; set { } }
            public float contrastAdaptiveSharpening { get => default; set { } }
            public float jitterScale { get => default; set { } }
            public float mipBias { get => default; set { } }
            public global::UnityEngine.Rendering.Universal.TemporalAAQuality quality { get => default; set { } }
            public float varianceClampScale { get => default; set { } }
            public static global::UnityEngine.Rendering.Universal.TemporalAA.Settings Create() { return default; }
        }
    }

}
