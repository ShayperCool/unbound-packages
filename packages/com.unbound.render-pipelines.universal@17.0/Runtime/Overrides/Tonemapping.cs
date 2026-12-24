using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Tonemapping")]
    public sealed partial class Tonemapping : VolumeComponent, IPostProcessComponent
    {
        public TonemappingModeParameter mode = new TonemappingModeParameter(TonemappingMode.None);
        public NeutralRangeReductionModeParameter neutralHDRRangeReductionMode = new NeutralRangeReductionModeParameter(NeutralRangeReductionMode.BT2390);
        public HDRACESPresetParameter acesPreset = new HDRACESPresetParameter(HDRACESPreset.ACES1000Nits);
        public ClampedFloatParameter hueShiftAmount = new ClampedFloatParameter(0f, 0f, 1f);
        public BoolParameter detectPaperWhite = new BoolParameter(false);
        public ClampedFloatParameter paperWhite = new ClampedFloatParameter(300f, 0f, 400f);
        public BoolParameter detectBrightnessLimits = new BoolParameter(true);
        public ClampedFloatParameter minNits = new ClampedFloatParameter(0.005f, 0f, 50f);
        public ClampedFloatParameter maxNits = new ClampedFloatParameter(1000f, 0f, 5000f);

        public Tonemapping() { }
        public bool IsActive() => mode.value != TonemappingMode.None;
        public bool IsTileCompatible() => true;
    }
}
