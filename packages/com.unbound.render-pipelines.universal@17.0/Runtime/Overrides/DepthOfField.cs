using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Depth Of Field")]
    public sealed partial class DepthOfField : VolumeComponent, IPostProcessComponent
    {
        public DepthOfFieldModeParameter mode = new DepthOfFieldModeParameter(DepthOfFieldMode.Off);
        public MinFloatParameter gaussianStart = new MinFloatParameter(10f, 0f);
        public MinFloatParameter gaussianEnd = new MinFloatParameter(30f, 0f);
        public ClampedFloatParameter gaussianMaxRadius = new ClampedFloatParameter(1f, 0.5f, 1.5f);
        public BoolParameter highQualitySampling = new BoolParameter(false);
        public MinFloatParameter focusDistance = new MinFloatParameter(10f, 0.1f);
        public ClampedFloatParameter focalLength = new ClampedFloatParameter(50f, 1f, 300f);
        public ClampedFloatParameter aperture = new ClampedFloatParameter(5.6f, 1f, 32f);
        public ClampedIntParameter bladeCount = new ClampedIntParameter(5, 3, 9);
        public ClampedFloatParameter bladeCurvature = new ClampedFloatParameter(1f, 0f, 1f);
        public ClampedFloatParameter bladeRotation = new ClampedFloatParameter(0f, -180f, 180f);

        public DepthOfField() { }
        public bool IsActive() => mode.value != DepthOfFieldMode.Off && SystemInfo.graphicsShaderLevel >= 35;
        public bool IsTileCompatible() => false;
    }
}
