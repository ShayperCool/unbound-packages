using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Shadows, Midtones, Highlights")]
    public sealed partial class ShadowsMidtonesHighlights : VolumeComponent, IPostProcessComponent
    {
        private static readonly Vector4 s_Default = new Vector4(1f, 1f, 1f, 0f);
        public Vector4Parameter shadows = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));
        public Vector4Parameter midtones = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));
        public Vector4Parameter highlights = new Vector4Parameter(new Vector4(1f, 1f, 1f, 0f));
        public MinFloatParameter shadowsStart = new MinFloatParameter(0f, 0f);
        public MinFloatParameter shadowsEnd = new MinFloatParameter(0.3f, 0f);
        public MinFloatParameter highlightsStart = new MinFloatParameter(0.55f, 0f);
        public MinFloatParameter highlightsEnd = new MinFloatParameter(1f, 0f);

        public ShadowsMidtonesHighlights() { }
        public bool IsActive() => shadows.value != s_Default || midtones.value != s_Default || highlights.value != s_Default;
        public bool IsTileCompatible() => true;
    }
}
