using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Split Toning")]
    public sealed partial class SplitToning : VolumeComponent, IPostProcessComponent
    {
        public ColorParameter shadows = new ColorParameter(Color.grey, false, false, true);
        public ColorParameter highlights = new ColorParameter(Color.grey, false, false, true);
        public ClampedFloatParameter balance = new ClampedFloatParameter(0f, -100f, 100f);

        public SplitToning() { }
        public bool IsActive() => shadows.value != Color.grey || highlights.value != Color.grey;
        public bool IsTileCompatible() => true;
    }
}
