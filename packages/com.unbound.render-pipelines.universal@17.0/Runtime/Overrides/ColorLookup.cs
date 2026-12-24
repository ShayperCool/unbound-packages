using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    [Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [VolumeComponentMenu("Post-processing/Color Lookup")]
    public sealed partial class ColorLookup : VolumeComponent, IPostProcessComponent
    {
        public TextureParameter texture = new TextureParameter(null);
        public ClampedFloatParameter contribution = new ClampedFloatParameter(0f, 0f, 1f);

        public ColorLookup() { }
        public bool IsActive() => contribution.value > 0f && ValidateLUT();
        public bool IsTileCompatible() => true;

        public bool ValidateLUT()
        {
            var asset = UniversalRenderPipeline.asset;
            if (asset == null || texture.value == null)
                return false;
            int lutSize = asset.colorGradingLutSize;
            if (texture.value.height != lutSize)
                return false;
            return texture.value is Texture2D t2d && t2d.width == lutSize * lutSize;
        }
    }
}
