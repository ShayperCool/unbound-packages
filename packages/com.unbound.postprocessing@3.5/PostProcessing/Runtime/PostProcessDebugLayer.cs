using System;
using System.Collections.Generic;

namespace UnityEngine.Rendering.PostProcessing
{
    public enum DebugOverlay
    {
        None = 0,
        Depth = 1,
        Normals = 2,
        MotionVectors = 3,
        NANTracker = 4,
        ColorBlindnessSimulation = 5,
        _ = 6,
        AmbientOcclusion = 7,
        BloomBuffer = 8,
        BloomThreshold = 9,
        DepthOfField = 10
    }

    public enum ColorBlindnessType
    {
        Deuteranopia = 0,
        Protanopia = 1,
        Tritanopia = 2
    }

    [Serializable]
    public sealed class PostProcessDebugLayer
    {
        [Serializable]
        public class OverlaySettings
        {
            public bool linearDepth = false;

            [Range(0f, 16f)]
            public float motionColorIntensity = 4f;

            [Range(4, 128)]
            public int motionGridSize = 64;

            public ColorBlindnessType colorBlindnessType = ColorBlindnessType.Deuteranopia;

            [Range(0f, 1f)]
            public float colorBlindnessStrength = 1f;
        }

        public LightMeterMonitor lightMeter = new LightMeterMonitor();
        public HistogramMonitor histogram = new HistogramMonitor();
        public WaveformMonitor waveform = new WaveformMonitor();
        public VectorscopeMonitor vectorscope = new VectorscopeMonitor();

        Dictionary<MonitorType, Monitor> m_Monitors;

        int frameWidth;
        int frameHeight;

        public RenderTexture debugOverlayTarget { get; private set; }
        public bool debugOverlayActive { get; private set; }
        public DebugOverlay debugOverlay { get; private set; }
        public OverlaySettings overlaySettings = new OverlaySettings();

        internal void OnEnable()
        {
            RuntimeUtilities.CreateIfNull(ref lightMeter);
            RuntimeUtilities.CreateIfNull(ref histogram);
            RuntimeUtilities.CreateIfNull(ref waveform);
            RuntimeUtilities.CreateIfNull(ref vectorscope);
            RuntimeUtilities.CreateIfNull(ref overlaySettings);

            m_Monitors = new Dictionary<MonitorType, Monitor>
            {
                { MonitorType.LightMeter, lightMeter },
                { MonitorType.Histogram, histogram },
                { MonitorType.Waveform, waveform },
                { MonitorType.Vectorscope, vectorscope }
            };

            lightMeter.OnEnable();
            histogram.OnEnable();
            waveform.OnEnable();
            vectorscope.OnEnable();
        }

        internal void OnDisable()
        {
            lightMeter?.OnDisable();
            histogram?.OnDisable();
            waveform?.OnDisable();
            vectorscope?.OnDisable();
            DestroyDebugOverlayTarget();
        }

        void DestroyDebugOverlayTarget()
        {
            RuntimeUtilities.Destroy(debugOverlayTarget);
            debugOverlayTarget = null;
        }

        public void RequestMonitorPass(MonitorType monitor)
        {
            if (m_Monitors == null)
                OnEnable();
            if (m_Monitors.TryGetValue(monitor, out var m))
                m.requested = true;
        }

        public void RequestDebugOverlay(DebugOverlay mode)
        {
            debugOverlay = mode;
        }

        internal void SetFrameSize(int width, int height)
        {
            frameWidth = Mathf.Max(1, width);
            frameHeight = Mathf.Max(1, height);
            debugOverlayActive = false;
        }

