// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public sealed partial class ProbeVolumesOptions : global::UnityEngine.Rendering.VolumeComponent
    {
        public global::UnityEngine.Rendering.BoolParameter animateSamplingNoise;
        public global::UnityEngine.Rendering.ClampedFloatParameter intensityMultiplier;
        public global::UnityEngine.Rendering.APVLeakReductionModeParameter leakReductionMode;
        [global::System.Obsolete("This parameter isn't used anymore.", false)]
        public global::UnityEngine.Rendering.ClampedFloatParameter minValidDotProductValue;
        public global::UnityEngine.Rendering.ClampedFloatParameter normalBias;
        public global::UnityEngine.Rendering.BoolParameter occlusionOnlyReflectionNormalization;
        public global::UnityEngine.Rendering.ClampedFloatParameter samplingNoise;
        public global::UnityEngine.Rendering.BoolParameter scaleBiasWithMinProbeDistance;
        public global::UnityEngine.Rendering.ClampedFloatParameter skyOcclusionIntensityMultiplier;
        public global::UnityEngine.Rendering.ClampedFloatParameter viewBias;
        public global::UnityEngine.Rendering.Vector3Parameter worldOffset;
    }
}
