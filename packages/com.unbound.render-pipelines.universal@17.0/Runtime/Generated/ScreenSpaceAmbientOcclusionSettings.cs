// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class ScreenSpaceAmbientOcclusionSettings
    {
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusionSettings.AOMethodOptions AOMethod;
        [global::UnityEngine.SerializeField]
        internal bool Downsample;
        [global::UnityEngine.SerializeField]
        internal bool AfterOpaque;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusionSettings.DepthSource Source;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusionSettings.NormalQuality NormalSamples;
        [global::UnityEngine.SerializeField]
        internal float Intensity;
        [global::UnityEngine.SerializeField]
        internal float DirectLightingStrength;
        [global::UnityEngine.SerializeField]
        internal float Radius;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusionSettings.AOSampleOption Samples;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusionSettings.BlurQualityOptions BlurQuality;
        [global::UnityEngine.SerializeField]
        internal float Falloff;
        [global::UnityEngine.SerializeField]
        internal int SampleCount;

        internal enum AOMethodOptions
        {
            BlueNoise = 0,
            InterleavedGradient = 1,
        }

        internal enum AOSampleOption
        {
            High = 0,
            Medium = 1,
            Low = 2,
        }

        internal enum BlurQualityOptions
        {
            High = 0,
            Medium = 1,
            Low = 2,
        }

        internal enum DepthSource
        {
            Depth = 0,
            DepthNormals = 1,
        }

        internal enum NormalQuality
        {
            Low = 0,
            Medium = 1,
            High = 2,
        }
    }

}
