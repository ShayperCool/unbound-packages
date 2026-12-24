using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Chromatic Aberration")]
    public sealed partial class ChromaticAberration : VolumeComponent, IPostProcessComponent
    {
        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);

        public ChromaticAberration() { }
        public bool IsActive() => intensity.value > 0f;
        public bool IsTileCompatible() => false;
    }
}
