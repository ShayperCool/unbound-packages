// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial struct PostProcessingData
    {
        public global::UnityEngine.Rendering.Universal.ColorGradingMode gradingMode { get => default; }
        public int lutSize { get => default; }
        public bool supportDataDrivenLensFlare { get => default; }
        public bool supportScreenSpaceLensFlare { get => default; }
        public bool useFastSRGBLinearConversion { get => default; }
    }

}
