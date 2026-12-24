// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::UnityEngine.ExecuteAlways]
    [global::System.Serializable]
    public sealed partial class LensFlareComponentSRP : global::UnityEngine.MonoBehaviour
    {
        internal enum Version { Initial = 0, Latest = 1 }
        public bool allowOffScreen;
        public bool attenuationByLightShape;
        public global::UnityEngine.AnimationCurve distanceAttenuationCurve;
        [global::UnityEngine.Serialization.FormerlySerializedAs("volumetricCloudOcclusion")]
        [global::UnityEngine.Serialization.FormerlySerializedAs("useFogOpacityOcclusion")]
        public bool environmentOcclusion;
        public float intensity;
        public global::UnityEngine.Light lightOverride;
        public float maxAttenuationDistance;
        public float maxAttenuationScale;
        public float occlusionOffset;
        public float occlusionRadius;
        public global::UnityEngine.Rendering.TextureCurve occlusionRemapCurve;
        public global::UnityEngine.AnimationCurve radialScreenAttenuationCurve;
        public uint sampleCount;
        public float scale;
        public global::UnityEngine.AnimationCurve scaleByDistanceCurve;
        [global::System.Obsolete("Replaced by environmentOcclusion.", false)]
        public bool useBackgroundCloudOcclusion;
        public bool useOcclusion;
        [global::System.Obsolete("Replaced by environmentOcclusion.", false)]
        public bool useWaterOcclusion;
        [global::System.Obsolete("Please use environmentOcclusion instead.", false)]
        public bool volumetricCloudOcclusion;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.LensFlareDataSRP m_LensFlareData;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.LensFlareComponentSRP.Version version;
        public LensFlareComponentSRP() {  }
        public global::UnityEngine.Rendering.LensFlareDataSRP lensFlareData { get; set; }
        public float celestialProjectedOcclusionRadius(global::UnityEngine.Camera mainCam) { return default; }
    }
}
