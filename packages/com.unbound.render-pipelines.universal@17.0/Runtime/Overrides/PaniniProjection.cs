using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Panini Projection")]
    public sealed partial class PaniniProjection : VolumeComponent, IPostProcessComponent
    {
        public ClampedFloatParameter distance = new ClampedFloatParameter(0f, 0f, 1f);
        public ClampedFloatParameter cropToFit = new ClampedFloatParameter(1f, 0f, 1f);

        public PaniniProjection() { }
        public bool IsActive() => distance.value > 0f;
        public bool IsTileCompatible() => false;
    }
}
