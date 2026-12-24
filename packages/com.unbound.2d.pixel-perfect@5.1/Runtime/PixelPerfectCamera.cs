#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UnityEngine.U2D
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
#if ENABLE_URP
    [AddComponentMenu("")]
#else
    [AddComponentMenu("Rendering/Pixel Perfect Camera")]
#endif
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.2d.pixel-perfect@latest/index.html?subfolder=/manual/index.html%23properties")]
    public class PixelPerfectCamera : MonoBehaviour, IPixelPerfectCamera
    {
        [SerializeField] private int m_AssetsPPU = 100;
        [SerializeField] private int m_RefResolutionX = 320;
        [SerializeField] private int m_RefResolutionY = 180;
        [SerializeField] private bool m_UpscaleRT = false;
        [SerializeField] private bool m_PixelSnapping = false;
        [SerializeField] private bool m_CropFrameX = false;
        [SerializeField] private bool m_CropFrameY = false;
        [SerializeField] private bool m_StretchFill = false;

        private Camera m_Camera;
        private PixelPerfectCameraInternal m_Internal;
        private bool m_CinemachineCompatibilityMode = false;
#if UNITY_EDITOR
        private bool m_PlayModeStateHooked = false;
#endif

        public int assetsPPU
        {
            get { return m_AssetsPPU; }
            set { m_AssetsPPU = value > 0 ? value : 1; }
        }

        public int refResolutionX
        {
            get { return m_RefResolutionX; }
            set { m_RefResolutionX = value > 0 ? value : 1; }
        }

        public int refResolutionY
        {
            get { return m_RefResolutionY; }
            set { m_RefResolutionY = value > 0 ? value : 1; }
        }

        public bool upscaleRT
        {
            get { return m_UpscaleRT; }
            set { m_UpscaleRT = value; }
        }

        public bool pixelSnapping
        {
            get { return m_PixelSnapping; }
            set { m_PixelSnapping = value; }
        }

        public bool cropFrameX
        {
            get { return m_CropFrameX; }
            set { m_CropFrameX = value; }
        }

        public bool cropFrameY
        {
            get { return m_CropFrameY; }
            set { m_CropFrameY = value; }
        }

        public bool stretchFill
        {
            get { return m_StretchFill; }
            set { m_StretchFill = value; }
        }

        public int pixelRatio
        {
            get
            {
                if (m_Internal == null)
                    return 1;

                if (m_CinemachineCompatibilityMode)
                    return m_UpscaleRT ? m_Internal.zoom * m_Internal.cinemachineVCamZoom : m_Internal.cinemachineVCamZoom;

                return m_Internal.zoom;
            }
        }

        public Vector3 RoundToPixel(Vector3 position)
        {
            if (m_Internal == null)
                return position;

            float unitsPerPixel = m_Internal.unitsPerPixel;
            if (unitsPerPixel == 0.0f)
                return position;

            Vector3 result;
            result.x = Mathf.Round(position.x / unitsPerPixel) * unitsPerPixel;
            result.y = Mathf.Round(position.y / unitsPerPixel) * unitsPerPixel;
            result.z = Mathf.Round(position.z / unitsPerPixel) * unitsPerPixel;
            return result;
        }

        public float CorrectCinemachineOrthoSize(float targetOrthoSize)
        {
            m_CinemachineCompatibilityMode = true;

            if (m_Internal == null)
                return targetOrthoSize;

            return m_Internal.CorrectCinemachineOrthoSize(targetOrthoSize, m_UpscaleRT, m_PixelSnapping, m_AssetsPPU);
        }

        private void PixelSnap()
        {
            Vector3 cameraPosition = m_Camera.transform.position;
            Vector3 roundedCameraPosition = RoundToPixel(cameraPosition);
            Vector3 offset = roundedCameraPosition - cameraPosition;
            offset.z = -offset.z;

            Matrix4x4 offsetMatrix = Matrix4x4.TRS(-offset, Quaternion.identity, new Vector3(1.0f, 1.0f, -1.0f));
            m_Camera.worldToCameraMatrix = offsetMatrix * m_Camera.transform.worldToLocalMatrix;
        }

        private void Awake()
        {
            m_Camera = GetComponent<Camera>();
            m_Internal = new PixelPerfectCameraInternal(this);

            m_Internal.hasPostProcessLayer = GetComponent("PostProcessLayer") != null;

            if (m_Camera != null)
            {
                m_Internal.originalOrthoSize = m_Camera.orthographicSize;

                if (m_Camera.targetTexture != null)
                    Debug.LogWarning("Render to texture is not supported by Pixel Perfect Camera.", m_Camera);
            }
        }

        private void LateUpdate()
        {
            if (m_Internal == null || m_Camera == null)
                return;

            m_Internal.CalculateCameraProperties(Screen.width, Screen.height);
            m_Camera.forceIntoRenderTexture = m_Internal.hasPostProcessLayer || m_Internal.useOffscreenRT;
        }

        private void OnPreCull()
        {
            if (m_Internal == null || m_Camera == null)
                return;

#if UNITY_EDITOR
            if (EditorApplication.isPaused)
                LateUpdate();
#endif

            PixelSnap();

            if (m_Internal.pixelRect != Rect.zero)
                m_Camera.pixelRect = m_Internal.pixelRect;
            else
                m_Camera.rect = new Rect(0.0f, 0.0f, 1.0f, 1.0f);

            if (!m_CinemachineCompatibilityMode)
                m_Camera.orthographicSize = m_Internal.orthoSize;
        }

        private void OnPreRender()
        {
            if (m_Internal == null)
                return;

            if (m_CropFrameX || m_CropFrameY)
                GL.Clear(false, true, Color.black);

            PixelPerfectRendering.pixelSnapSpacing = m_Internal.unitsPerPixel;
        }

        private void OnPostRender()
        {
            PixelPerfectRendering.pixelSnapSpacing = 0.0f;

            if (m_Internal == null || m_Camera == null)
                return;

            if (m_Internal.useOffscreenRT)
            {
                RenderTexture activeRt = m_Camera.activeTexture;
                if (activeRt != null)
                    activeRt.filterMode = m_Internal.useStretchFill ? FilterMode.Bilinear : FilterMode.Point;

                m_Camera.pixelRect = m_Internal.CalculatePostRenderPixelRect(m_Camera.aspect, Screen.width, Screen.height);
            }
        }

        private void OnEnable()
        {
            m_CinemachineCompatibilityMode = false;

#if UNITY_EDITOR
            if (!EditorApplication.isPlaying && !m_PlayModeStateHooked)
            {
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
                m_PlayModeStateHooked = true;
            }
#endif
        }

        internal void OnDisable()
        {
            if (m_Camera != null)
            {
                m_Camera.rect = new Rect(0.0f, 0.0f, 1.0f, 1.0f);
                if (m_Internal != null)
                {
                    m_Camera.orthographicSize = m_Internal.originalOrthoSize;
                    m_Camera.forceIntoRenderTexture = m_Internal.hasPostProcessLayer;
                }
                m_Camera.ResetAspect();
                m_Camera.ResetWorldToCameraMatrix();
            }

#if UNITY_EDITOR
            if (m_PlayModeStateHooked)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                m_PlayModeStateHooked = false;
            }
#endif
        }

#if UNITY_EDITOR
        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                runInEditMode = false;
                OnDisable();
            }
        }
#endif

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private void OnGUI()
        {
#if UNITY_EDITOR
            if (!EditorApplication.isPlaying && !runInEditMode)
                return;
#endif
            if (m_Internal == null || m_Camera == null)
                return;

            Color savedColor = GUI.color;
            GUI.color = Color.red;

            int renderWidth = m_Internal.useOffscreenRT ? m_Internal.offscreenRTWidth : m_Camera.pixelWidth;
            int renderHeight = m_Internal.useOffscreenRT ? m_Internal.offscreenRTHeight : m_Camera.pixelHeight;

            if (renderWidth % 2 != 0 || renderHeight % 2 != 0)
            {
                GUILayout.Box(string.Format(
                    "Rendering at an odd-numbered resolution ({0} * {1}). Pixel elements may not render properly.",
                    renderWidth,
                    renderHeight));
            }

            if (Screen.width < m_RefResolutionX || Screen.height < m_RefResolutionY)
            {
                GUILayout.Box("Target resolution is smaller than the reference resolution. Image may appear cropped or distorted.");
            }

            GUI.color = savedColor;
        }
#endif
    }
}
