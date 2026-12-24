using System.Collections.Generic;

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalShadowData : ContextItem
    {
        public int additionalLightsShadowmapHeight;
        public int additionalLightsShadowmapWidth;
        public List<Vector4> bias;
        public float mainLightShadowCascadeBorder;
        public int mainLightShadowCascadesCount;
        public Vector3 mainLightShadowCascadesSplit;
        public int mainLightShadowmapHeight;
        public int mainLightShadowmapWidth;
        public List<int> resolution;
        public int shadowmapDepthBufferBits;
        public bool supportsAdditionalLightShadows;
        public bool supportsMainLightShadows;
        public bool supportsSoftShadows;

        public override void Reset()
        {
            bias = null;
            resolution = null;
            mainLightShadowmapWidth = mainLightShadowmapHeight = 0;
            additionalLightsShadowmapWidth = additionalLightsShadowmapHeight = 0;
            mainLightShadowCascadesCount = shadowmapDepthBufferBits = 0;
            mainLightShadowCascadeBorder = 0;
            mainLightShadowCascadesSplit = default;
            supportsMainLightShadows = supportsAdditionalLightShadows = supportsSoftShadows = false;
        }
    }
}
