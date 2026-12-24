using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Bloom")]
    public sealed partial class Bloom : VolumeComponent, IPostProcessComponent
    {
        public ClampedIntParameter skipIterations = new ClampedIntParameter(1, 0, 16);
        public MinFloatParameter threshold = new MinFloatParameter(0.9f, 0f);
        public MinFloatParameter intensity = new MinFloatParameter(0f, 0f);
        public ClampedFloatParameter scatter = new ClampedFloatParameter(0.7f, 0f, 1f);
        public MinFloatParameter clamp = new MinFloatParameter(65472f, 0f);
        public ColorParameter tint = new ColorParameter(Color.white, false, false, true);
        public BoolParameter highQualityFiltering = new BoolParameter(false);
        public DownscaleParameter downscale = new DownscaleParameter(BloomDownscaleMode.Half);
        public ClampedIntParameter maxIterations = new ClampedIntParameter(6, 2, 8);
        public TextureParameter dirtTexture = new TextureParameter(null);
        public MinFloatParameter dirtIntensity = new MinFloatParameter(0f, 0f);

        public Bloom() { }
        public bool IsActive() => intensity.value > 0f;
        public bool IsTileCompatible() => false;
    }
}
