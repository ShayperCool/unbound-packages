using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Lift, Gamma, Gain")]
    public sealed partial class LiftGammaGain : VolumeComponent, IPostProcessComponent
    {
        private static readonly Vector4 s_Default = new Vector4(1f, 1f, 1f, 0f);
        public Vector4Parameter lift = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));
        public Vector4Parameter gamma = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));
        public Vector4Parameter gain = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));

        public LiftGammaGain() { }
        public bool IsActive() => lift.value != s_Default || gamma.value != s_Default || gain.value != s_Default;
        public bool IsTileCompatible() => true;
    }
}
