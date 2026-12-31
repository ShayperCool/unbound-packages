using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering.Universal
{
    public abstract partial class ScriptableRenderer : IDisposable
    {
        protected static readonly RTHandle k_CameraTarget = ScriptableRenderPass.k_CameraTarget;

        private readonly List<ScriptableRenderPass> m_ActiveRenderPassQueue = new List<ScriptableRenderPass>(16);
        private readonly List<ScriptableRendererFeature> m_RendererFeatures = new List<ScriptableRendererFeature>(8);
        private RTHandle m_CameraColorTargetHandle;
        private RTHandle m_CameraDepthTargetHandle;
        private RenderTargetIdentifier m_CameraColorTarget = BuiltinRenderTextureType.CameraTarget;
        private RenderTargetIdentifier m_CameraDepthTarget = BuiltinRenderTextureType.CameraTarget;
        private bool m_Disposed;
        private RenderTexture m_IntermediateColorRT;
        private int m_IntermediateWidth;
        private int m_IntermediateHeight;
        private GraphicsFormat m_IntermediateFormat;
        private UniversalPostProcessExecutor m_PostProcess;

        protected List<ScriptableRenderPass> activeRenderPassQueue => m_ActiveRenderPassQueue;
        protected List<ScriptableRendererFeature> rendererFeatures => m_RendererFeatures;
        public RenderTargetIdentifier cameraColorTarget => m_CameraColorTarget;
        public RTHandle cameraColorTargetHandle => m_CameraColorTargetHandle;
        public RenderTargetIdentifier cameraDepth => m_CameraDepthTarget;
        public RenderTargetIdentifier cameraDepthTarget => m_CameraDepthTarget;
        public RTHandle cameraDepthTargetHandle => m_CameraDepthTargetHandle;
        protected ProfilingSampler profilingExecute { get; set; }
        public RenderingFeatures supportedRenderingFeatures { get; set; } = new RenderingFeatures();
        public virtual bool supportsGPUOcclusion => false;
        public GraphicsDeviceType[] unsupportedGraphicsDeviceTypes { get; set; } = Array.Empty<GraphicsDeviceType>();

        public ScriptableRenderer(ScriptableRendererData data)
        {
            if (data != null && data.rendererFeatures != null)
            {
                var src = data.rendererFeatures;
                for (int i = 0; i < src.Count; i++)
                {
                    var f = src[i];
                    if (f == null) continue;
                    f.Create();
                    m_RendererFeatures.Add(f);
                }
            }
        }

        public void ConfigureCameraTarget(RTHandle colorTarget, RTHandle depthTarget)
        {
            m_CameraColorTargetHandle = colorTarget;
            m_CameraDepthTargetHandle = depthTarget;
            m_CameraColorTarget = colorTarget != null ? colorTarget.nameID : BuiltinRenderTextureType.CameraTarget;
            m_CameraDepthTarget = depthTarget != null ? depthTarget.nameID : BuiltinRenderTextureType.CameraTarget;
        }

        public void ConfigureCameraTarget(RenderTargetIdentifier colorTarget, RenderTargetIdentifier depthTarget)
        {
            m_CameraColorTarget = colorTarget;
            m_CameraDepthTarget = depthTarget;
        }

        public void EnqueuePass(ScriptableRenderPass pass)
        {
            if (pass != null)
                m_ActiveRenderPassQueue.Add(pass);
        }

        internal RenderTargetIdentifier CurrentColorTarget => m_CameraColorTarget;
        internal RenderTargetIdentifier CurrentDepthTarget => m_CameraDepthTarget;

        internal bool AnyQueuedPassRequires(ScriptableRenderPassInput flag)
        {
            for (int i = 0; i < m_ActiveRenderPassQueue.Count; i++)
            {
                if ((m_ActiveRenderPassQueue[i].input & flag) != 0)
                    return true;
            }
            return false;
        }

        internal void ClearPasses()
        {
            m_ActiveRenderPassQueue.Clear();
        }

        internal void AddRenderPasses(ref RenderingData renderingData)
        {
            for (int i = 0; i < m_RendererFeatures.Count; i++)
            {
                var feature = m_RendererFeatures[i];
                if (feature == null || !feature.isActive)
                    continue;
                feature.AddRenderPasses(this, ref renderingData);
            }
        }

        internal void SortPassesStable()
        {
            // In-place insertion sort: strictly stable and 0 B GC alloc
            int count = m_ActiveRenderPassQueue.Count;
            for (int i = 1; i < count; i++)
            {
                var key = m_ActiveRenderPassQueue[i];
                int keyEvt = (int)key.renderPassEvent;
                int j = i - 1;
                while (j >= 0 && (int)m_ActiveRenderPassQueue[j].renderPassEvent > keyEvt)
                {
                    m_ActiveRenderPassQueue[j + 1] = m_ActiveRenderPassQueue[j];
                    j--;
                }
                m_ActiveRenderPassQueue[j + 1] = key;
            }
        }

        internal void ExecuteQueuedPassesInRange(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            RenderGraph renderGraph,
            ContextContainer frameData,
            ref RenderingData renderingData,
            int minEventInclusive,
            int maxEventExclusive,
            bool useRenderGraph)
        {
            int count = m_ActiveRenderPassQueue.Count;
            if (count == 0) return;

            bool anyInRange = false;
            for (int i = 0; i < count; i++)
            {
                int evt = (int)m_ActiveRenderPassQueue[i].renderPassEvent;
                if (evt >= minEventInclusive && evt < maxEventExclusive)
                {
                    anyInRange = true;
                    break;
                }
            }
            if (!anyInRange) return;

            if (useRenderGraph && renderGraph != null)
            {
                var rgParams = new RenderGraphParameters
                {
                    executionName = "URP_CustomPasses",
                    commandBuffer = cmd,
                    scriptableRenderContext = context,
                    currentFrameIndex = Time.frameCount,
                };
                renderGraph.BeginRecording(in rgParams);
                if (frameData != null && frameData.Contains<UniversalResourceData>())
                {
                    var resData = frameData.Get<UniversalResourceData>();
                    var backColor = renderGraph.ImportBackbuffer(m_CameraColorTarget);
                    var backDepth = renderGraph.ImportBackbuffer(m_CameraDepthTarget);
                    resData.m_BackBufferColor = backColor;
                    resData.m_BackBufferDepth = backDepth;
                    resData.m_ActiveColorTexture = backColor;
                    resData.m_ActiveDepthTexture = backDepth;
                    resData.cameraColor = backColor;
                    resData.cameraDepth = backDepth;
                }
                for (int i = 0; i < count; i++)
                {
                    var pass = m_ActiveRenderPassQueue[i];
                    int evt = (int)pass.renderPassEvent;
                    if (evt >= minEventInclusive && evt < maxEventExclusive)
                        pass.RecordRenderGraph(renderGraph, frameData);
                }
                renderGraph.EndRecordingAndExecute();
                if (cmd != null)
                {
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    var pass = m_ActiveRenderPassQueue[i];
                    int evt = (int)pass.renderPassEvent;
                    if (evt >= minEventInclusive && evt < maxEventExclusive)
                    {
                        pass.OnCameraSetup(cmd, ref renderingData);
                        pass.Configure(cmd, renderingData.cameraData.cameraTargetDescriptor);
                        context.ExecuteCommandBuffer(cmd);
                        cmd.Clear();
                        pass.Execute(context, ref renderingData);
                        pass.OnCameraCleanup(cmd);
                        context.ExecuteCommandBuffer(cmd);
                        cmd.Clear();
                    }
                }
            }
        }

        public void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            SortPassesStable();
            var cmd = CommandBufferPool.Get("ScriptableRenderer.Execute");
            try
            {
                for (int i = 0; i < m_ActiveRenderPassQueue.Count; i++)
                {
                    var pass = m_ActiveRenderPassQueue[i];
                    pass.OnCameraSetup(cmd, ref renderingData);
                    pass.Configure(cmd, renderingData.cameraData.cameraTargetDescriptor);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                    pass.Execute(context, ref renderingData);
                    pass.OnCameraCleanup(cmd);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }
            }
            finally
            {
                CommandBufferPool.Release(cmd);
                m_ActiveRenderPassQueue.Clear();
            }
        }

        internal virtual bool requiresHdrIntermediate => false;

        internal virtual bool NeedsSampledColor(bool screenTarget)
        {
            if (AnyQueuedPassRequires(ScriptableRenderPassInput.Color))
                return true;
            for (int i = 0; i < m_RendererFeatures.Count; ++i)
            {
                if (m_RendererFeatures[i] is FullScreenPassRendererFeature f && f.isActive &&
                    f.passMaterial != null && (f.fetchColorBuffer || (f.requirements & ScriptableRenderPassInput.Color) != 0))
                    return true;
            }
            return false;
        }

        internal void BindCameraTarget(CommandBuffer cmd)
        {
            if (m_CameraDepthTarget == m_CameraColorTarget)
                cmd.SetRenderTarget(m_CameraColorTarget);
            else
                cmd.SetRenderTarget(m_CameraColorTarget, m_CameraDepthTarget);
        }

        internal RenderTexture EnsureIntermediateTarget(RenderTextureDescriptor descriptor, bool separateDepth)
        {
            int width = descriptor.width;
            int height = descriptor.height;
            GraphicsFormat fmt = descriptor.graphicsFormat;
            if (m_IntermediateColorRT != null && m_IntermediateWidth == width && m_IntermediateHeight == height && m_IntermediateFormat == fmt
                && (m_IntermediateColorRT.depth == 0) == separateDepth && m_IntermediateColorRT.IsCreated())
                return m_IntermediateColorRT;

            if (m_IntermediateColorRT != null)
            {
                m_IntermediateColorRT.Release();
                CoreUtils.Destroy(m_IntermediateColorRT);
            }
            // A RenderGraph color import must have exactly one aspect.
            descriptor.depthBufferBits = separateDepth ? 0 : 24;
            m_IntermediateColorRT = new RenderTexture(descriptor)
            {
                name = "_URPCameraColorIntermediate",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_IntermediateColorRT.Create();
            m_IntermediateWidth = width;
            m_IntermediateHeight = height;
            m_IntermediateFormat = fmt;
            return m_IntermediateColorRT;
        }

        private static readonly int s_WorldToCameraId = Shader.PropertyToID("unity_WorldToCamera");
        private static readonly int s_CameraToWorldId = Shader.PropertyToID("unity_CameraToWorld");
        private static readonly int s_MatrixInvVId = Shader.PropertyToID("unity_MatrixInvV");
        private static readonly int s_MatrixInvPId = Shader.PropertyToID("unity_MatrixInvP");
        private static readonly int s_MatrixInvVPId = Shader.PropertyToID("unity_MatrixInvVP");
        private static readonly int s_TimeId = Shader.PropertyToID("_Time");
        private static readonly int s_SinTimeId = Shader.PropertyToID("_SinTime");
        private static readonly int s_CosTimeId = Shader.PropertyToID("_CosTime");
        private static readonly int s_UnityDeltaTimeId = Shader.PropertyToID("unity_DeltaTime");
        private static readonly int s_TimeParametersId = Shader.PropertyToID("_TimeParameters");
        private static readonly int s_LastTimeParametersId = Shader.PropertyToID("_LastTimeParameters");

        internal static void SetShaderTimeValues(CommandBuffer cmd, float time, float deltaTime, float smoothDeltaTime)
        {
            if (cmd == null) return;
            float timeEights = time / 8f;
            float timeFourth = time / 4f;
            float timeHalf = time / 2f;

            float invDt = deltaTime > 1e-6f ? (1f / deltaTime) : 0f;
            float invSmoothDt = smoothDeltaTime > 1e-6f ? (1f / smoothDeltaTime) : 0f;
            float lastTime = time - deltaTime;

            cmd.SetGlobalVector(s_TimeId, new Vector4(time / 20f, time, time * 2f, time * 3f));
            cmd.SetGlobalVector(s_SinTimeId, new Vector4(Mathf.Sin(timeEights), Mathf.Sin(timeFourth), Mathf.Sin(timeHalf), Mathf.Sin(time)));
            cmd.SetGlobalVector(s_CosTimeId, new Vector4(Mathf.Cos(timeEights), Mathf.Cos(timeFourth), Mathf.Cos(timeHalf), Mathf.Cos(time)));
            cmd.SetGlobalVector(s_UnityDeltaTimeId, new Vector4(deltaTime, invDt, smoothDeltaTime, invSmoothDt));
            cmd.SetGlobalVector(s_TimeParametersId, new Vector4(time, Mathf.Sin(time), Mathf.Cos(time), 0f));
            cmd.SetGlobalVector(s_LastTimeParametersId, new Vector4(lastTime, Mathf.Sin(lastTime), Mathf.Cos(lastTime), 0f));
        }

        internal static void SetCurrentShaderTimeValues(CommandBuffer cmd)
        {
            float t = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
            SetShaderTimeValues(cmd, t, Time.deltaTime, Time.smoothDeltaTime);
        }

        internal Material UberPostMaterialForDiagnostics => m_PostProcess?.UberPostMaterialForDiagnostics;
        internal Material BloomMaterialForDiagnostics => m_PostProcess?.BloomMaterialForDiagnostics;
        internal Material PaniniMaterialForDiagnostics => m_PostProcess?.PaniniMaterialForDiagnostics;
        internal virtual PostProcessData PostProcessResources => null;

        internal void ExecutePostProcessing(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            RenderTexture intermediateRT,
            RenderTargetIdentifier finalTarget,
            int scaledWidth,
            int scaledHeight,
            int targetWidth,
            int targetHeight,
            VolumeStack stack,
            bool useHdr,
            ColorGradingMode gradingMode = ColorGradingMode.HighDynamicRange,
            int lutSize = 32,
            bool dithering = false,
            bool useFastSrgb = false,
            AntialiasingMode antialiasing = AntialiasingMode.None,
            UpscalingFilterSelection upscalingFilter = UpscalingFilterSelection.Auto,
            bool preserveAlpha = false,
            float fieldOfView = 60f,
            bool isSceneView = false)
        {
            if (m_PostProcess == null)
                m_PostProcess = new UniversalPostProcessExecutor();
            m_PostProcess.Execute(
                cmd, intermediateRT, finalTarget, stack,
                scaledWidth, scaledHeight, targetWidth, targetHeight,
                useHdr, gradingMode, lutSize, dithering, useFastSrgb, antialiasing, upscalingFilter, preserveAlpha,
                fieldOfView, isSceneView, PostProcessResources);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        internal virtual void PrepareCameraBeforeCull(Camera camera) { }

        internal virtual void RenderCameraInternal(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            RenderGraph renderGraph,
            ContextContainer frameData,
            Camera camera,
            UniversalAdditionalCameraData camData,
            UniversalRenderPipelineAsset asset,
            ref CullingResults cullResults,
            RenderTargetIdentifier colorTarget,
            bool isOverlay,
            bool useIntermediate,
            bool useRenderGraph,
            bool deferPostPasses)
        {
            // Default fallback for custom subclasses
            var renderingData = default(RenderingData);
            Setup(context, ref renderingData);
            Execute(context, ref renderingData);
        }

        private static readonly ShaderTagId s_DefaultOverlayForwardTag = new ShaderTagId("UniversalForward");
        private static readonly ShaderTagId s_DefaultOverlayForwardOnlyTag = new ShaderTagId("UniversalForwardOnly");
        private static readonly ShaderTagId s_DefaultOverlayUnlitTag = new ShaderTagId("SRPDefaultUnlit");

        internal virtual void RenderOverlaySameRenderer(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            ContextContainer overlayFrameData,
            Camera baseCam,
            Camera overlayCam,
            UniversalAdditionalCameraData overlayData,
            UniversalRenderPipelineAsset asset,
            ref CullingResults overlayCull,
            RenderTargetIdentifier colorTarget,
            bool useIntermediate,
            int scaledW,
            int scaledH)
        {
            Rect viewport = UniversalRenderPipeline.SetupOverlayCameraPropertiesAndGlobals(
                context, cmd, baseCam, overlayCam, useIntermediate, scaledW, scaledH);
            BindCameraTarget(cmd);
            cmd.SetViewport(viewport);
            if (overlayData == null || overlayData.clearDepth)
                cmd.ClearRenderTarget(true, false, Color.clear);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            var opSort = new SortingSettings(overlayCam) { criteria = SortingCriteria.CommonOpaque };
            var overlayPerObj = UniversalRenderer.GetPerObjectLightFlags(0, false, asset != null && asset.reflectionProbeBlending);
            var opDraw = new DrawingSettings(s_DefaultOverlayForwardTag, opSort)
            {
                enableDynamicBatching = asset != null && asset.supportsDynamicBatching,
                enableInstancing = true,
                perObjectData = overlayPerObj,
            };
            opDraw.SetShaderPassName(1, s_DefaultOverlayForwardOnlyTag);
            opDraw.SetShaderPassName(2, s_DefaultOverlayUnlitTag);
            var opFilter = new FilteringSettings(RenderQueueRange.opaque, overlayCam.cullingMask);
            context.DrawRenderers(overlayCull, ref opDraw, ref opFilter);

            var trSort = new SortingSettings(overlayCam) { criteria = SortingCriteria.CommonTransparent };
            var trDraw = new DrawingSettings(s_DefaultOverlayForwardTag, trSort)
            {
                enableDynamicBatching = asset != null && asset.supportsDynamicBatching,
                enableInstancing = true,
                perObjectData = overlayPerObj,
            };
            trDraw.SetShaderPassName(1, s_DefaultOverlayForwardOnlyTag);
            trDraw.SetShaderPassName(2, s_DefaultOverlayUnlitTag);
            var trFilter = new FilteringSettings(RenderQueueRange.transparent, overlayCam.cullingMask);
            context.DrawRenderers(overlayCull, ref trDraw, ref trFilter);
        }

        protected void SetupRenderPasses(in RenderingData renderingData)
        {
            for (int i = 0; i < m_RendererFeatures.Count; i++)
            {
                var feature = m_RendererFeatures[i];
                if (feature != null && feature.isActive)
                    feature.SetupRenderPasses(this, in renderingData);
            }
        }

        public abstract void Setup(ScriptableRenderContext context, ref RenderingData renderingData);
        public virtual void SetupLights(ScriptableRenderContext context, ref RenderingData renderingData) { }
        public virtual void SetupCullingParameters(ref ScriptableCullingParameters cullingParameters, ref CameraData cameraData) { }
        public virtual void FinishRendering(CommandBuffer cmd) { }
        public virtual void OnBeginRenderGraphFrame() { }
        public virtual void OnEndRenderGraphFrame() { }
        public virtual int SupportedCameraStackingTypes() => (1 << (int)CameraRenderType.Base) | (1 << (int)CameraRenderType.Overlay);
        public bool SupportsCameraStackingType(CameraRenderType cameraRenderType) => (SupportedCameraStackingTypes() & (1 << (int)cameraRenderType)) != 0;
        protected internal virtual bool SupportsCameraNormals() => false;
        protected internal virtual bool SupportsCameraOpaque() => false;
        protected internal virtual bool SupportsMotionVectors() => false;

        protected static ClearFlag GetCameraClearFlag(ref CameraData cameraData)
        {
            var cam = cameraData.camera;
            if (cam == null) return ClearFlag.All;
            if (cameraData.renderType == CameraRenderType.Overlay)
                return cameraData.clearDepth ? ClearFlag.Depth : ClearFlag.None;
            if (cam.clearFlags == CameraClearFlags.Nothing) return ClearFlag.None;
            if (cam.clearFlags == CameraClearFlags.Depth) return ClearFlag.Depth;
            return ClearFlag.All;
        }

        protected static ClearFlag GetCameraClearFlag(UniversalCameraData cameraData)
        {
            var cam = cameraData?.camera;
            if (cam == null) return ClearFlag.All;
            if (cameraData.renderType == CameraRenderType.Overlay)
                return cameraData.clearDepth ? ClearFlag.Depth : ClearFlag.None;
            if (cam.clearFlags == CameraClearFlags.Nothing) return ClearFlag.None;
            if (cam.clearFlags == CameraClearFlags.Depth) return ClearFlag.Depth;
            return ClearFlag.All;
        }

        private static void UploadWorldCameraMatrices(CommandBuffer cmd, Matrix4x4 view)
        {
            // SPEC_PROTOCOLS_ADDENDUM.md §5.3: unity_WorldToCamera flips Z (+Z forward) relative to right-handed unity_MatrixV
            Matrix4x4 worldToCam = view;
            worldToCam.m20 = -worldToCam.m20;
            worldToCam.m21 = -worldToCam.m21;
            worldToCam.m22 = -worldToCam.m22;
            worldToCam.m23 = -worldToCam.m23;
            cmd.SetGlobalMatrix(s_WorldToCameraId, worldToCam);
            cmd.SetGlobalMatrix(s_CameraToWorldId, worldToCam.inverse);
        }

        private static void UploadCameraInverseMatrices(CommandBuffer cmd, Matrix4x4 view, Matrix4x4 proj, bool renderIntoTexture)
        {
            Matrix4x4 gpuProj = GL.GetGPUProjectionMatrix(proj, renderIntoTexture);
            Matrix4x4 invView = Matrix4x4.Inverse(view);
            Matrix4x4 invProj = Matrix4x4.Inverse(gpuProj);
            Matrix4x4 invVP = invView * invProj;
            cmd.SetGlobalMatrix(s_MatrixInvVId, invView);
            cmd.SetGlobalMatrix(s_MatrixInvPId, invProj);
            cmd.SetGlobalMatrix(s_MatrixInvVPId, invVP);
        }

        public static void SetCameraMatrices(CommandBuffer cmd, ref CameraData cameraData, bool setInverseMatrices)
        {
            if (cmd == null || cameraData.camera == null) return;
            var cam = cameraData.camera;
            var view = cam.worldToCameraMatrix;
            var proj = cam.projectionMatrix;
            cmd.SetViewProjectionMatrices(view, proj);
            UploadWorldCameraMatrices(cmd, view);
            if (setInverseMatrices)
                UploadCameraInverseMatrices(cmd, view, proj, cameraData.IsCameraProjectionMatrixFlipped());
        }

        public static void SetCameraMatrices(CommandBuffer cmd, UniversalCameraData cameraData, bool setInverseMatrices)
        {
            if (cmd == null || cameraData?.camera == null) return;
            var cam = cameraData.camera;
            var view = cam.worldToCameraMatrix;
            var proj = cam.projectionMatrix;
            cmd.SetViewProjectionMatrices(view, proj);
            UploadWorldCameraMatrices(cmd, view);
            if (setInverseMatrices)
                UploadCameraInverseMatrices(cmd, view, proj, cameraData.IsCameraProjectionMatrixFlipped());
        }

        public void Dispose()
        {
            if (m_Disposed) return;
            m_Disposed = true;
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                for (int i = 0; i < m_RendererFeatures.Count; i++)
                {
                    if (m_RendererFeatures[i] != null)
                        m_RendererFeatures[i].Dispose();
                }
                m_RendererFeatures.Clear();
                m_ActiveRenderPassQueue.Clear();
                if (m_IntermediateColorRT != null) { m_IntermediateColorRT.Release(); CoreUtils.Destroy(m_IntermediateColorRT); m_IntermediateColorRT = null; }
                if (m_PostProcess != null) { m_PostProcess.Dispose(); m_PostProcess = null; }
            }
        }

        public partial class RenderingFeatures
        {
            public bool cameraStacking { get; set; } = true;
            public bool msaa { get; set; } = true;
            public RenderingFeatures() { }
        }
    }
}
