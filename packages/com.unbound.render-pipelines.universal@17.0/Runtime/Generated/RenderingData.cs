using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    public partial struct RenderingData
    {
        internal ContextContainer frameData;
        public CameraData cameraData;
        public LightData lightData;
        public PostProcessingData postProcessingData;
        public ShadowData shadowData;

        internal RenderingData(ContextContainer frameData)
        {
            this.frameData = frameData;
            this.cameraData = new CameraData(frameData);
            this.lightData = new LightData(frameData);
            this.postProcessingData = default;
            this.shadowData = frameData != null && frameData.Contains<UniversalShadowData>()
                ? new ShadowData(frameData.Get<UniversalShadowData>()) : default;
        }

        private UniversalRenderingData universalRenderingData => frameData != null ? frameData.Get<UniversalRenderingData>() : null;
        public CullingResults cullResults => universalRenderingData != null ? universalRenderingData.cullResults : default;
        public PerObjectData perObjectData => universalRenderingData != null ? universalRenderingData.perObjectData : default;
        public bool postProcessingEnabled => frameData != null && frameData.Contains<UniversalCameraData>() && frameData.Get<UniversalCameraData>().postProcessEnabled;
        public bool supportsDynamicBatching => universalRenderingData != null && universalRenderingData.supportsDynamicBatching;
    }
}
