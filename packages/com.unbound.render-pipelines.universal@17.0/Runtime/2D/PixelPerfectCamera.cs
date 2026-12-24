using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.Rendering.Universal
{
    [AddComponentMenu("Rendering/2D/Pixel Perfect Camera")]
    [DisallowMultipleComponent]
    [ExecuteInEditMode]
    [RequireComponent(typeof(Camera))]
    [MovedFrom(true, "UnityEngine.Experimental.Rendering.Universal")]
    public partial class PixelPerfectCamera : MonoBehaviour, ISerializationCallbackReceiver, IPixelPerfectCamera
    {
        [SerializeField] private ComponentVersions m_ComponentVersion = ComponentVersions.Version_1;
        [SerializeField] private int m_AssetsPPU = 100;
        [SerializeField] private int m_RefResolutionX = 320;
        [SerializeField] private int m_RefResolutionY = 180;
        [SerializeField] private CropFrame m_CropFrame = CropFrame.None;
        [SerializeField] private GridSnapping m_GridSnapping = GridSnapping.None;
        [SerializeField] private PixelPerfectFilterMode m_FilterMode = PixelPerfectFilterMode.RetroAA;
        [SerializeField] private bool m_UpscaleRT = false;
        [SerializeField] private bool m_PixelSnapping = false;
        [SerializeField] private bool m_CropFrameX = false;
        [SerializeField] private bool m_CropFrameY = false;
        [SerializeField] private bool m_StretchFill = false;

        private Camera m_Camera;
        private bool m_HasSavedCameraState;
        private bool m_HasAppliedCropRect;
        private float m_SavedOrthoSize;
        private Rect m_SavedRect;

        public int assetsPPU { get => m_AssetsPPU; set => m_AssetsPPU = value > 0 ? value : 1; }
        public int refResolutionX { get => m_RefResolutionX; set => m_RefResolutionX = value > 0 ? value : 1; }
        public int refResolutionY { get => m_RefResolutionY; set => m_RefResolutionY = value > 0 ? value : 1; }
        public CropFrame cropFrame { get => m_CropFrame; set => m_CropFrame = value; }
        public GridSnapping gridSnapping { get => m_GridSnapping; set => m_GridSnapping = value; }
        public bool upscaleRT { get => m_UpscaleRT; set => m_UpscaleRT = value; }
        public bool pixelSnapping { get => m_PixelSnapping; set => m_PixelSnapping = value; }
        public bool cropFrameX { get => m_CropFrameX; set => m_CropFrameX = value; }
        public bool cropFrameY { get => m_CropFrameY; set => m_CropFrameY = value; }
        public bool stretchFill { get => m_StretchFill; set => m_StretchFill = value; }
        public bool requiresUpscalePass => m_UpscaleRT || m_GridSnapping == GridSnapping.UpscaleRenderTexture;

        private void EnsureCamera()
        {
            if (m_Camera == null)
                TryGetComponent<Camera>(out m_Camera);
        }

        private void GetScreenDimensions(out int width, out int height)
        {
            EnsureCamera();
            if (m_Camera != null && m_Camera.targetTexture != null)
            {
                width = Mathf.Max(1, m_Camera.targetTexture.width);
                height = Mathf.Max(1, m_Camera.targetTexture.height);
                return;
            }
            if (Screen.width > 0 && Screen.height > 0)
            {
                width = Screen.width;
                height = Screen.height;
                return;
            }
            if (m_Camera != null && m_Camera.pixelWidth > 0 && m_Camera.pixelHeight > 0)
            {
                width = m_Camera.pixelWidth;
                height = m_Camera.pixelHeight;
                return;
            }
            width = Mathf.Max(1, m_RefResolutionX);
            height = Mathf.Max(1, m_RefResolutionY);
        }

        internal void CalculateCameraProperties(int screenWidth, int screenHeight, out int zoom, out float orthoSize, out Rect viewportRect)
        {
            int sw = screenWidth > 0 ? screenWidth : 1;
            int sh = screenHeight > 0 ? screenHeight : 1;
            int rw = m_RefResolutionX > 0 ? m_RefResolutionX : 1;
            int rh = m_RefResolutionY > 0 ? m_RefResolutionY : 1;
            float ppu = m_AssetsPPU > 0 ? m_AssetsPPU : 1f;

            int verticalZoom = sh / rh;
            int horizontalZoom = sw / rw;
            zoom = Mathf.Max(1, Mathf.Min(verticalZoom, horizontalZoom));

            bool useCropX = m_CropFrameX || m_CropFrame == CropFrame.Pillarbox || m_CropFrame == CropFrame.Windowbox;
            bool useCropY = m_CropFrameY || m_CropFrame == CropFrame.Letterbox || m_CropFrame == CropFrame.Windowbox;
            bool useStretch = m_StretchFill || m_CropFrame == CropFrame.StretchFill;
            bool useUpscale = m_UpscaleRT || m_GridSnapping == GridSnapping.UpscaleRenderTexture;

            viewportRect = new Rect(0f, 0f, 1f, 1f);

            if (useStretch)
            {
                // Fit the exact reference resolution inside the screen preserving aspect ratio
                orthoSize = rh / (2f * ppu);
                float refAspect = (float)rw / rh;
                float screenAspect = (float)sw / sh;
                if (screenAspect > refAspect + 1e-4f)
                {
                    float w = refAspect / screenAspect;
                    viewportRect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
                }
                else if (screenAspect < refAspect - 1e-4f)
                {
                    float h = screenAspect / refAspect;
                    viewportRect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
                }
                return;
            }

            if (useCropX || useCropY)
            {
                int cropW = useCropX ? (rw * zoom) : sw;
                int cropH = useCropY ? (rh * zoom) : sh;
                if (cropW <= sw && cropH <= sh)
                {
                    float w = (float)cropW / sw;
                    float h = (float)cropH / sh;
                    viewportRect = new Rect((1f - w) * 0.5f, (1f - h) * 0.5f, w, h);
                    orthoSize = (cropH * 0.5f) / (ppu * zoom);
                }
                else
                {
                    // Screen smaller than reference resolution: fit reference frame cleanly without clipping
                    orthoSize = rh / (2f * ppu);
                    float refAspect = (float)rw / rh;
                    float screenAspect = (float)sw / sh;
                    if (useCropX && screenAspect > refAspect + 1e-4f)
                    {
                        float w = refAspect / screenAspect;
                        viewportRect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
                    }
                    else if (useCropY && screenAspect < refAspect - 1e-4f)
                    {
                        float h = screenAspect / refAspect;
                        viewportRect = new Rect(0f, (1f - h) * 0.5f, 1f, h);
                    }
                }
                return;
            }

            if (useUpscale)
            {
                int offscreenH = sh / zoom;
                if (offscreenH < 1) offscreenH = 1;
                if ((offscreenH % 2) != (rh % 2))
                    offscreenH += 1;
                orthoSize = offscreenH / (2f * ppu);
            }
            else
            {
                orthoSize = (sh * 0.5f) / (ppu * zoom);
            }
        }

        public int pixelRatio
        {
            get
            {
                GetScreenDimensions(out int sw, out int sh);
                int rw = m_RefResolutionX > 0 ? m_RefResolutionX : 1;
                int rh = m_RefResolutionY > 0 ? m_RefResolutionY : 1;
                int sx = sw / rw;
                int sy = sh / rh;
                int ratio = sx < sy ? sx : sy;
                return ratio < 1 ? 1 : ratio;
            }
        }

        public float orthographicSize
        {
            get
            {
                GetScreenDimensions(out int sw, out int sh);
                CalculateCameraProperties(sw, sh, out _, out float orthoSize, out _);
                return orthoSize;
            }
        }

        public PixelPerfectCamera() { }

        internal void ApplyToCamera()
        {
            if (!isActiveAndEnabled)
                return;
            EnsureCamera();
            if (m_Camera == null || !m_Camera.orthographic)
                return;

            if (!m_HasSavedCameraState)
            {
                m_SavedOrthoSize = m_Camera.orthographicSize;
                m_SavedRect = m_Camera.rect;
                m_HasSavedCameraState = true;
            }

            GetScreenDimensions(out int sw, out int sh);
            CalculateCameraProperties(sw, sh, out _, out float orthoSize, out Rect vpRect);
            if (Mathf.Abs(m_Camera.orthographicSize - orthoSize) > 1e-5f)
                m_Camera.orthographicSize = orthoSize;

            bool wantsCropRect = m_CropFrame != CropFrame.None || m_CropFrameX || m_CropFrameY || m_StretchFill;
            if (wantsCropRect)
            {
                if (m_Camera.rect != vpRect)
                    m_Camera.rect = vpRect;
                m_HasAppliedCropRect = true;
            }
            else if (m_HasAppliedCropRect)
            {
                if (m_Camera.rect != m_SavedRect)
                    m_Camera.rect = m_SavedRect;
                m_HasAppliedCropRect = false;
            }
        }

        private void OnEnable()
        {
            EnsureCamera();
            ApplyToCamera();
        }

        private void LateUpdate()
        {
            ApplyToCamera();
        }

        private void OnDisable()
        {
            if (m_HasSavedCameraState && m_Camera != null)
            {
                m_Camera.orthographicSize = m_SavedOrthoSize;
                m_Camera.rect = m_SavedRect;
                m_HasSavedCameraState = false;
                m_HasAppliedCropRect = false;
            }
        }

        public Vector3 RoundToPixel(Vector3 position)
        {
            float unitsPerPixel = 1.0f / ((m_AssetsPPU > 0 ? m_AssetsPPU : 1) * pixelRatio);
            if (unitsPerPixel == 0.0f)
                return position;
            return new Vector3(
                Mathf.Round(position.x / unitsPerPixel) * unitsPerPixel,
                Mathf.Round(position.y / unitsPerPixel) * unitsPerPixel,
                Mathf.Round(position.z / unitsPerPixel) * unitsPerPixel);
        }

        public float CorrectCinemachineOrthoSize(float targetOrthoSize)
        {
            return orthographicSize;
        }

        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize()
        {
            if (m_ComponentVersion == ComponentVersions.Version_Unserialized)
            {
                if (m_StretchFill)
                    m_CropFrame = CropFrame.StretchFill;
                else if (m_CropFrameX && m_CropFrameY)
                    m_CropFrame = CropFrame.Windowbox;
                else if (m_CropFrameX)
                    m_CropFrame = CropFrame.Pillarbox;
                else if (m_CropFrameY)
                    m_CropFrame = CropFrame.Letterbox;

                if (m_UpscaleRT)
                    m_GridSnapping = GridSnapping.UpscaleRenderTexture;
                else if (m_PixelSnapping)
                    m_GridSnapping = GridSnapping.PixelSnapping;

                m_StretchFill = false;
                m_CropFrameX = false;
                m_CropFrameY = false;
                m_UpscaleRT = false;
                m_PixelSnapping = false;
                m_ComponentVersion = ComponentVersions.Version_1;
            }
        }

        internal enum ComponentVersions { Version_Unserialized = 0, Version_1 = 1 }
        public enum CropFrame { None = 0, Pillarbox = 1, Letterbox = 2, Windowbox = 3, StretchFill = 4 }
        public enum GridSnapping { None = 0, PixelSnapping = 1, UpscaleRenderTexture = 2 }
        public enum PixelPerfectFilterMode { RetroAA = 0, Point = 1 }
    }
}
