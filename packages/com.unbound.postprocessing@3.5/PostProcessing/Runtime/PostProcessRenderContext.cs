using System.Collections.Generic;

namespace UnityEngine.Rendering.PostProcessing
{
    public sealed class PostProcessRenderContext
    {
        public enum StereoRenderingMode
        {
            MultiPass = 0,
            SinglePass = 1,
            SinglePassInstanced = 2,
            SinglePassMultiview = 3
        }

        Camera m_Camera;
        public Camera camera
        {
            get => m_Camera;
            set
            {
                m_Camera = value;
                if (m_Camera != null)
                {
                    width = m_Camera.pixelWidth;
                    height = m_Camera.pixelHeight;
                    screenWidth = width;
                    screenHeight = height;
                }
            }
        }

        public CommandBuffer command { get; set; }
        public RenderTargetIdentifier source { get; set; }
        public RenderTargetIdentifier destination { get; set; }
        public RenderTextureFormat sourceFormat { get; set; }
        public bool flip { get; set; }

        public PostProcessResources resources { get; internal set; }
        public PropertySheetFactory propertySheets { get; internal set; }
        public Dictionary<string, object> userData { get; private set; }
        public PostProcessDebugLayer debugLayer { get; internal set; }

        public int width { get; internal set; }
        public int height { get; internal set; }
        public bool stereoActive { get; internal set; }
        public int xrActiveEye { get; set; }
        public StereoRenderingMode stereoRenderingMode { get; internal set; }
        public int numberOfEyes { get; internal set; }
        public int screenWidth { get; internal set; }
        public int screenHeight { get; internal set; }
        public bool isSceneView { get; internal set; }
        public PostProcessLayer.Antialiasing antialiasing { get; internal set; }
        public TemporalAntialiasing temporalAntialiasing { get; internal set; }

        internal PropertySheet uberSheet;
        internal Texture autoExposureTexture;
        internal LogHistogram logHistogram;
        internal Texture logLut;
        internal AutoExposure autoExposure;
        internal int bloomBufferNameID;
        internal bool physicalCamera;

        RenderTextureDescriptor m_SourceDescriptor;

        public PostProcessRenderContext()
        {
            userData = new Dictionary<string, object>();
            numberOfEyes = 1;
        }

        public void Reset()
        {
            m_Camera = null;
            width = 0;
            height = 0;
            screenWidth = 0;
            screenHeight = 0;
            stereoActive = false;
            numberOfEyes = 1;
            xrActiveEye = 0;
            stereoRenderingMode = StereoRenderingMode.MultiPass;
            isSceneView = false;
            antialiasing = PostProcessLayer.Antialiasing.None;
            temporalAntialiasing = null;
            resources = null;
            propertySheets = null;
            debugLayer = null;
            command = null;
            source = BuiltinRenderTextureType.CameraTarget;
            destination = BuiltinRenderTextureType.CameraTarget;
            sourceFormat = RenderTextureFormat.ARGBHalf;
            flip = false;
            uberSheet = null;
            autoExposureTexture = RuntimeUtilities.whiteTexture;
            logLut = null;
            autoExposure = null;
            bloomBufferNameID = -1;
            physicalCamera = false;
            userData.Clear();
            m_SourceDescriptor = new RenderTextureDescriptor(0, 0);
        }

        public bool IsTemporalAntialiasingActive()
        {
            return antialiasing == PostProcessLayer.Antialiasing.TemporalAntialiasing
                && !isSceneView
                && temporalAntialiasing != null
                && temporalAntialiasing.IsSupported();
        }

        public bool IsDebugOverlayEnabled(DebugOverlay overlay)
        {
            return debugLayer.debugOverlay == overlay;
        }

        public void PushDebugOverlay(CommandBuffer cmd, RenderTargetIdentifier source, PropertySheet sheet, int pass)
        {
            debugLayer.PushDebugOverlay(cmd, source, sheet, pass);
        }

        RenderTextureDescriptor GetDescriptor(int depthBufferBits = 0, RenderTextureFormat colorFormat = RenderTextureFormat.Default, RenderTextureReadWrite readWrite = RenderTextureReadWrite.Default)
        {
            var desc = new RenderTextureDescriptor(
                Mathf.Max(1, width),
                Mathf.Max(1, height),
                colorFormat != RenderTextureFormat.Default ? colorFormat : sourceFormat,
                depthBufferBits
            );
            desc.sRGB = readWrite != RenderTextureReadWrite.Linear && (readWrite == RenderTextureReadWrite.sRGB || QualitySettings.activeColorSpace == ColorSpace.Linear);
            desc.msaaSamples = 1;
            return desc;
        }

        public void GetScreenSpaceTemporaryRT(CommandBuffer cmd, int nameID,
            int depthBufferBits = 0, RenderTextureFormat colorFormat = RenderTextureFormat.Default,
            RenderTextureReadWrite readWrite = RenderTextureReadWrite.Default,
            FilterMode filter = FilterMode.Bilinear, int widthOverride = 0, int heightOverride = 0)
        {
            var desc = GetDescriptor(depthBufferBits, colorFormat, readWrite);
            if (widthOverride > 0) desc.width = widthOverride;
            if (heightOverride > 0) desc.height = heightOverride;
            cmd.GetTemporaryRT(nameID, desc, filter);
        }

        public RenderTexture GetScreenSpaceTemporaryRT(
            int depthBufferBits = 0, RenderTextureFormat colorFormat = RenderTextureFormat.Default,
            RenderTextureReadWrite readWrite = RenderTextureReadWrite.Default,
            int widthOverride = 0, int heightOverride = 0)
        {
            var desc = GetDescriptor(depthBufferBits, colorFormat, readWrite);
            if (widthOverride > 0) desc.width = widthOverride;
            if (heightOverride > 0) desc.height = heightOverride;
            return RenderTexture.GetTemporary(desc);
        }

        public void UpdateSinglePassStereoState(bool isTAAEnabled, bool isAOEnabled, bool isSSREnabled)
        {
            stereoActive = false;
            numberOfEyes = 1;
            stereoRenderingMode = StereoRenderingMode.MultiPass;
        }
    }
}
