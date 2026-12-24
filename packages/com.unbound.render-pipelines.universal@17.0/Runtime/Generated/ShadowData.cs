using System.Collections.Generic;

namespace UnityEngine.Rendering.Universal
{
    public partial struct ShadowData
    {
        private readonly UniversalShadowData data;

        internal ShadowData(UniversalShadowData data) { this.data = data; }

        public int additionalLightsShadowmapHeight => data != null ? data.additionalLightsShadowmapHeight : default;
        public int additionalLightsShadowmapWidth => data != null ? data.additionalLightsShadowmapWidth : default;
        public List<Vector4> bias => data != null ? data.bias : default;
        public float mainLightShadowCascadeBorder => data != null ? data.mainLightShadowCascadeBorder : default;
        public int mainLightShadowCascadesCount => data != null ? data.mainLightShadowCascadesCount : default;
        public Vector3 mainLightShadowCascadesSplit => data != null ? data.mainLightShadowCascadesSplit : default;
        public int mainLightShadowmapHeight => data != null ? data.mainLightShadowmapHeight : default;
        public int mainLightShadowmapWidth => data != null ? data.mainLightShadowmapWidth : default;
        public List<int> resolution => data != null ? data.resolution : default;
        public int shadowmapDepthBufferBits => data != null ? data.shadowmapDepthBufferBits : default;
        public bool supportsAdditionalLightShadows => data != null ? data.supportsAdditionalLightShadows : default;
        public bool supportsMainLightShadows => data != null ? data.supportsMainLightShadows : default;
        public bool supportsSoftShadows => data != null ? data.supportsSoftShadows : default;
    }
}
