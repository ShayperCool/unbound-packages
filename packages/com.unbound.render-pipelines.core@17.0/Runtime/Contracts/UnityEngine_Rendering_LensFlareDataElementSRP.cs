// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public sealed partial class LensFlareDataElementSRP
    {
        public bool allowMultipleElement;
        public float angularOffset;
        public bool autoRotate;
        public global::UnityEngine.Rendering.SRPLensFlareBlendMode blendMode;
        public global::UnityEngine.Gradient colorGradient;
        public global::UnityEngine.AnimationCurve distortionCurve;
        public bool distortionRelativeToCenter;
        public global::UnityEngine.Rendering.SRPLensFlareDistribution distribution;
        public bool enableRadialDistortion;
        public global::UnityEngine.Rendering.SRPLensFlareType flareType;
        public float hoopFactor;
        public bool inverseSDF;
        public float lengthSpread;
        public global::UnityEngine.Rendering.LensFlareDataSRP lensFlareDataSRP;
        public global::UnityEngine.Texture lensFlareTexture;
        public bool modulateByLightColor;
        public float noiseAmplitude;
        public int noiseFrequency;
        public float noiseSpeed;
        public float position;
        public global::UnityEngine.AnimationCurve positionCurve;
        public global::UnityEngine.Vector2 positionOffset;
        public global::UnityEngine.Vector2 positionVariation;
        public bool preserveAspectRatio;
        public float ringThickness;
        public float rotation;
        public float rotationVariation;
        public global::UnityEngine.AnimationCurve scaleCurve;
        public float scaleVariation;
        public int seed;
        public float shapeCutOffRadius;
        public float shapeCutOffSpeed;
        public global::UnityEngine.Vector2 sizeXY;
        public global::UnityEngine.Vector2 targetSizeDistortion;
        public global::UnityEngine.Color tint;
        public global::UnityEngine.Rendering.SRPLensFlareColorType tintColorType;
        public global::UnityEngine.Rendering.TextureGradient tintGradient;
        public global::UnityEngine.Vector2 translationScale;
        public float uniformAngle;
        public global::UnityEngine.AnimationCurve uniformAngleCurve;
        public float uniformScale;
        public bool visible;
        [global::UnityEngine.Serialization.FormerlySerializedAs("localIntensity")]
        [global::UnityEngine.SerializeField]
        private float m_LocalIntensity;
        [global::UnityEngine.Serialization.FormerlySerializedAs("count")]
        [global::UnityEngine.SerializeField]
        private int m_Count;
        [global::UnityEngine.SerializeField]
        private bool isFoldOpened;
        [global::UnityEngine.Serialization.FormerlySerializedAs("intensityVariation")]
        [global::UnityEngine.SerializeField]
        private float m_IntensityVariation;
        [global::UnityEngine.Serialization.FormerlySerializedAs("fallOff")]
        [global::UnityEngine.SerializeField]
        private float m_FallOff;
        [global::UnityEngine.Serialization.FormerlySerializedAs("edgeOffset")]
        [global::UnityEngine.SerializeField]
        private float m_EdgeOffset;
        [global::UnityEngine.Serialization.FormerlySerializedAs("sideCount")]
        [global::UnityEngine.SerializeField]
        private int m_SideCount;
        [global::UnityEngine.Serialization.FormerlySerializedAs("sdfRoundness")]
        [global::UnityEngine.SerializeField]
        private float m_SdfRoundness;
        public LensFlareDataElementSRP() {  }
        public global::UnityEngine.Rendering.LensFlareDataElementSRP Clone() { return default; }
    }
}
