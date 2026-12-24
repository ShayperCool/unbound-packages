// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalPostProcessingData : global::UnityEngine.Rendering.ContextItem
    {
        public global::UnityEngine.Rendering.Universal.ColorGradingMode gradingMode;
        public bool isEnabled;
        public int lutSize;
        public bool supportDataDrivenLensFlare;
        public bool supportScreenSpaceLensFlare;
        public bool useFastSRGBLinearConversion;
        public UniversalPostProcessingData() {  }
        public override void Reset() {  }
    }

}