        public void PushDebugOverlay(CommandBuffer cmd, RenderTargetIdentifier source, PropertySheet sheet, int pass)
        {
            if (debugOverlayTarget == null || !debugOverlayTarget.IsCreated() || debugOverlayTarget.width != frameWidth || debugOverlayTarget.height != frameHeight)
            {
                RuntimeUtilities.Destroy(debugOverlayTarget);
                debugOverlayTarget = new RenderTexture(frameWidth, frameHeight, 0, RenderTextureFormat.ARGB32)
                {
                    name = "Debug Overlay Target",
                    anisoLevel = 1,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                debugOverlayTarget.Create();
            }

            cmd.BlitFullscreenTriangle(source, debugOverlayTarget, sheet, pass);
            debugOverlayActive = true;
        }

        internal DepthTextureMode GetCameraFlags()
        {
            if (debugOverlay == DebugOverlay.Depth)
                return DepthTextureMode.Depth;
            if (debugOverlay == DebugOverlay.Normals)
                return DepthTextureMode.DepthNormals;
            if (debugOverlay == DebugOverlay.MotionVectors)
                return DepthTextureMode.MotionVectors | DepthTextureMode.Depth;
            return DepthTextureMode.None;
        }

        internal bool HasActiveMonitors(PostProcessRenderContext context)
        {
            if (m_Monitors == null)
                return false;
            return lightMeter.IsRequestedAndSupported(context)
                || histogram.IsRequestedAndSupported(context)
                || waveform.IsRequestedAndSupported(context)
                || vectorscope.IsRequestedAndSupported(context);
        }

        internal void RenderMonitors(PostProcessRenderContext context)
        {
            if (m_Monitors == null)
                return;

            bool anyActive = false;
            bool needsHalfRes = false;

            if (lightMeter.IsRequestedAndSupported(context)) { anyActive = true; needsHalfRes |= lightMeter.NeedsHalfRes(); }
            if (histogram.IsRequestedAndSupported(context)) { anyActive = true; needsHalfRes |= histogram.NeedsHalfRes(); }
            if (waveform.IsRequestedAndSupported(context)) { anyActive = true; needsHalfRes |= waveform.NeedsHalfRes(); }
            if (vectorscope.IsRequestedAndSupported(context)) { anyActive = true; needsHalfRes |= vectorscope.NeedsHalfRes(); }

            if (!anyActive)
                return;

            var cmd = context.command;
            cmd.BeginSample("Monitors");

            if (needsHalfRes)
            {
                cmd.GetTemporaryRT(ShaderIDs.HalfResFinalCopy, Mathf.Max(1, context.width / 2), Mathf.Max(1, context.height / 2), 0, FilterMode.Bilinear, context.sourceFormat);
                cmd.BlitFullscreenTriangle(context.destination, ShaderIDs.HalfResFinalCopy);
            }

            if (lightMeter.IsRequestedAndSupported(context)) lightMeter.Render(context);
            if (histogram.IsRequestedAndSupported(context)) histogram.Render(context);
            if (waveform.IsRequestedAndSupported(context)) waveform.Render(context);
            if (vectorscope.IsRequestedAndSupported(context)) vectorscope.Render(context);

            if (needsHalfRes)
                cmd.ReleaseTemporaryRT(ShaderIDs.HalfResFinalCopy);

            cmd.EndSample("Monitors");
        }

        internal void RenderSpecialOverlays(PostProcessRenderContext context)
        {
            if (debugOverlay == DebugOverlay.None || context.resources == null || context.resources.shaders == null || context.resources.shaders.debugOverlays == null)
                return;

            var sheet = context.propertySheets.Get(context.resources.shaders.debugOverlays);
            sheet.ClearKeywords();

            if (debugOverlay == DebugOverlay.Depth)
            {
                sheet.properties.SetVector(ShaderIDs.Params, new Vector4(overlaySettings.linearDepth ? 1f : 0f, 0f, 0f, 0f));
                PushDebugOverlay(context.command, BuiltinRenderTextureType.None, sheet, 0);
            }
            else if (debugOverlay == DebugOverlay.Normals)
            {
                if (context.camera.actualRenderingPath == RenderingPath.DeferredShading)
                    sheet.EnableKeyword("SOURCE_GBUFFER");
                PushDebugOverlay(context.command, BuiltinRenderTextureType.None, sheet, 1);
            }
            else if (debugOverlay == DebugOverlay.MotionVectors)
            {
                sheet.properties.SetVector(ShaderIDs.Params, new Vector4(overlaySettings.motionColorIntensity, overlaySettings.motionGridSize, 0f, 0f));
                PushDebugOverlay(context.command, context.source, sheet, 2);
            }
            else if (debugOverlay == DebugOverlay.NANTracker)
            {
                PushDebugOverlay(context.command, context.source, sheet, 3);
            }
            else if (debugOverlay == DebugOverlay.ColorBlindnessSimulation)
            {
                sheet.properties.SetVector(ShaderIDs.Params, new Vector4(overlaySettings.colorBlindnessStrength, 0f, 0f, 0f));
                PushDebugOverlay(context.command, context.source, sheet, 4 + (int)overlaySettings.colorBlindnessType);
            }
        }

        internal void EndFrame()
        {
            if (lightMeter != null) lightMeter.requested = false;
            if (histogram != null) histogram.requested = false;
            if (waveform != null) waveform.requested = false;
            if (vectorscope != null) vectorscope.requested = false;

            if (!debugOverlayActive)
                DestroyDebugOverlayTarget();

            debugOverlay = DebugOverlay.None;
        }
    }
}
