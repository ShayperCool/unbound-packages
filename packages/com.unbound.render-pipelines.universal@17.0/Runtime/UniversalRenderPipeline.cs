using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering.Universal
{
    public sealed partial class UniversalRenderPipeline : RenderPipeline
    {
        public const string k_ShaderTagName = "UniversalPipeline";
        public static float minRenderScale => 0.1f;
        public static float maxRenderScale => 2.0f;
        public static int maxNumIterationsEnclosingSphere => 1000;
        public static int maxPerObjectLights => 8;
        public static int maxVisibleAdditionalLights => 256;
        public static float maxShadowBias => 10.0f;

        public static UniversalRenderPipelineAsset asset => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        public override RenderPipelineGlobalSettings defaultSettings => UniversalRenderPipelineGlobalSettings.Current;

        private readonly UniversalRenderPipelineAsset m_PipelineAsset;
        private readonly List<Camera> m_SortedCameras = new List<Camera>(8);
        private readonly List<Camera> m_SingleCameraList = new List<Camera>(1);
        private readonly ContextContainer m_FrameData = new ContextContainer();
        private readonly ContextContainer m_OverlayFrameData = new ContextContainer();
        private RenderGraph m_RenderGraph;
        private CommandBuffer m_SharedCmd;
        private bool m_InitializedProbeVolume;

        public UniversalRenderPipeline(UniversalRenderPipelineAsset asset)
        {
            m_PipelineAsset = asset;
            GraphicsSettings.lightsUseLinearIntensity = QualitySettings.activeColorSpace == ColorSpace.Linear;
            GraphicsSettings.lightsUseColorTemperature = true;
            Shader.globalRenderPipeline = k_ShaderTagName;
            GraphicsSettings.useScriptableRenderPipelineBatching = asset != null && asset.useSRPBatcher;
            var globalSettings = UniversalRenderPipelineGlobalSettings.Current;
            var globalProfile = globalSettings != null ? globalSettings.GetDefaultVolumeProfile() : null;
            var qualityProfile = asset != null ? asset.volumeProfile : null;
            if (!VolumeManager.instance.isInitialized)
            {
                VolumeManager.instance.Initialize(globalProfile ?? qualityProfile, qualityProfile);
            }
            else
            {
                if (globalProfile != null)
                    VolumeManager.instance.SetGlobalDefaultProfile(globalProfile);
                VolumeManager.instance.SetQualityDefaultProfile(qualityProfile);
            }
            if (asset != null && asset.lightProbeSystem == LightProbeSystem.ProbeVolumes && SystemInfo.supportsComputeShaders && !ProbeReferenceVolume.instance.isInitialized)
            {
                var memBudget = asset.probeVolumeMemoryBudget != 0
                    ? asset.probeVolumeMemoryBudget
                    : ProbeVolumeTextureMemoryBudget.MemoryBudgetMedium;
                var blendBudget = asset.probeVolumeBlendingMemoryBudget != 0
                    ? asset.probeVolumeBlendingMemoryBudget
                    : ProbeVolumeBlendingTextureMemoryBudget.MemoryBudgetMedium;
                var shBands = asset.probeVolumeSHBands != 0
                    ? asset.probeVolumeSHBands
                    : ProbeVolumeSHBands.SphericalHarmonicsL1;
                var pvParams = new ProbeVolumeSystemParameters
                {
                    memoryBudget = memBudget,
                    blendingMemoryBudget = blendBudget,
                    shBands = shBands,
                    supportGPUStreaming = asset.supportProbeVolumeGPUStreaming,
                    supportDiskStreaming = asset.supportProbeVolumeDiskStreaming,
                    supportScenarioBlending = asset.supportProbeVolumeScenarios && asset.supportProbeVolumeScenarioBlending,
                };
                try
                {
                    ProbeReferenceVolume.instance.Initialize(in pvParams);
                    m_InitializedProbeVolume = ProbeReferenceVolume.instance.isInitialized;
                }
                catch (Exception)
                {
                    m_InitializedProbeVolume = false;
                }
            }
            m_RenderGraph = new RenderGraph("URPRenderGraph");
            m_SharedCmd = new CommandBuffer { name = "URPFrame" };
        }

        public override string ToString() => m_PipelineAsset != null ? m_PipelineAsset.ToString() : nameof(UniversalRenderPipeline);

        public static bool IsGameCamera(Camera camera)
        {
            if (camera == null) return false;
            return camera.cameraType == CameraType.Game || camera.cameraType == CameraType.VR;
        }

        public static void GetLightAttenuationAndSpotDirection(
            LightType lightType,
            float lightRange,
            Matrix4x4 lightLocalToWorldMatrix,
            float spotAngle,
            float? innerSpotAngle,
            out Vector4 lightAttenuation,
            out Vector4 lightSpotDir)
        {
            lightAttenuation = new Vector4(0f, 1f, 0f, 1f);
            lightSpotDir = new Vector4(0f, 0f, 1f, 0f);
            if (lightType != LightType.Directional)
            {
                float lightRangeSqr = lightRange * lightRange;
                float fadeStartDistanceSqr = 0.8f * 0.8f * lightRangeSqr;
                float fadeRangeSqr = fadeStartDistanceSqr - lightRangeSqr;
                float oneOverFadeRangeSqr = 1f / (fadeRangeSqr != 0f ? fadeRangeSqr : -1f);
                float lightRangeSqrOverFadeRangeSqr = -lightRangeSqr / (fadeRangeSqr != 0f ? fadeRangeSqr : -1f);
                float oneOverLightRangeSqr = 1f / Mathf.Max(0.0001f, lightRangeSqr);
                lightAttenuation.x = oneOverLightRangeSqr;
                lightAttenuation.y = lightRangeSqrOverFadeRangeSqr;
            }
            if (lightType == LightType.Spot)
            {
                Vector4 dir = lightLocalToWorldMatrix.GetColumn(2);
                lightSpotDir = new Vector4(-dir.x, -dir.y, -dir.z, 0f);
                float cosOuterAngle = Mathf.Cos(Mathf.Deg2Rad * spotAngle * 0.5f);
                float cosInnerAngle = innerSpotAngle.HasValue
                    ? Mathf.Cos(Mathf.Deg2Rad * innerSpotAngle.Value * 0.5f)
                    : Mathf.Cos((2f * Mathf.Atan(Mathf.Tan(spotAngle * 0.5f * Mathf.Deg2Rad) * 46f / 64f)) * 0.5f);
                float smoothAngleRange = Mathf.Max(0.001f, cosInnerAngle - cosOuterAngle);
                float invAngleRange = 1f / smoothAngleRange;
                float add = -cosOuterAngle * invAngleRange;
                lightAttenuation.z = invAngleRange;
                lightAttenuation.w = add;
            }
        }

        public static void InitializeLightConstants_Common(
            NativeArray<VisibleLight> lights,
            int lightIndex,
            out Vector4 lightPos,
            out Vector4 lightColor,
            out Vector4 lightAttenuation,
            out Vector4 lightSpotDir,
            out Vector4 lightOcclusionProbeChannel)
        {
            lightPos = new Vector4(0f, 0f, 1f, 0f);
            lightColor = Color.black;
            lightAttenuation = new Vector4(0f, 1f, 0f, 1f);
            lightSpotDir = new Vector4(0f, 0f, 1f, 0f);
            lightOcclusionProbeChannel = new Vector4(-1f, 0f, 0f, 0f);
            if (lightIndex < 0 || lightIndex >= lights.Length)
                return;

            var vl = lights[lightIndex];
            if (vl.lightType == LightType.Directional)
            {
                Vector4 dir = -vl.localToWorldMatrix.GetColumn(2);
                lightPos = new Vector4(dir.x, dir.y, dir.z, 0f);
            }
            else
            {
                Vector4 pos = vl.localToWorldMatrix.GetColumn(3);
                lightPos = new Vector4(pos.x, pos.y, pos.z, 1f);
            }
            lightColor = vl.finalColor;
            GetLightAttenuationAndSpotDirection(
                vl.lightType,
                vl.range,
                vl.localToWorldMatrix,
                vl.spotAngle,
                vl.light != null ? vl.light.innerSpotAngle : (float?)null,
                out lightAttenuation,
                out lightSpotDir);
        }

        protected override void Render(ScriptableRenderContext renderContext, Camera[] cameras)
        {
            m_SingleCameraList.Clear();
            if (cameras != null)
            {
                for (int i = 0; i < cameras.Length; i++)
                    if (cameras[i] != null) m_SingleCameraList.Add(cameras[i]);
            }
            Render(renderContext, m_SingleCameraList);
        }

        protected override void Render(ScriptableRenderContext renderContext, List<Camera> cameras)
        {
            if (cameras == null || cameras.Count == 0)
                return;

            BeginContextRendering(renderContext, cameras);

            var currentAsset = m_PipelineAsset != null ? m_PipelineAsset : asset;
            if (currentAsset != null)
                GraphicsSettings.useScriptableRenderPipelineBatching = currentAsset.useSRPBatcher;

            // Stable insertion sort by camera.depth ascending (0 B GC alloc)
            m_SortedCameras.Clear();
            for (int i = 0; i < cameras.Count; i++)
            {
                var c = cameras[i];
                if (c != null) m_SortedCameras.Add(c);
            }
            for (int i = 1; i < m_SortedCameras.Count; i++)
            {
                var key = m_SortedCameras[i];
                float keyDepth = key.depth;
                int j = i - 1;
                while (j >= 0 && m_SortedCameras[j].depth > keyDepth)
                {
                    m_SortedCameras[j + 1] = m_SortedCameras[j];
                    j--;
                }
                m_SortedCameras[j + 1] = key;
            }

            bool useRenderGraph = true;
            var rgSettings = GraphicsSettings.GetRenderPipelineSettings<RenderGraphSettings>();
            if (rgSettings != null && rgSettings.enableRenderCompatibilityMode)
                useRenderGraph = false;

            for (int i = 0; i < m_SortedCameras.Count; i++)
            {
                var cam = m_SortedCameras[i];
                if (cam == null) continue;
                cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData);
                if (camData != null && camData.renderType == CameraRenderType.Overlay)
                    continue; // Overlay cameras only render as part of a Base camera stack

                RenderCameraStack(renderContext, cam, camData, currentAsset, useRenderGraph);
            }

            if (m_RenderGraph != null)
                m_RenderGraph.EndFrame();

            EndContextRendering(renderContext, cameras);
        }

        private static void ConfigureShadowCulling(ref ScriptableCullingParameters parameters,
            Camera camera, UniversalRenderPipelineAsset asset)
        {
            if (asset == null) return;
            // The cull computes the cascade bounds that also determine texel size and caster bias.
            parameters.shadowDistance = Mathf.Min(asset.shadowDistance, camera.farClipPlane);
            parameters.conservativeEnclosingSphere = asset.conservativeEnclosingSphere;
            parameters.numIterationsEnclosingSphere = asset.numIterationsEnclosingSphere;
        }

        internal static bool ResolveRequiresOpaqueTexture(UniversalAdditionalCameraData camData, UniversalRenderPipelineAsset asset)
        {
            if (camData != null)
            {
                switch (camData.requiresColorOption)
                {
                    case CameraOverrideOption.On: return true;
                    case CameraOverrideOption.Off: return false;
                }
            }
            return asset != null && asset.supportsCameraOpaqueTexture;
        }

        private static readonly int s_ScreenSizeId = Shader.PropertyToID("_ScreenSize");
        private static readonly int s_ScaledScreenParamsId = Shader.PropertyToID("_ScaledScreenParams");
        private static readonly int s_ScaleBiasRtId = Shader.PropertyToID("_ScaleBiasRt");
        private static readonly int s_GlobalMipBiasId = Shader.PropertyToID("_GlobalMipBias");
        private static readonly int s_WorldToCameraId = Shader.PropertyToID("unity_WorldToCamera");
        private static readonly int s_CameraToWorldId = Shader.PropertyToID("unity_CameraToWorld");
        private static readonly int s_MatrixInvVId = Shader.PropertyToID("unity_MatrixInvV");
        private static readonly int s_MatrixInvPId = Shader.PropertyToID("unity_MatrixInvP");
        private static readonly int s_MatrixInvVPId = Shader.PropertyToID("unity_MatrixInvVP");

        internal static void UploadCameraFrameGlobals(CommandBuffer cmd, Camera cam, int scaledW, int scaledH, bool renderIntoTexture, float mipBiasScale = 1f)
        {
            if (cam == null) return;
            UploadCameraFrameGlobals(cmd, cam.worldToCameraMatrix, cam.projectionMatrix, scaledW, scaledH, renderIntoTexture, mipBiasScale);
        }

        internal static void UploadCameraFrameGlobals(CommandBuffer cmd, Matrix4x4 viewMat, Matrix4x4 projMat, int scaledW, int scaledH, bool renderIntoTexture, float mipBiasScale = 1f)
        {
            float w = Mathf.Max(1, scaledW);
            float h = Mathf.Max(1, scaledH);
            cmd.SetGlobalVector(s_ScreenSizeId, new Vector4(w, h, 1f / w, 1f / h));
            cmd.SetGlobalVector(s_ScaledScreenParamsId, new Vector4(w, h, 1f + 1f / w, 1f + 1f / h));
            bool yflip = renderIntoTexture && SystemInfo.graphicsUVStartsAtTop;
            cmd.SetGlobalVector(s_ScaleBiasRtId, yflip ? new Vector4(-1f, 1f, -1f, 1f) : new Vector4(1f, 0f, 1f, 1f));
            float clampedScale = mipBiasScale > 0.001f ? Mathf.Min(mipBiasScale, 1f) : 1f;
            float mipBias = Mathf.Abs(clampedScale - 1f) > 1e-4f ? Mathf.Log(clampedScale, 2f) : 0f;
            cmd.SetGlobalVector(s_GlobalMipBiasId, new Vector4(mipBias, clampedScale, 0f, 0f));

            Matrix4x4 gpuProj = GL.GetGPUProjectionMatrix(projMat, renderIntoTexture);
            Matrix4x4 invView = viewMat.inverse;
            Matrix4x4 invProj = gpuProj.inverse;
            Matrix4x4 invVP = (gpuProj * viewMat).inverse;
            cmd.SetGlobalMatrix(s_MatrixInvVId, invView);
            cmd.SetGlobalMatrix(s_MatrixInvPId, invProj);
            cmd.SetGlobalMatrix(s_MatrixInvVPId, invVP);

            Matrix4x4 worldToCam = viewMat;
            worldToCam.m20 = -worldToCam.m20;
            worldToCam.m21 = -worldToCam.m21;
            worldToCam.m22 = -worldToCam.m22;
            worldToCam.m23 = -worldToCam.m23;
            cmd.SetGlobalMatrix(s_WorldToCameraId, worldToCam);
            cmd.SetGlobalMatrix(s_CameraToWorldId, worldToCam.inverse);
        }

        private void RenderCameraStack(
            ScriptableRenderContext context,
            Camera baseCamera,
            UniversalAdditionalCameraData baseCamData,
            UniversalRenderPipelineAsset currentAsset,
            bool useRenderGraph)
        {
            BeginCameraRendering(context, baseCamera);

            var renderer = currentAsset != null
                ? currentAsset.GetRenderer(baseCamData != null ? baseCamData.rendererIndex : -1)
                : null;
            if (renderer == null)
            {
                EndCameraRendering(context, baseCamera);
                return;
            }

            // Allow renderer (e.g. Renderer2D PixelPerfectCamera) to update camera orthoSize/rect BEFORE sizing intermediate RTs and culling
            renderer.PrepareCameraBeforeCull(baseCamera);

            // Update volume stack only when camera requires per-frame volume updates (respects ViaScripting!)
            LayerMask volMask = baseCamData != null ? baseCamData.volumeLayerMask : (LayerMask)1;
            Transform volTrigger = (baseCamData != null && baseCamData.volumeTrigger != null) ? baseCamData.volumeTrigger : baseCamera.transform;
            VolumeStack volStack = (baseCamData != null && baseCamData.volumeStack != null) ? baseCamData.volumeStack : VolumeManager.instance.stack;
            bool shouldUpdateVolume = baseCamData != null
                ? baseCamData.requiresVolumeFrameworkUpdate
                : (currentAsset == null || currentAsset.volumeFrameworkUpdateMode != VolumeFrameworkUpdateMode.ViaScripting);
            if (shouldUpdateVolume)
                VolumeManager.instance.Update(volStack, volTrigger, volMask);

            // A stack shares one target. Include every active renderer that
            // samples scene color, even when the base already requests post.
            bool screenTarget = baseCamera.targetTexture == null;
            bool sampledColor = renderer.NeedsSampledColor(screenTarget);
            bool postProcessRequested = baseCamData != null && baseCamData.renderPostProcessing;
            if (baseCamData != null && baseCamData.cameraStack != null)
            {
                var st = baseCamData.cameraStack;
                for (int i = 0; i < st.Count && !(sampledColor && postProcessRequested); i++)
                {
                    var oc = st[i];
                    if (oc == null || !oc.isActiveAndEnabled ||
                        !oc.TryGetComponent<UniversalAdditionalCameraData>(out var od) ||
                        od.renderType != CameraRenderType.Overlay)
                        continue;
                    postProcessRequested |= od.renderPostProcessing;
                    if (!sampledColor && currentAsset != null)
                    {
                        var overlay = currentAsset.GetRenderer(od.rendererIndex);
                        sampledColor = overlay != null && overlay.NeedsSampledColor(screenTarget);
                    }
                }
            }
            bool isSceneView = baseCamera.cameraType == CameraType.SceneView;
            bool postProcessActive = postProcessRequested && UniversalPostProcessExecutor.HasActivePostProcess(volStack, isSceneView);
            int targetW = Mathf.Max(1, baseCamera.pixelWidth);
            int targetH = Mathf.Max(1, baseCamera.pixelHeight);
            float renderScale = (currentAsset != null && baseCamera.cameraType == CameraType.Game && Mathf.Abs(1f - currentAsset.renderScale) >= 0.05f)
                ? Mathf.Clamp(currentAsset.renderScale, minRenderScale, maxRenderScale)
                : 1f;
            int scaledW = Mathf.Max(1, Mathf.RoundToInt(targetW * renderScale));
            int scaledH = Mathf.Max(1, Mathf.RoundToInt(targetH * renderScale));
            bool needsUpscale = scaledW != targetW || scaledH != targetH;
            // STP also provides temporal AA at native resolution.
            bool useStp = baseCamera.cameraType == CameraType.Game && renderer is UniversalRenderer
                && useRenderGraph && currentAsset != null && currentAsset.renderScale <= 1f
                && currentAsset.upscalingFilter == UpscalingFilterSelection.STP && STP.IsSupported();
            AntialiasingMode aaMode = useStp
                ? AntialiasingMode.TemporalAntiAliasing
                : (baseCamData != null ? baseCamData.antialiasing : AntialiasingMode.None);
            bool needsFxaa = aaMode == AntialiasingMode.FastApproximateAntialiasing;
            bool requiresOpaqueTexture = ResolveRequiresOpaqueTexture(baseCamData, currentAsset);
            bool useIntermediate = postProcessActive || needsUpscale || needsFxaa || useStp
                || (renderer.requiresHdrIntermediate && baseCamera.targetTexture == null && currentAsset != null && currentAsset.supportsHDR && baseCamera.allowHDR)
                || sampledColor
                || (screenTarget && requiresOpaqueTexture && renderer.SupportsCameraOpaque())
                || (renderer is UniversalRenderer forward && forward.RequiresIntermediate(baseCamera, currentAsset));

            RenderTargetIdentifier finalTarget = baseCamera.targetTexture != null
                ? new RenderTargetIdentifier(baseCamera.targetTexture)
                : new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget);

            RenderTexture intermediateRT = null;
            RenderTargetIdentifier activeTarget = finalTarget;
            bool useHdr = currentAsset != null && currentAsset.supportsHDR && baseCamera.allowHDR;
            // Temporal history and resolve targets have their own formats. Keep the scene color precision selected by the camera.
            bool preserveAlpha = currentAsset != null && currentAsset.allowPostProcessAlphaOutput
                && (baseCamera.targetTexture == null || GraphicsFormatUtility.HasAlphaChannel(baseCamera.targetTexture.graphicsFormat));
            bool floatingPointTarget = baseCamera.targetTexture != null &&
                (baseCamera.targetTexture.graphicsFormat == GraphicsFormat.R16G16B16A16_SFloat ||
                 baseCamera.targetTexture.graphicsFormat == GraphicsFormat.R32G32B32A32_SFloat);
            var precision = preserveAlpha || floatingPointTarget ? HDRColorBufferPrecision._64Bits
                : currentAsset != null ? currentAsset.hdrColorBufferPrecision : HDRColorBufferPrecision._32Bits;
            var cameraDescriptor = MakeCameraTargetDescriptor(scaledW, scaledH, useHdr, precision);
            if (useIntermediate)
            {
                intermediateRT = renderer.EnsureIntermediateTarget(cameraDescriptor, useStp);
                activeTarget = new RenderTargetIdentifier(intermediateRT);
            }

            // Populate FrameData context items cleanly (reused ContextContainer -> 0 B alloc)
            var uCamData = m_FrameData.GetOrCreate<UniversalCameraData>();
            uCamData.Reset();
            uCamData.camera = baseCamera;
            uCamData.baseCamera = baseCamera;
            uCamData.cameraType = baseCamera.cameraType;
            uCamData.backgroundColor = baseCamera.backgroundColor;
            uCamData.targetTexture = baseCamera.targetTexture;
            uCamData.worldSpaceCameraPos = baseCamera.transform.position;
            uCamData.renderType = CameraRenderType.Base;
            uCamData.renderer = renderer;
            uCamData.antialiasing = aaMode;
            uCamData.antialiasingQuality = baseCamData != null ? baseCamData.antialiasingQuality : AntialiasingQuality.High;
            uCamData.isDitheringEnabled = baseCamData != null && baseCamData.dithering;
            uCamData.isStopNaNEnabled = baseCamData != null && baseCamData.stopNaN;
            uCamData.isDefaultViewport = baseCamera.rect == new Rect(0f, 0f, 1f, 1f);
            uCamData.maxShadowDistance = currentAsset != null ? Mathf.Min(currentAsset.shadowDistance, baseCamera.farClipPlane) : 0f;
            uCamData.requiresDepthTexture = (baseCamData != null && baseCamData.requiresDepthTexture) || (currentAsset != null && currentAsset.supportsCameraDepthTexture);
            uCamData.requiresOpaqueTexture = requiresOpaqueTexture;
            uCamData.volumeLayerMask = volMask;
            uCamData.volumeTrigger = volTrigger;
            uCamData.resolveFinalTarget = true;
            bool activeTargetIsTexture = useIntermediate || baseCamera.targetTexture != null;
            uCamData.isHdrEnabled = useHdr;
            uCamData.isAlphaOutputEnabled = preserveAlpha;
            uCamData.postProcessEnabled = postProcessRequested;
            uCamData.isTargetFlipped = activeTargetIsTexture;
            uCamData.renderScale = renderScale;
            uCamData.cameraTargetDescriptor = cameraDescriptor;

            var uResData = m_FrameData.GetOrCreate<UniversalResourceData>();
            uResData.Reset();
            var uRenData = m_FrameData.GetOrCreate<UniversalRenderingData>();
            uRenData.Reset();
            var uLightData = m_FrameData.GetOrCreate<UniversalLightData>();
            uLightData.Reset();
            var uShadowData = m_FrameData.GetOrCreate<UniversalShadowData>();
            uShadowData.Reset();
            var uPpData = m_FrameData.GetOrCreate<UniversalPostProcessingData>();
            uPpData.Reset();

            // 1. Render Base camera (deferring BeforeRenderingPostProcessing..AfterRendering until after Overlays + PostProcessing!)
            // STP reconstructs the subpixel offset from its frame index. Use
            // one rendered-frame sample for both rasterization and resolve.
            int temporalFrameIndex = Time.renderedFrameCount;
            bool hasBaseCull = baseCamera.TryGetCullingParameters(out var cullingParams);
            if (hasBaseCull)
            {
                ConfigureShadowCulling(ref cullingParams, baseCamera, currentAsset);
                var cullResults = context.Cull(ref cullingParams);
                uRenData.cullResults = cullResults;

                m_SharedCmd.Clear();
                Matrix4x4 unjitteredProj = baseCamera.projectionMatrix;
                Matrix4x4 activeProj = unjitteredProj;
                bool appliedJitter = false;
                if (useStp && scaledW > 0 && scaledH > 0)
                {
                    Vector2 jitter = STP.Jit16(temporalFrameIndex);
                    Matrix4x4 jitteredProj = unjitteredProj;
                    // A screen-space offset translates clip XY by a multiple of W.
                    // Perspective W = -Z, orthographic W = 1.
                    var clipW = unjitteredProj.GetRow(3);
                    jitteredProj.SetRow(0, unjitteredProj.GetRow(0) - clipW * (jitter.x * 2f / scaledW));
                    jitteredProj.SetRow(1, unjitteredProj.GetRow(1) - clipW * (jitter.y * 2f / scaledH));
                    baseCamera.projectionMatrix = jitteredProj;
                    baseCamera.nonJitteredProjectionMatrix = unjitteredProj;
                    activeProj = jitteredProj;
                    appliedJitter = true;
                }
                uCamData.nonJitteredProjectionMatrix = unjitteredProj;
                uCamData.hasNonJitteredProjectionMatrix = true;
                if (renderer is UniversalRenderer ur)
                    ur.SetTemporalProjectionContext(unjitteredProj, activeProj, useStp);
                try
                {
                    UploadCameraFrameGlobals(m_SharedCmd, baseCamera, scaledW, scaledH, activeTargetIsTexture, needsUpscale ? (float)scaledW / targetW : 1f);
                    context.ExecuteCommandBuffer(m_SharedCmd);
                    m_SharedCmd.Clear();
                    renderer.ConfigureCameraTarget(activeTarget, activeTarget);
                    renderer.RenderCameraInternal(
                        context, m_SharedCmd, m_RenderGraph, m_FrameData,
                        baseCamera, baseCamData, currentAsset, ref cullResults,
                        activeTarget, isOverlay: false, useIntermediate: useIntermediate,
                        useRenderGraph: useRenderGraph, deferPostPasses: true);
                }
                finally
                {
                    if (appliedJitter)
                    {
                        // Leave automatic projection tracking enabled for ordinary
                        // cameras and restore off-axis/oblique matrices verbatim.
                        baseCamera.ResetProjectionMatrix();
                        if (!baseCamera.projectionMatrix.Equals(unjitteredProj))
                            baseCamera.projectionMatrix = unjitteredProj;
                    }
                }
            }

            // 2. Render active Overlay cameras in cameraStack onto the SAME color buffer
            if (baseCamData != null && baseCamData.cameraStack != null)
            {
                var stack = baseCamData.cameraStack;
                for (int i = 0; i < stack.Count; i++)
                {
                    var overlayCam = stack[i];
                    if (overlayCam == null || !overlayCam.isActiveAndEnabled)
                        continue;
                    if (!overlayCam.TryGetComponent<UniversalAdditionalCameraData>(out var overlayData))
                        continue;
                    if (overlayData.renderType != CameraRenderType.Overlay)
                        continue;

                    var overlayRenderer = currentAsset != null
                        ? currentAsset.GetRenderer(overlayData.rendererIndex)
                        : renderer;
                    if (overlayRenderer == null) continue;

                    BeginCameraRendering(context, overlayCam);
                    if (overlayCam.TryGetCullingParameters(out var overlayCullParams))
                    {
                        ConfigureShadowCulling(ref overlayCullParams, overlayCam, currentAsset);
                        var overlayCull = context.Cull(ref overlayCullParams);
                        m_SharedCmd.Clear();
                        // Note: if overlay uses a separate renderer instance, use m_OverlayFrameData so Base m_FrameData stays intact
                        bool sameRenderer = ReferenceEquals(overlayRenderer, renderer);
                        if (!sameRenderer)
                        {
                            var oCamData = m_OverlayFrameData.GetOrCreate<UniversalCameraData>();
                            oCamData.Reset();
                            oCamData.baseCamera = baseCamera;
                            oCamData.cameraTargetDescriptor = uCamData.cameraTargetDescriptor;
                            oCamData.isAlphaOutputEnabled = uCamData.isAlphaOutputEnabled;
                            m_OverlayFrameData.GetOrCreate<UniversalResourceData>().Reset();
                            m_OverlayFrameData.GetOrCreate<UniversalRenderingData>().Reset();
                            m_OverlayFrameData.GetOrCreate<UniversalLightData>().Reset();
                            m_OverlayFrameData.GetOrCreate<UniversalShadowData>().Reset();
                            m_OverlayFrameData.GetOrCreate<UniversalPostProcessingData>().Reset();

                            overlayRenderer.ConfigureCameraTarget(activeTarget, renderer.CurrentDepthTarget);
                            overlayRenderer.RenderCameraInternal(
                                context, m_SharedCmd, m_RenderGraph, m_OverlayFrameData,
                                overlayCam, overlayData, currentAsset, ref overlayCull,
                                activeTarget, isOverlay: true, useIntermediate: useIntermediate,
                                useRenderGraph: useRenderGraph, deferPostPasses: false);
                        }
                        else
                        {
                            // Render overlay geometry directly onto activeTarget without clearing base camera's deferred post-processing pass queue
                            RenderOverlayOnSameRenderer(context, m_SharedCmd, baseCamera, overlayCam, overlayData, currentAsset, ref overlayCull, renderer, useIntermediate, scaledW, scaledH);
                        }
                    }
                    EndCameraRendering(context, overlayCam);
                }
            }

            // Always restore base camera properties and globals before BeforeRenderingPostProcessing
            // (overlay cameras, CopyDepthPass, and MotionVectorRenderPass may have mutated camera matrices/state).
            // BeforeRenderingPostProcessing passes (e.g. FullScreenPassRendererFeature HeightFog / CubeMapFog)
            // run at scaledW x scaledH on intermediateRT BEFORE STP upscaling, matching URP 17 pass order.
            context.SetupCameraProperties(baseCamera);
            m_SharedCmd.Clear();
            UploadCameraFrameGlobals(m_SharedCmd, baseCamera, scaledW, scaledH, activeTargetIsTexture, needsUpscale ? (float)scaledW / targetW : 1f);
            context.ExecuteCommandBuffer(m_SharedCmd);
            m_SharedCmd.Clear();

            // 3. Base renderer BeforeRenderingPostProcessing passes (at scaledW x scaledH before STP)
            var baseRenderingData = new RenderingData(m_FrameData);
            m_SharedCmd.Clear();
            renderer.ExecuteQueuedPassesInRange(
                context, m_SharedCmd, m_RenderGraph, m_FrameData, ref baseRenderingData,
                (int)RenderPassEvent.BeforeRenderingPostProcessing, (int)RenderPassEvent.AfterRenderingPostProcessing, useRenderGraph);

            // 3b. Execute STP Upscaling (if active) right before PostProcessing so Bloom/UberPost run at targetW x targetH.
            RenderTexture ppSourceRT = intermediateRT;
            int ppSourceW = scaledW;
            int ppSourceH = scaledH;
            if (useIntermediate && intermediateRT != null && useStp && renderer is UniversalRenderer stpRenderer
                && stpRenderer.TryExecuteStp(context, m_SharedCmd, m_RenderGraph, baseCamera, intermediateRT, scaledW, scaledH, targetW, targetH, temporalFrameIndex, baseCamData != null && baseCamData.resetHistory, out var stpOutRT)
                && stpOutRT != null)
            {
                if (baseCamData != null)
                    baseCamData.resetHistory = false;
                ppSourceRT = stpOutRT;
                ppSourceW = targetW;
                ppSourceH = targetH;
                var stpTarget = new RenderTargetIdentifier(stpOutRT);
                renderer.ConfigureCameraTarget(stpTarget, stpTarget);
                var stpDesc = uCamData.cameraTargetDescriptor;
                stpDesc.width = targetW;
                stpDesc.height = targetH;
                uCamData.cameraTargetDescriptor = stpDesc;

                context.SetupCameraProperties(baseCamera);
                m_SharedCmd.Clear();
                UploadCameraFrameGlobals(m_SharedCmd, baseCamera, ppSourceW, ppSourceH, activeTargetIsTexture, 1f);
                context.ExecuteCommandBuffer(m_SharedCmd);
                m_SharedCmd.Clear();
            }

            // 4. Execute Post-Processing & FinalPost onto finalTarget (works for BOTH UniversalRenderer 3D and Renderer2D!)
            if (useIntermediate && ppSourceRT != null)
            {
                var gradingMode = (useHdr && currentAsset != null) ? currentAsset.colorGradingMode : ColorGradingMode.LowDynamicRange;
                int lutSize = currentAsset != null ? currentAsset.colorGradingLutSize : 32;
                bool dithering = baseCamData != null && baseCamData.dithering;
                bool useFastSrgb = currentAsset != null && currentAsset.useFastSRGBLinearConversion;
                var upscalingFilter = currentAsset != null ? currentAsset.upscalingFilter : UpscalingFilterSelection.Auto;

                // A requested temporal filter is inactive without a successful
                // resolve (for example, in render graph compatibility mode).
                if (upscalingFilter == UpscalingFilterSelection.STP && ppSourceRT == intermediateRT)
                    upscalingFilter = UpscalingFilterSelection.Auto;
                m_SharedCmd.Clear();
                renderer.ExecutePostProcessing(
                    context, m_SharedCmd, ppSourceRT, finalTarget,
                    ppSourceW, ppSourceH, targetW, targetH,
                    postProcessRequested ? volStack : null, useHdr, gradingMode, lutSize, dithering, useFastSrgb, aaMode, upscalingFilter, preserveAlpha,
                    baseCamera.fieldOfView, isSceneView);
                // Re-bind unscaled finalTarget viewport/camera properties before AfterRenderingPostProcessing & Overlay UI
                bool finalTargetIsTexture = baseCamera.targetTexture != null;
                uCamData.isTargetFlipped = finalTargetIsTexture;
                var finalDesc = uCamData.cameraTargetDescriptor;
                finalDesc.width = targetW;
                finalDesc.height = targetH;
                uCamData.cameraTargetDescriptor = finalDesc;
                context.SetupCameraProperties(baseCamera);
                m_SharedCmd.Clear();
                UploadCameraFrameGlobals(m_SharedCmd, baseCamera, targetW, targetH, finalTargetIsTexture);
                context.ExecuteCommandBuffer(m_SharedCmd);
                m_SharedCmd.Clear();
            }

            // 5. Base renderer AfterRenderingPostProcessing .. AfterRendering passes (on finalTarget!)
            renderer.ConfigureCameraTarget(finalTarget, finalTarget);
            m_SharedCmd.Clear();
            renderer.ExecuteQueuedPassesInRange(
                context, m_SharedCmd, m_RenderGraph, m_FrameData, ref baseRenderingData,
                (int)RenderPassEvent.AfterRenderingPostProcessing, int.MaxValue, useRenderGraph);
            renderer.ClearPasses();

            context.Submit();
            EndCameraRendering(context, baseCamera);
        }

        internal static RenderTextureDescriptor MakeCameraTargetDescriptor(
            int width,
            int height,
            bool useHdr,
            HDRColorBufferPrecision hdrPrecision = HDRColorBufferPrecision._32Bits)
        {
            var desc = new RenderTextureDescriptor(Mathf.Max(1, width), Mathf.Max(1, height));
            if (useHdr)
            {
                if (hdrPrecision != HDRColorBufferPrecision._64Bits
                    && SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Blend))
                {
                    desc.graphicsFormat = GraphicsFormat.B10G11R11_UFloatPack32;
                }
                else
                {
                    desc.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat;
                }
            }
            else
            {
                desc.graphicsFormat = SystemInfo.GetGraphicsFormat(DefaultFormat.LDR);
            }
            return desc;
        }

        private static readonly ShaderTagId s_OverlayForwardTag = new ShaderTagId("UniversalForward");
        private static readonly ShaderTagId s_OverlayForwardOnlyTag = new ShaderTagId("UniversalForwardOnly");
        private static readonly ShaderTagId s_OverlayUnlitTag = new ShaderTagId("SRPDefaultUnlit");
        private static readonly ShaderTagId s_Overlay2DTag = new ShaderTagId("Universal2D");

        internal static Rect SetupOverlayCameraPropertiesAndGlobals(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Camera baseCam,
            Camera overlayCam,
            bool useIntermediate,
            int scaledW,
            int scaledH)
        {
            // Overlay cameras inherit Base camera pixelRect/scaled intermediate RT size and patch projectionMatrix.m00 on mismatched viewports (SPEC_PROTOCOLS_ADDENDUM.md §5.3)
            Rect basePixelRect = baseCam != null ? baseCam.pixelRect : overlayCam.pixelRect;
            int baseW = baseCam != null ? Mathf.Max(1, baseCam.pixelWidth) : Mathf.Max(1, overlayCam.pixelWidth);
            int baseH = baseCam != null ? Mathf.Max(1, baseCam.pixelHeight) : Mathf.Max(1, overlayCam.pixelHeight);
            int rtW = (useIntermediate && scaledW > 0) ? scaledW : baseW;
            int rtH = (useIntermediate && scaledH > 0) ? scaledH : baseH;
            Rect viewport = (!useIntermediate && (baseCam == null || baseCam.targetTexture == null))
                ? basePixelRect
                : new Rect(0, 0, rtW, rtH);
            context.SetupCameraProperties(overlayCam);
            Matrix4x4 overlayProj = overlayCam.projectionMatrix;
            if (baseCam != null && basePixelRect != overlayCam.pixelRect)
            {
                float baseAspect = (float)baseW / baseH;
                overlayProj.m00 = (overlayProj.m00 * overlayCam.aspect) / Mathf.Max(0.0001f, baseAspect);
                cmd.SetViewProjectionMatrices(overlayCam.worldToCameraMatrix, overlayProj);
            }
            bool renderIntoTexture = useIntermediate || (baseCam != null ? baseCam.targetTexture != null : overlayCam.targetTexture != null);
            UploadCameraFrameGlobals(cmd, overlayCam.worldToCameraMatrix, overlayProj, rtW, rtH, renderIntoTexture, (float)rtW / baseW);
            return viewport;
        }

        private static void RenderOverlayOnSameRenderer(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Camera baseCam,
            Camera overlayCam,
            UniversalAdditionalCameraData overlayData,
            UniversalRenderPipelineAsset asset,
            ref CullingResults overlayCull,
            ScriptableRenderer renderer,
            bool useIntermediate,
            int scaledW,
            int scaledH)
        {
            Rect viewport = SetupOverlayCameraPropertiesAndGlobals(context, cmd, baseCam, overlayCam, useIntermediate, scaledW, scaledH);
            renderer.BindCameraTarget(cmd);
            cmd.SetViewport(viewport);
            if (overlayData == null || overlayData.clearDepth)
                cmd.ClearRenderTarget(true, false, Color.clear);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            var opSort = new SortingSettings(overlayCam) { criteria = SortingCriteria.CommonOpaque };
            var overlayPerObj = UniversalRenderer.GetPerObjectLightFlags(0, false, asset != null && asset.reflectionProbeBlending);
            var opDraw = new DrawingSettings(s_OverlayForwardTag, opSort)
            {
                enableDynamicBatching = asset != null && asset.supportsDynamicBatching,
                enableInstancing = true,
                perObjectData = overlayPerObj,
            };
            opDraw.SetShaderPassName(1, s_OverlayForwardOnlyTag);
            opDraw.SetShaderPassName(2, s_OverlayUnlitTag);
            opDraw.SetShaderPassName(3, s_Overlay2DTag);
            var opFilter = new FilteringSettings(RenderQueueRange.opaque, overlayCam.cullingMask);
            context.DrawRenderers(overlayCull, ref opDraw, ref opFilter);

            var trSort = new SortingSettings(overlayCam) { criteria = SortingCriteria.CommonTransparent };
            var trDraw = new DrawingSettings(s_OverlayForwardTag, trSort)
            {
                enableDynamicBatching = asset != null && asset.supportsDynamicBatching,
                enableInstancing = true,
                perObjectData = overlayPerObj,
            };
            trDraw.SetShaderPassName(1, s_OverlayForwardOnlyTag);
            trDraw.SetShaderPassName(2, s_OverlayUnlitTag);
            trDraw.SetShaderPassName(3, s_Overlay2DTag);
            var trFilter = new FilteringSettings(RenderQueueRange.transparent, overlayCam.cullingMask);
            context.DrawRenderers(overlayCull, ref trDraw, ref trFilter);
        }

        public static void RenderSingleCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera == null) return;
            if (RenderPipelineManager.currentPipeline is UniversalRenderPipeline urp)
            {
                urp.m_SingleCameraList.Clear();
                urp.m_SingleCameraList.Add(camera);
                urp.Render(context, urp.m_SingleCameraList);
            }
        }

        protected override bool IsRenderRequestSupported<RequestData>(Camera camera, RequestData data)
        {
            return data is SingleCameraRequest;
        }

        protected override void ProcessRenderRequests<RequestData>(ScriptableRenderContext context, Camera camera, RequestData renderRequest)
        {
            if (renderRequest is SingleCameraRequest req && camera != null)
            {
                var prevTarget = camera.targetTexture;
                camera.targetTexture = req.destination;
                try
                {
                    m_SingleCameraList.Clear();
                    m_SingleCameraList.Add(camera);
                    Render(context, m_SingleCameraList);
                }
                finally
                {
                    camera.targetTexture = prevTarget;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset activeUrp) || activeUrp == null)
                    Shader.globalRenderPipeline = string.Empty;
                if (m_InitializedProbeVolume && ProbeReferenceVolume.instance.isInitialized)
                {
                    ProbeReferenceVolume.instance.Cleanup();
                    m_InitializedProbeVolume = false;
                }
                if (VolumeManager.instance.isInitialized)
                    VolumeManager.instance.Deinitialize();
                m_RenderGraph?.Cleanup();
                m_RenderGraph = null;
                m_SharedCmd?.Release();
                m_SharedCmd = null;
                m_FrameData.Dispose();
                m_OverlayFrameData.Dispose();
                m_SortedCameras.Clear();
                m_SingleCameraList.Clear();
                m_PipelineAsset?.DisposeRenderers();
            }
            base.Dispose(disposing);
        }

        public partial class SingleCameraRequest
        {
            public RenderTexture destination;
            public int mipLevel;
            public int slice;
            public CubemapFace face;
            public SingleCameraRequest() { }
        }
    }
}
