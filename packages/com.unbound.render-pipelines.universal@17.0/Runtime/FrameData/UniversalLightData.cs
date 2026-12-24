// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalLightData : global::UnityEngine.Rendering.ContextItem
    {
        public int additionalLightsCount;
        public int mainLightIndex;
        public int maxPerObjectAdditionalLightsCount;
        public bool reflectionProbeBlending;
        public bool reflectionProbeBoxProjection;
        public bool shadeAdditionalLightsPerVertex;
        public bool supportsAdditionalLights;
        public bool supportsLightLayers;
        public bool supportsMixedLighting;
        public global::Unity.Collections.NativeArray<global::UnityEngine.Rendering.VisibleLight> visibleLights;
        public UniversalLightData() {  }
        public override void Reset() {  }
    }

}
