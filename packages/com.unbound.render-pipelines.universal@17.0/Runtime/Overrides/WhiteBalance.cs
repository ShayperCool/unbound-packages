using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/White Balance")]
    public sealed partial class WhiteBalance : VolumeComponent, IPostProcessComponent
    {
        public ClampedFloatParameter temperature = new ClampedFloatParameter(0f, -100f, 100f);
        public ClampedFloatParameter tint = new ClampedFloatParameter(0f, -100f, 100f);

        public WhiteBalance() { }
        public bool IsActive() => temperature.value != 0f || tint.value != 0f;
        public bool IsTileCompatible() => true;
    }
}
