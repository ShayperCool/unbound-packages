// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial struct CameraData
    {
        internal global::UnityEngine.Rendering.ContextContainer frameData;
        internal CameraData(global::UnityEngine.Rendering.ContextContainer frameData) { this.frameData = frameData; }
        private UniversalCameraData ucd => frameData != null ? frameData.Get<UniversalCameraData>() : null;
        public bool allowHDROutput { get => ucd != null && ucd.allowHDROutput; }
        public global::UnityEngine.Rendering.Universal.AntialiasingMode antialiasing { get => ucd != null ? ucd.antialiasing : default; }
        public global::UnityEngine.Rendering.Universal.AntialiasingQuality antialiasingQuality { get => ucd != null ? ucd.antialiasingQuality : default; }
        public global::UnityEngine.Color backgroundColor { get => ucd != null ? ucd.backgroundColor : default; }
        public global::UnityEngine.Camera baseCamera { get => ucd != null ? ucd.baseCamera : null; }
        public global::UnityEngine.Camera camera { get => ucd != null ? ucd.camera : null; }
        public global::UnityEngine.RenderTextureDescriptor cameraTargetDescriptor { get => ucd != null ? ucd.cameraTargetDescriptor : default; }
        public global::UnityEngine.CameraType cameraType { get => ucd != null ? ucd.cameraType : default; }
        public global::System.Collections.Generic.IEnumerator<global::System.Action<global::UnityEngine.Rendering.RenderTargetIdentifier, global::UnityEngine.Rendering.CommandBuffer>> captureActions { get => ucd != null ? ucd.captureActions : null; }
        public bool clearDepth { get => ucd != null && ucd.clearDepth; }
        public global::UnityEngine.Rendering.SortingCriteria defaultOpaqueSortFlags { get => ucd != null ? ucd.defaultOpaqueSortFlags : default; }
        public global::UnityEngine.ColorGamut hdrDisplayColorGamut { get => ucd != null ? ucd.hdrDisplayColorGamut : default; }
        public global::UnityEngine.Rendering.HDROutputUtils.HDRDisplayInformation hdrDisplayInformation { get => ucd != null ? ucd.hdrDisplayInformation : default; }
        public global::UnityEngine.Rendering.Universal.UniversalCameraHistory historyManager { get => ucd != null ? ucd.historyManager : null; }
        public bool isAlphaOutputEnabled { get => ucd != null && ucd.isAlphaOutputEnabled; }
        public bool isDefaultViewport { get => ucd != null && ucd.isDefaultViewport; }
        public bool isDitheringEnabled { get => ucd != null && ucd.isDitheringEnabled; }
        public bool isHDROutputActive { get => ucd != null && ucd.isHDROutputActive; }
        public bool isHdrEnabled { get => ucd != null && ucd.isHdrEnabled; }
        public bool isPreviewCamera { get => ucd != null && ucd.isPreviewCamera; }
        public bool isSceneViewCamera { get => ucd != null && ucd.isSceneViewCamera; }
        public bool isStopNaNEnabled { get => ucd != null && ucd.isStopNaNEnabled; }
        public float maxShadowDistance { get => ucd != null ? ucd.maxShadowDistance : 0f; }
        public bool postProcessEnabled { get => ucd != null && ucd.postProcessEnabled; }
        public bool postProcessingRequiresDepthTexture { get => ucd != null && ucd.postProcessingRequiresDepthTexture; }
        public float renderScale { get => ucd != null ? ucd.renderScale : 1f; }
        public global::UnityEngine.Rendering.Universal.CameraRenderType renderType { get => ucd != null ? ucd.renderType : default; }
        public global::UnityEngine.Rendering.Universal.ScriptableRenderer renderer { get => ucd != null ? ucd.renderer : null; }
        public bool rendersOverlayUI { get => ucd != null && ucd.rendersOverlayUI; }
        public bool requiresDepthTexture { get => ucd != null && ucd.requiresDepthTexture; }
        public bool requiresOpaqueTexture { get => ucd != null && ucd.requiresOpaqueTexture; }
        public bool resolveFinalTarget { get => ucd != null && ucd.resolveFinalTarget; }
        public global::UnityEngine.RenderTexture targetTexture { get => ucd != null ? ucd.targetTexture : null; }
        public global::UnityEngine.LayerMask volumeLayerMask { get => ucd != null ? ucd.volumeLayerMask : default; }
        public global::UnityEngine.Transform volumeTrigger { get => ucd != null ? ucd.volumeTrigger : null; }
        public global::UnityEngine.Vector3 worldSpaceCameraPos { get => ucd != null ? ucd.worldSpaceCameraPos : default; }
        public global::UnityEngine.Experimental.Rendering.XRPass xr { get => ucd != null ? ucd.xr : null; }
        public bool xrRendering { get => ucd != null && ucd.xrRendering; }
        public global::UnityEngine.Matrix4x4 GetGPUProjectionMatrixNoJitter(int viewIndex = 0) { return ucd != null ? ucd.GetGPUProjectionMatrixNoJitter(viewIndex) : global::UnityEngine.Matrix4x4.identity; }
        public global::UnityEngine.Matrix4x4 GetGPUProjectionMatrix(int viewIndex = 0) { return ucd != null ? ucd.GetGPUProjectionMatrix(viewIndex) : global::UnityEngine.Matrix4x4.identity; }
        public global::UnityEngine.Matrix4x4 GetProjectionMatrix(int viewIndex = 0) { return ucd != null ? ucd.GetProjectionMatrix(viewIndex) : global::UnityEngine.Matrix4x4.identity; }
        public global::UnityEngine.Matrix4x4 GetViewMatrix(int viewIndex = 0) { return ucd != null ? ucd.GetViewMatrix(viewIndex) : global::UnityEngine.Matrix4x4.identity; }
        public bool IsCameraProjectionMatrixFlipped() { return ucd != null && ucd.IsCameraProjectionMatrixFlipped(); }
        public bool IsHandleYFlipped(global::UnityEngine.Rendering.RTHandle handle) { return ucd != null && ucd.IsHandleYFlipped(handle); }
        public bool IsRenderTargetProjectionMatrixFlipped(global::UnityEngine.Rendering.RTHandle color, global::UnityEngine.Rendering.RTHandle depth = null) { return ucd != null && ucd.IsRenderTargetProjectionMatrixFlipped(color, depth); }
    }

}
