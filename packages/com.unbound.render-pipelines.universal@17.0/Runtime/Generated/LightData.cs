using Unity.Collections;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    public partial struct LightData
    {
        internal ContextContainer frameData;
        internal LightData(ContextContainer frameData) { this.frameData = frameData; }

        private UniversalLightData universalLightData => frameData != null ? frameData.Get<UniversalLightData>() : null;
        public int additionalLightsCount => universalLightData != null ? universalLightData.additionalLightsCount : 0;
        public int mainLightIndex => universalLightData != null ? universalLightData.mainLightIndex : -1;
        public int maxPerObjectAdditionalLightsCount => universalLightData != null ? universalLightData.maxPerObjectAdditionalLightsCount : 0;
        public bool reflectionProbeBlending => universalLightData != null && universalLightData.reflectionProbeBlending;
        public bool reflectionProbeBoxProjection => universalLightData != null && universalLightData.reflectionProbeBoxProjection;
        public bool shadeAdditionalLightsPerVertex => universalLightData != null && universalLightData.shadeAdditionalLightsPerVertex;
        public bool supportsAdditionalLights => universalLightData != null && universalLightData.supportsAdditionalLights;
        public bool supportsLightLayers => universalLightData != null && universalLightData.supportsLightLayers;
        public bool supportsMixedLighting => universalLightData != null && universalLightData.supportsMixedLighting;
        public NativeArray<VisibleLight> visibleLights => universalLightData != null ? universalLightData.visibleLights : default;
    }
}
