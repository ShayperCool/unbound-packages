using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalCameraData : ContextItem
    {
        public bool allowHDROutput;
        public AntialiasingMode antialiasing;
        public AntialiasingQuality antialiasingQuality;
        public Color backgroundColor;
        public Camera baseCamera;
        public Camera camera;
        public RenderTextureDescriptor cameraTargetDescriptor;
        public CameraType cameraType;
        public IEnumerator<Action<RenderTargetIdentifier, CommandBuffer>> captureActions;
        public bool clearDepth;
        public SortingCriteria defaultOpaqueSortFlags;
        public bool isAlphaOutputEnabled;
        public bool isDefaultViewport;
        public bool isDitheringEnabled;
        public bool isHdrEnabled;
        public bool isStopNaNEnabled;
        public float maxShadowDistance;
        public bool postProcessEnabled;
        public bool postProcessingRequiresDepthTexture;
        public float renderScale = 1.0f;
        public CameraRenderType renderType;
        public ScriptableRenderer renderer;
        public bool requiresDepthTexture;
        public bool requiresOpaqueTexture;
        public bool resolveFinalTarget;
        public RenderTexture targetTexture;
        public LayerMask volumeLayerMask;
        public Transform volumeTrigger;
        public Vector3 worldSpaceCameraPos;
        public bool xrRendering;
        internal bool isTargetFlipped;
        internal Matrix4x4 nonJitteredProjectionMatrix;
        internal bool hasNonJitteredProjectionMatrix;

        public ColorGamut hdrDisplayColorGamut => ColorGamut.sRGB;
        public HDROutputUtils.HDRDisplayInformation hdrDisplayInformation => default;
        public UniversalCameraHistory historyManager { get; set; }
        public bool isGameCamera => cameraType == CameraType.Game || cameraType == CameraType.VR;
        public bool isHDROutputActive => false;
        public bool isPreviewCamera => cameraType == CameraType.Preview;
        public bool isSceneViewCamera => cameraType == CameraType.SceneView;
        public bool rendersOverlayUI => isGameCamera && targetTexture == null;
        public int scaledWidth => cameraTargetDescriptor.width > 0 ? cameraTargetDescriptor.width : (camera != null ? camera.pixelWidth : 0);
        public int scaledHeight => cameraTargetDescriptor.height > 0 ? cameraTargetDescriptor.height : (camera != null ? camera.pixelHeight : 0);
        public XRPass xr => null;

        public UniversalCameraData() { }

        public Matrix4x4 GetViewMatrix(int viewIndex = 0) => camera != null ? camera.worldToCameraMatrix : Matrix4x4.identity;
        public Matrix4x4 GetProjectionMatrix(int viewIndex = 0) => camera != null ? camera.projectionMatrix : Matrix4x4.identity;
        public Matrix4x4 GetGPUProjectionMatrix(int viewIndex = 0) => camera != null ? GL.GetGPUProjectionMatrix(camera.projectionMatrix, IsCameraProjectionMatrixFlipped()) : Matrix4x4.identity;
        public Matrix4x4 GetGPUProjectionMatrixNoJitter(int viewIndex = 0)
        {
            if (camera == null)
                return Matrix4x4.identity;
            Matrix4x4 proj = hasNonJitteredProjectionMatrix ? nonJitteredProjectionMatrix : camera.nonJitteredProjectionMatrix;
            return GL.GetGPUProjectionMatrix(proj, IsCameraProjectionMatrixFlipped());
        }
        public bool IsCameraProjectionMatrixFlipped() => SystemInfo.graphicsUVStartsAtTop && (isTargetFlipped || targetTexture != null);
        public bool IsHandleYFlipped(RTHandle handle) => handle != null && SystemInfo.graphicsUVStartsAtTop;
        public bool IsRenderTargetProjectionMatrixFlipped(RTHandle color, RTHandle depth = null) => IsHandleYFlipped(color);

        public override void Reset()
        {
            allowHDROutput = false;
            antialiasing = AntialiasingMode.None;
            antialiasingQuality = AntialiasingQuality.High;
            backgroundColor = Color.black;
            baseCamera = null;
            camera = null;
            cameraTargetDescriptor = default;
            cameraType = CameraType.Game;
            captureActions = null;
            clearDepth = true;
            defaultOpaqueSortFlags = SortingCriteria.CommonOpaque;
            isAlphaOutputEnabled = false;
            isDefaultViewport = true;
            isDitheringEnabled = false;
            isHdrEnabled = false;
            isStopNaNEnabled = false;
            maxShadowDistance = 0f;
            postProcessEnabled = false;
            postProcessingRequiresDepthTexture = false;
            renderScale = 1f;
            renderType = CameraRenderType.Base;
            renderer = null;
            requiresDepthTexture = false;
            requiresOpaqueTexture = false;
            resolveFinalTarget = false;
            targetTexture = null;
            volumeLayerMask = 1;
            volumeTrigger = null;
            worldSpaceCameraPos = Vector3.zero;
            xrRendering = false;
            isTargetFlipped = false;
            nonJitteredProjectionMatrix = Matrix4x4.identity;
            hasNonJitteredProjectionMatrix = false;
        }
    }
}
