using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal.Internal;

namespace UnityEngine.Rendering.Universal
{
    public sealed partial class UniversalRenderer : ScriptableRenderer
    {
        internal override PostProcessData PostProcessResources => m_Data != null ? m_Data.postProcessData : null;

        private static readonly ShaderTagId s_UniversalForwardTag = new ShaderTagId("UniversalForward");
        private static readonly ShaderTagId s_UniversalForwardOnlyTag = new ShaderTagId("UniversalForwardOnly");
        private static readonly ShaderTagId s_UniversalGBufferTag = new ShaderTagId("UniversalGBuffer");
        private static readonly ShaderTagId s_DepthOnlyTag = new ShaderTagId("DepthOnly");
        private static readonly ShaderTagId s_DepthNormalsTag = new ShaderTagId("DepthNormals");
        private static readonly ShaderTagId s_DepthNormalsOnlyTag = new ShaderTagId("DepthNormalsOnly");
        private static readonly ShaderTagId s_SrpDefaultUnlitTag = new ShaderTagId("SRPDefaultUnlit");

        private static readonly int s_MainLightPosId = Shader.PropertyToID("_MainLightPosition");
        private static readonly int s_MainLightColorId = Shader.PropertyToID("_MainLightColor");
        private static readonly int s_MainLightOccProbesId = Shader.PropertyToID("_MainLightOcclusionProbesChannel");
        private static readonly int s_MainLightLayerMaskId = Shader.PropertyToID("_MainLightLayerMask");
        private static readonly int s_AddLightsCountId = Shader.PropertyToID("_AdditionalLightsCount");
        private static readonly int s_AddLightsPosId = Shader.PropertyToID("_AdditionalLightsPosition");
        private static readonly int s_AddLightsColorId = Shader.PropertyToID("_AdditionalLightsColor");
        private static readonly int s_AddLightsAttenId = Shader.PropertyToID("_AdditionalLightsAttenuation");
        private static readonly int s_AddLightsSpotDirId = Shader.PropertyToID("_AdditionalLightsSpotDir");
        private static readonly int s_AddLightsOccProbesId = Shader.PropertyToID("_AdditionalLightsOcclusionProbes");
        private static readonly int s_GlossyCubeId = Shader.PropertyToID("_GlossyEnvironmentCubeMap");
        private static readonly int s_GlossyDecodeId = Shader.PropertyToID("_GlossyEnvironmentCubeMap_HDR");
        private static readonly int s_GlossyEnvColorId = Shader.PropertyToID("_GlossyEnvironmentColor");

        private static readonly int s_MainLightShadowmapId = Shader.PropertyToID("_MainLightShadowmapTexture");
        private static readonly int s_MainLightWorldToShadowId = Shader.PropertyToID("_MainLightWorldToShadow");
        private static readonly int s_MainLightShadowParamsId = Shader.PropertyToID("_MainLightShadowParams");
        private static readonly int s_SubtractiveShadowColorId = Shader.PropertyToID("_SubtractiveShadowColor");
        private static readonly int s_MainLightShadowmapSizeId = Shader.PropertyToID("_MainLightShadowmapSize");
        private static readonly int s_CascadeSplit0Id = Shader.PropertyToID("_CascadeShadowSplitSpheres0");
        private static readonly int s_CascadeSplit1Id = Shader.PropertyToID("_CascadeShadowSplitSpheres1");
        private static readonly int s_CascadeSplit2Id = Shader.PropertyToID("_CascadeShadowSplitSpheres2");
        private static readonly int s_CascadeSplit3Id = Shader.PropertyToID("_CascadeShadowSplitSpheres3");
        private static readonly int s_CascadeRadiiId = Shader.PropertyToID("_CascadeShadowSplitSphereRadii");
        private static readonly int s_ShadowBiasId = Shader.PropertyToID("_ShadowBias");
        private static readonly int s_LightDirectionId = Shader.PropertyToID("_LightDirection");
        private static readonly int s_LightPositionId = Shader.PropertyToID("_LightPosition");

        private static readonly int s_AddLightShadowmapId = Shader.PropertyToID("_AdditionalLightsShadowmapTexture");
        private static readonly int s_AddLightWorldToShadowId = Shader.PropertyToID("_AdditionalLightsWorldToShadow");
        private static readonly int s_AddShadowFadeId = Shader.PropertyToID("_AdditionalShadowFadeParams");
        private static readonly int s_AddShadowParamsId = Shader.PropertyToID("_AdditionalShadowParams");
        private static readonly int s_AddShadowBoundsId = Shader.PropertyToID("_AdditionalShadowBounds");
        private static readonly int s_AddShadowmapSizeId = Shader.PropertyToID("_AdditionalShadowmapSize");

        private static readonly int s_CameraDepthTexId = Shader.PropertyToID("_CameraDepthTexture");
        private static readonly int s_CameraNormalsTexId = Shader.PropertyToID("_CameraNormalsTexture");
        private static readonly int s_CameraOpaqueTexId = Shader.PropertyToID("_CameraOpaqueTexture");
        private static readonly int s_CameraOpaqueTexelSizeId = Shader.PropertyToID("_CameraOpaqueTexture_TexelSize");
        private static readonly int s_GBuffer0Id = Shader.PropertyToID("_GBuffer0");
        private static readonly int s_DeferredMaterialId = Shader.PropertyToID("_DeferredMaterial");
        private static readonly int s_GBuffer2Id = Shader.PropertyToID("_GBuffer2");
        private static readonly int s_GBuffer3Id = Shader.PropertyToID("_GBuffer3");
        private static readonly int s_DeferredDepthTexId = Shader.PropertyToID("_DeferredDepthTexture");
        private static readonly int s_DeferredInvVPId = Shader.PropertyToID("_DeferredInvVP");
        private static readonly int s_DeferredReversedZId = Shader.PropertyToID("_DeferredReversedZ");
        private static readonly int s_DeferredOrthoViewId = Shader.PropertyToID("_DeferredOrthoView");
        private static readonly int s_DeferredCameraPosId = Shader.PropertyToID("_DeferredCameraPos");
        private static readonly int s_DeferredSingleLightIndexId = Shader.PropertyToID("_DeferredSingleLightIndex");
        private static readonly int s_DeferredLightPosId = Shader.PropertyToID("_DeferredLightPos");
        private static readonly int s_DeferredLightColorId = Shader.PropertyToID("_DeferredLightColor");
        private static readonly int s_DeferredLightAttenId = Shader.PropertyToID("_DeferredLightAtten");
        private static readonly int s_DeferredLightSpotDirId = Shader.PropertyToID("_DeferredLightSpotDir");
        private static readonly int s_ScreenSpaceOccTexId = Shader.PropertyToID("_ScreenSpaceOcclusionTexture");
        private static readonly int s_AmbientOccParamId = Shader.PropertyToID("_AmbientOcclusionParam");
        private static readonly int s_EnableProbeVolumesId = Shader.PropertyToID("_EnableProbeVolumes");

        private const string k_KwDeferredDirectional = "_DIRECTIONAL";
        private const string k_KwDeferredFirstLight = "_DEFERRED_FIRST_LIGHT";
        private const string k_KwDeferredMainLight = "_DEFERRED_MAIN_LIGHT";
        private const string k_KwDeferredPoint = "_POINT";
        private const string k_KwDeferredSpot = "_SPOT";
        private const string k_KwProbeVolumesL1 = "PROBE_VOLUMES_L1";
        private const string k_KwProbeVolumesL2 = "PROBE_VOLUMES_L2";
        private const string k_KwUseLegacyLightmaps = "USE_LEGACY_LIGHTMAPS";
        private const string k_KwForwardPlus = "_FORWARD_PLUS";
        private const string k_KwGBufferNormalsOct = "_GBUFFER_NORMALS_OCT";
        private int m_LastAddLightCount;

        private const int MaxAdditionalLights = 256;
        private const int MaxAdditionalShadowSlices = 256;
        private readonly Vector4[] m_AddLightPositions = new Vector4[MaxAdditionalLights];
        private readonly Vector4[] m_AddLightColors = new Vector4[MaxAdditionalLights];
        private readonly Vector4[] m_AddLightAttenuations = new Vector4[MaxAdditionalLights];
        private readonly Vector4[] m_AddLightSpotDirs = new Vector4[MaxAdditionalLights];
        private readonly Vector4[] m_AddLightOcclusionProbes = new Vector4[MaxAdditionalLights];
        private readonly int[] m_AddLightVisIndices = new int[MaxAdditionalLights];
        private readonly int[] m_LightFirstSlice = new int[MaxAdditionalLights];
        private readonly int[] m_LightSliceCount = new int[MaxAdditionalLights];
        private readonly Vector4[] m_AddShadowParams = new Vector4[MaxAdditionalLights];
        private readonly Matrix4x4[] m_AddWorldToShadow = new Matrix4x4[MaxAdditionalShadowSlices];
        private readonly Vector4[] m_AddShadowBounds = new Vector4[MaxAdditionalShadowSlices];
        private readonly Matrix4x4[] m_MainLightShadowMatrices = new Matrix4x4[5];
        private readonly Vector4[] m_CascadeSplitSpheres = new Vector4[4];
        private readonly DynamicPunctualShadowAtlasPacker m_ShadowAtlasPacker = new DynamicPunctualShadowAtlasPacker();
        private readonly ReflectionProbeManager m_ReflectionProbeManager = new ReflectionProbeManager();

        private readonly UniversalRendererData m_Data;
        private DeferredLights m_DeferredLights;
        private CopyDepthPass m_CopyDepthPass;
        private MotionVectorRenderPass m_MotionVectorPass;
        private RenderTexture m_ShadowMapRT;
        private int m_ShadowMapRes;
        private RenderTexture m_AdditionalShadowMapRT;
        private int m_AdditionalShadowMapRes;

        // Pooled depth prepass + normals + opaque copy + copied depth + Deferred GBuffer resources (0 B steady-state alloc)
        private RenderTexture m_CameraDepthRT;
        private int m_DepthW;
        private int m_DepthH;
        private RenderTexture m_CopiedDepthRT;
        private int m_CopiedDepthW;
        private int m_CopiedDepthH;
        private RenderTexture m_CameraNormalsRT;
        private int m_NormalsW;
        private int m_NormalsH;
        private RenderTexture m_CameraOpaqueRT;
        private int m_OpaqueW;
        private int m_OpaqueH;
        private RenderTextureFormat m_OpaqueFmt;
        private readonly RenderTexture[] m_GBufferRTs = new RenderTexture[4];
        private readonly RenderTargetIdentifier[] m_GBufferIds = new RenderTargetIdentifier[4];
        private RenderTexture m_GBufferDepthRT;
        private RenderTexture m_LastPrepassDepthRT;
        private int m_GBufferW;
        private int m_GBufferH;
        private RenderTexture m_OtherGBufferColor;
        private bool m_GBufferOctNormals;
        private Material m_DeferredMat;
        private ScreenSpaceAmbientOcclusionPass m_ActiveSSAOPass;
        private Matrix4x4 m_NonJitteredProjMatrix = Matrix4x4.identity;
        private Matrix4x4 m_JitteredProjMatrix = Matrix4x4.identity;
        private bool m_UseStpMotionVectors;
        private RenderTexture m_StpOutputRT;
        // Cameras sharing a renderer can alternate between packed and wide
        // HDR at the same resolution. Keep at most one target of each format.
        private RenderTexture m_StpOtherRT;
        private RTHandle m_StpOtherHandle;
        private RTHandle m_StpOutputHandle;
        private RenderTexture m_StpCachedInColorRT;
        private RTHandle m_StpInColorHandle;
        private RenderTexture m_StpCachedInDepthRT;
        private RTHandle m_StpInDepthHandle;
        private RenderTexture m_StpCachedInMotionRT;
        private RTHandle m_StpInMotionHandle;
        // The velocity matrix and the GPU history have the same lifetime.
        private sealed class TemporalState
        {
            internal readonly Camera owner;
            internal readonly STP.HistoryContext history = new STP.HistoryContext();
            internal readonly STP.PerViewConfig[] views = new STP.PerViewConfig[1];
            internal float deltaTime;
            internal Matrix4x4? previousViewProjection;
            internal int lastFrame;

            internal TemporalState(Camera camera) { owner = camera; }
        }

        private readonly Dictionary<int, TemporalState> m_StpHistories = new Dictionary<int, TemporalState>(4);
        private readonly List<int> m_ExpiredHistories = new List<int>(4);
        private int m_HistoryCleanupFrame = -1;

        private void PruneTemporalStates(int frame)
        {
            if (m_HistoryCleanupFrame == frame) return;
            m_HistoryCleanupFrame = frame;
            foreach (var pair in m_StpHistories)
            {
                var state = pair.Value;
                if (state.owner == null || frame - state.lastFrame > 1)
                {
                    state.history.Dispose();
                    m_ExpiredHistories.Add(pair.Key);
                }
            }
            for (int i = 0; i < m_ExpiredHistories.Count; i++)
                m_StpHistories.Remove(m_ExpiredHistories[i]);
            m_ExpiredHistories.Clear();
        }

        private TemporalState GetTemporalState(Camera camera)
        {
            int id = camera.GetInstanceID();
            if (!m_StpHistories.TryGetValue(id, out var state) || state.owner == null)
            {
                state?.history.Dispose();
                state = new TemporalState(camera);
                m_StpHistories[id] = state;
            }
            state.lastFrame = Time.frameCount;
            return state;
        }

        private bool CanPrimeDepth(Camera camera, UniversalRenderPipelineAsset asset)
        {
            if (depthPrimingMode == DepthPrimingMode.Disabled || renderingModeRequested == RenderingMode.Deferred
                || camera.cameraType != CameraType.Game || camera.clearFlags == CameraClearFlags.Nothing
                || (camera.allowMSAA && asset != null && asset.msaaSampleCount > 1))
                return false;
            return depthPrimingMode == DepthPrimingMode.Forced || !Application.isMobilePlatform;
        }

        internal bool RequiresIntermediate(Camera camera, UniversalRenderPipelineAsset asset)
        {
            return CanPrimeDepth(camera, asset) ||
                (m_Data != null && m_Data.intermediateTextureMode == IntermediateTextureMode.Always);
        }

        public DepthPrimingMode depthPrimingMode { get; set; }
        public override bool supportsGPUOcclusion => false;

        internal RenderingMode renderingModeRequested => m_Data != null ? m_Data.renderingMode : RenderingMode.Forward;
        internal RenderingMode renderingModeActual { get; private set; }
        internal DeferredLights deferredLights => m_DeferredLights;
        internal ReflectionProbeManager reflectionProbeManager => m_ReflectionProbeManager;
        internal RenderTexture[] GBufferTexturesForDiagnostics => m_GBufferRTs;
        internal int LastAdditionalShadowSliceCount { get; private set; }
        internal int LastAdditionalShadowAtlasResolution { get; private set; }
        internal bool LastAdditionalShadowDownscaled { get; private set; }
        internal int LastEnableProbeVolumes { get; private set; }
        internal bool LastCopiedDepthUsedOutputDepth { get; private set; }

        internal void SetTemporalProjectionContext(Matrix4x4 nonJitteredProj, Matrix4x4 jitteredProj, bool useStpMotionVectors)
        {
            m_NonJitteredProjMatrix = nonJitteredProj;
            m_JitteredProjMatrix = jitteredProj;
            m_UseStpMotionVectors = useStpMotionVectors;
        }

        private static RTHandle SyncExternalRTHandle(RenderTexture rt, ref RenderTexture cachedRT, ref RTHandle cachedHandle)
        {
            if (rt == null)
                return null;
            if (!ReferenceEquals(rt, cachedRT) || cachedHandle == null)
            {
                cachedHandle?.Release();
                cachedHandle = RTHandles.Alloc(rt, transferOwnership: false);
                cachedRT = rt;
            }
            return cachedHandle;
        }

        private Texture2D[] m_StpFallbackTiles;
        private Texture2D m_StpNoise;

        private Texture2D TemporalNoise(int frameIndex)
        {
            // STP dithers packed history using the alpha channel. The serialized
            // post-process resources supply a sequence of ranked blue-noise tiles.
            var resources = m_Data != null ? m_Data.postProcessData : null;
            var tiles = resources != null ? resources.textures?.blueNoise16LTex : null;
            uint frame = unchecked((uint)frameIndex);
            if (tiles != null && tiles.Length != 0)
            {
                var tile = tiles[frame % (uint)tiles.Length];
                if (tile != null)
                    return tile;
            }

            // Programmatically constructed renderers need the same nonconstant
            // alpha channel. Prepare the entire cycle once, outside steady state.
            if (m_StpFallbackTiles == null)
            {
                const int side = 64, phases = 8;
                var pixels = new Color32[side * side];
                m_StpFallbackTiles = new Texture2D[phases];
                for (int phase = 0; phase < phases; ++phase)
                {
                    // Jimenez interleaved gradient noise, with a translated
                    // lattice per frame to avoid locking the dither to the screen.
                    float shift = 5.588238f * phase;
                    for (int y = 0; y < side; ++y)
                    for (int x = 0; x < side; ++x)
                    {
                        float gradient = Mathf.Repeat((x + shift) * 0.06711056f + (y + shift) * 0.00583715f, 1f);
                        byte value = (byte)Mathf.RoundToInt(255f * Mathf.Repeat(52.9829189f * gradient, 1f));
                        pixels[y * side + x] = new Color32(value, value, value, value);
                    }
                    var texture = new Texture2D(side, side, TextureFormat.RGBA32, false, true)
                    {
                        name = "Temporal noise", hideFlags = HideFlags.HideAndDontSave,
                        wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point
                    };
                    texture.SetPixels32(pixels);
                    texture.Apply(false, true);
                    m_StpFallbackTiles[phase] = texture;
                }
            }
            return m_StpFallbackTiles[frame % (uint)m_StpFallbackTiles.Length];
        }

        internal bool TryExecuteStp(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            RenderGraph renderGraph,
            Camera camera,
            RenderTexture inputColor,
            int inW,
            int inH,
            int outW,
            int outH,
            int frameIndex,
            bool resetHistory,
            out RenderTexture outputRT)
        {
            outputRT = null;
            if (renderGraph == null || camera == null || inputColor == null || !STP.IsSupported())
                return false;

            // Preserve the precision of packed HDR through the temporal resolve.
            // Keep a writable float target for LDR, alpha and unsupported formats.
            const GraphicsFormat packedHdr = GraphicsFormat.B10G11R11_UFloatPack32;
            var outputFormat = inputColor.graphicsFormat == packedHdr
                && SystemInfo.IsFormatSupported(packedHdr, GraphicsFormatUsage.LoadStore)
                ? packedHdr : GraphicsFormat.R16G16B16A16_SFloat;
            if (m_StpOutputRT != null && m_StpOutputRT.graphicsFormat != outputFormat)
            {
                (m_StpOutputRT, m_StpOtherRT) = (m_StpOtherRT, m_StpOutputRT);
                (m_StpOutputHandle, m_StpOtherHandle) = (m_StpOtherHandle, m_StpOutputHandle);
            }
            if (m_StpOutputRT == null || m_StpOutputRT.width != outW || m_StpOutputRT.height != outH
                || !m_StpOutputRT.IsCreated())
            {
                m_StpOutputHandle?.Release();
                m_StpOutputHandle = null;
                if (m_StpOutputRT != null) { m_StpOutputRT.Release(); CoreUtils.Destroy(m_StpOutputRT); }
                var desc = new RenderTextureDescriptor(outW, outH, outputFormat, GraphicsFormat.None)
                {
                    enableRandomWrite = true,
                    useMipMap = false,
                    autoGenerateMips = false,
                };
                m_StpOutputRT = new RenderTexture(desc)
                {
                    name = "_URPStpOutputRT",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                m_StpOutputRT.Create();
                m_StpOutputHandle = RTHandles.Alloc(m_StpOutputRT, transferOwnership: false);
            }

            var state = GetTemporalState(camera);
            var histCtx = state.history;
            var histInfo = new STP.HistoryUpdateInfo
            {
                preUpscaleSize = new Vector2Int(inW, inH),
                postUpscaleSize = new Vector2Int(outW, outH),
                useHwDrs = false,
                useTexArray = false,
            };
            bool hasValidHist = histCtx.Update(ref histInfo) && !resetHistory;
            ref var view = ref state.views[0];
            var currentView = camera.worldToCameraMatrix;
            // STP rotates the displacement between history origins into view space.
            // Store the origin in world axes so the camera basis is applied once.
            // A custom camera view can move independently of the Transform.
            var cameraToWorld = currentView.inverse;
            Vector3 origin = cameraToWorld.m33 != 0f
                ? (Vector3)cameraToWorld.GetColumn(3) / cameraToWorld.m33
                : camera.transform.position;
            currentView.SetColumn(3, new Vector4(-origin.x, -origin.y, -origin.z, 1f));
            view.lastLastView = hasValidHist ? view.lastView : currentView;
            view.lastLastProj = hasValidHist ? view.lastProj : m_NonJitteredProjMatrix;
            view.lastView = hasValidHist ? view.currentView : currentView;
            view.lastProj = hasValidHist ? view.currentProj : m_NonJitteredProjMatrix;
            view.currentView = currentView;
            view.currentProj = m_NonJitteredProjMatrix;
            m_StpNoise = TemporalNoise(frameIndex);

            var inColorH = SyncExternalRTHandle(inputColor, ref m_StpCachedInColorRT, ref m_StpInColorHandle);
            RenderTexture activeDepthRT = m_LastPrepassDepthRT != null ? m_LastPrepassDepthRT : m_CameraDepthRT;
            RenderTexture depthSrc = activeDepthRT != null && activeDepthRT.width == inW && activeDepthRT.height == inH
                ? activeDepthRT
                : null;
            RenderTexture motionSrc = m_MotionVectorPass?.MotionVectorTexture;
            if (motionSrc != null && (motionSrc.width != inW || motionSrc.height != inH))
                motionSrc = null;
            var inDepthH = SyncExternalRTHandle(depthSrc, ref m_StpCachedInDepthRT, ref m_StpInDepthHandle);
            var inMotionH = SyncExternalRTHandle(motionSrc, ref m_StpCachedInMotionRT, ref m_StpInMotionHandle);

            cmd.Clear();
            renderGraph.BeginRecording(new RenderGraphParameters
            {
                executionName = "URP_STP",
                commandBuffer = cmd,
                scriptableRenderContext = context,
                currentFrameIndex = Time.frameCount,
            });
            var cfg = new STP.Config
            {
                inputColor = renderGraph.ImportTexture(inColorH),
                inputDepth = inDepthH != null ? renderGraph.ImportTexture(inDepthH) : TextureHandle.nullHandle,
                inputMotion = inMotionH != null ? renderGraph.ImportTexture(inMotionH) : TextureHandle.nullHandle,
                destination = renderGraph.ImportTexture(m_StpOutputHandle),
                historyContext = histCtx,
                currentImageSize = new Vector2Int(inW, inH),
                priorImageSize = new Vector2Int(inW, inH),
                outputImageSize = new Vector2Int(outW, outH),
                nearPlane = camera.nearClipPlane,
                farPlane = camera.farClipPlane,
                deltaTime = Time.deltaTime,
                enableMotionScaling = true,
                lastDeltaTime = hasValidHist ? state.deltaTime : Time.deltaTime,
                numActiveViews = 1,
                perViewConfigs = state.views,
                noiseTexture = m_StpNoise,
                frameIndex = frameIndex,
                hasValidHistory = hasValidHist,
            };
            STP.Execute(renderGraph, ref cfg);
            renderGraph.EndRecordingAndExecute();
            renderGraph.EndFrame();
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            state.deltaTime = Time.deltaTime;
            outputRT = m_StpOutputRT;
            return true;
        }

        internal static PerObjectData GetPerObjectLightFlags(int additionalLightsCount, bool isForwardPlus, bool reflectionProbeBlending)
        {
            PerObjectData flags = PerObjectData.Lightmaps | PerObjectData.LightProbe | PerObjectData.OcclusionProbe | PerObjectData.ShadowMask;
            if (!isForwardPlus)
                flags |= PerObjectData.ReflectionProbes | PerObjectData.LightData;
            else if (!reflectionProbeBlending)
                flags |= PerObjectData.ReflectionProbes;

            if (additionalLightsCount > 0 && !isForwardPlus)
                flags |= PerObjectData.LightIndices;

            return flags;
        }

        internal void RegisterActiveSSAO(ScreenSpaceAmbientOcclusionPass pass)
        {
            m_ActiveSSAOPass = pass;
        }

        public UniversalRenderer(UniversalRendererData data) : base(data)
        {
            m_Data = data;
            if (data != null)
                depthPrimingMode = data.depthPrimingMode;
            m_DeferredLights = new DeferredLights(data != null && data.accurateGbufferNormals);
            m_CopyDepthPass = new CopyDepthPass(RenderPassEvent.AfterRenderingOpaques, Shader.Find("Hidden/Universal Render Pipeline/CopyDepth"), copyToDepth: true);
            m_MotionVectorPass = new MotionVectorRenderPass();
        }

        public override void Setup(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            AddRenderPasses(ref renderingData);
        }

        public override void SetupLights(ScriptableRenderContext context, ref RenderingData renderingData) { }
        public override void SetupCullingParameters(ref ScriptableCullingParameters cullingParameters, ref CameraData cameraData) { }
        public override void FinishRendering(CommandBuffer cmd) { }
        public override void OnBeginRenderGraphFrame() { }
        public override void OnEndRenderGraphFrame() { }
        public override int SupportedCameraStackingTypes() => (1 << (int)CameraRenderType.Base) | (1 << (int)CameraRenderType.Overlay);
        protected internal override bool SupportsCameraNormals() => true;
        protected internal override bool SupportsCameraOpaque() => true;
        protected internal override bool SupportsMotionVectors() => true;
        public static bool IsOffscreenDepthTexture(ref CameraData cameraData) => cameraData.targetTexture != null;
        public static bool IsOffscreenDepthTexture(UniversalCameraData cameraData) => cameraData != null && cameraData.targetTexture != null;
        public static TextureHandle CreateRenderGraphTexture(RenderGraph renderGraph, RenderTextureDescriptor desc, string name, bool clear, FilterMode filterMode = FilterMode.Point, TextureWrapMode wrapMode = TextureWrapMode.Clamp) => default;

        private static readonly Vector3[] s_CardinalDirs = new[]
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
        };
        private static readonly Color[] s_CardinalEvalBuf = new Color[6];

        private RenderTexture EnsureShadowMap(int resolution, int cascades)
        {
            int maxRes = Mathf.Min(8192, Mathf.Max(256, SystemInfo.maxTextureSize));
            int res = Mathf.Clamp(resolution, 256, maxRes);
            // Two cascades occupy one row of square tiles.
            int height = cascades == 2 ? res / 2 : res;
            if (m_ShadowMapRT != null && m_ShadowMapRes == res && m_ShadowMapRT.height == height && m_ShadowMapRT.IsCreated())
                return m_ShadowMapRT;

            if (m_ShadowMapRT != null)
            {
                m_ShadowMapRT.Release();
                CoreUtils.Destroy(m_ShadowMapRT);
            }

            var desc = new RenderTextureDescriptor(res, height, GraphicsFormat.None, GraphicsFormat.D16_UNorm)
            {
                shadowSamplingMode = ShadowSamplingMode.CompareDepths,
                useMipMap = false,
                autoGenerateMips = false,
            };
            m_ShadowMapRT = new RenderTexture(desc)
            {
                name = "_MainLightShadowmapTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_ShadowMapRT.Create();
            m_ShadowMapRes = res;
            return m_ShadowMapRT;
        }

        private RenderTexture EnsureAdditionalShadowMap(int resolution)
        {
            int res = Mathf.Clamp(resolution, 256, 4096);
            if (m_AdditionalShadowMapRT != null && m_AdditionalShadowMapRes == res && m_AdditionalShadowMapRT.IsCreated())
                return m_AdditionalShadowMapRT;

            if (m_AdditionalShadowMapRT != null)
            {
                m_AdditionalShadowMapRT.Release();
                CoreUtils.Destroy(m_AdditionalShadowMapRT);
            }

            var desc = new RenderTextureDescriptor(res, res, GraphicsFormat.None, GraphicsFormat.D16_UNorm)
            {
                shadowSamplingMode = ShadowSamplingMode.CompareDepths,
                useMipMap = false,
                autoGenerateMips = false,
            };
            m_AdditionalShadowMapRT = new RenderTexture(desc)
            {
                name = "_AdditionalLightsShadowmapTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_AdditionalShadowMapRT.Create();
            m_AdditionalShadowMapRes = res;
            return m_AdditionalShadowMapRT;
        }

        private RenderTexture EnsureCameraDepthRT(int width, int height)
        {
            int w = Mathf.Max(8, width);
            int h = Mathf.Max(8, height);
            if (m_CameraDepthRT != null && m_DepthW == w && m_DepthH == h && m_CameraDepthRT.IsCreated())
                return m_CameraDepthRT;

            if (m_CameraDepthRT != null)
            {
                m_CameraDepthRT.Release();
                CoreUtils.Destroy(m_CameraDepthRT);
            }

            var desc = new RenderTextureDescriptor(w, h, GraphicsFormat.None, GraphicsFormat.D24_UNorm_S8_UInt)
            {
                shadowSamplingMode = ShadowSamplingMode.RawDepth,
                useMipMap = false,
                autoGenerateMips = false,
            };
            m_CameraDepthRT = new RenderTexture(desc)
            {
                name = "_CameraDepthTexture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_CameraDepthRT.Create();
            m_DepthW = w;
            m_DepthH = h;
            return m_CameraDepthRT;
        }

        private RenderTexture EnsureNormalsTexture(int width, int height)
        {
            int w = Mathf.Max(8, width);
            int h = Mathf.Max(8, height);
            if (m_CameraNormalsRT != null && m_NormalsW == w && m_NormalsH == h && m_CameraNormalsRT.IsCreated())
                return m_CameraNormalsRT;
            if (m_CameraNormalsRT != null)
            {
                m_CameraNormalsRT.Release();
                CoreUtils.Destroy(m_CameraNormalsRT);
            }
            m_CameraNormalsRT = new RenderTexture(new RenderTextureDescriptor(w, h,
                DeferredLights.GetGBufferFormat(2, false, false), GraphicsFormat.None))
            {
                name = "_CameraNormalsTexture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_CameraNormalsRT.Create();
            m_NormalsW = w;
            m_NormalsH = h;
            return m_CameraNormalsRT;
        }

        private RenderTexture EnsureOpaqueTexture(int width, int height, bool hdr)
        {
            int w = Mathf.Max(8, width);
            int h = Mathf.Max(8, height);
            var fmt = hdr ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.ARGB32;
            if (m_CameraOpaqueRT != null && m_OpaqueW == w && m_OpaqueH == h && m_OpaqueFmt == fmt && m_CameraOpaqueRT.IsCreated())
                return m_CameraOpaqueRT;
            if (m_CameraOpaqueRT != null)
            {
                m_CameraOpaqueRT.Release();
                CoreUtils.Destroy(m_CameraOpaqueRT);
            }
            m_CameraOpaqueRT = new RenderTexture(w, h, 0, fmt)
            {
                name = "_CameraOpaqueTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_CameraOpaqueRT.Create();
            m_OpaqueW = w;
            m_OpaqueH = h;
            m_OpaqueFmt = fmt;
            return m_CameraOpaqueRT;
        }

        private RenderTexture RenderDepthNormalsPrepass(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            Camera camera,
            ref CullingResults cullResults,
            int w,
            int h,
            out RenderTexture depthRT)
        {
            depthRT = EnsureCameraDepthRT(w, h);
            var normalsRT = EnsureNormalsTexture(w, h);
            context.SetupCameraProperties(camera);
            SetCurrentShaderTimeValues(cmd);
            cmd.SetRenderTarget(normalsRT.colorBuffer, depthRT.depthBuffer);
            cmd.SetViewport(new Rect(0, 0, normalsRT.width, normalsRT.height));
            cmd.ClearRenderTarget(true, true, Color.clear);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            var dnSort = new SortingSettings(camera) { criteria = SortingCriteria.CommonOpaque };
            var dnDraw = new DrawingSettings(s_DepthNormalsTag, dnSort) { enableInstancing = true };
            dnDraw.SetShaderPassName(1, s_DepthNormalsOnlyTag);
            dnDraw.SetShaderPassName(2, s_DepthOnlyTag);
            var dnFilter = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask);
            context.DrawRenderers(cullResults, ref dnDraw, ref dnFilter);

            cmd.SetGlobalTexture(s_CameraDepthTexId, depthRT);
            cmd.SetGlobalTexture(s_CameraNormalsTexId, normalsRT);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
            return normalsRT;
        }

        private RenderTexture EnsureCopiedDepthRT(int width, int height)
        {
            int w = Mathf.Max(8, width);
            int h = Mathf.Max(8, height);
            if (m_CopiedDepthRT != null && m_CopiedDepthW == w && m_CopiedDepthH == h && m_CopiedDepthRT.IsCreated())
                return m_CopiedDepthRT;

            if (m_CopiedDepthRT != null)
            {
                m_CopiedDepthRT.Release();
                CoreUtils.Destroy(m_CopiedDepthRT);
            }

            var desc = new RenderTextureDescriptor(w, h, GraphicsFormat.None, GraphicsFormat.D24_UNorm_S8_UInt)
            {
                shadowSamplingMode = ShadowSamplingMode.RawDepth,
                useMipMap = false,
                autoGenerateMips = false,
            };
            m_CopiedDepthRT = new RenderTexture(desc)
            {
                name = "_CameraDepthCopied",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_CopiedDepthRT.Create();
            m_CopiedDepthW = w;
            m_CopiedDepthH = h;
            return m_CopiedDepthRT;
        }

        private bool EnsureGBufferResources(int width, int height, bool isHdr, bool accurateGbufferNormals, GraphicsFormat colorFormat)
        {
            if (m_DeferredMat == null)
            {
                var sh = Shader.Find("Hidden/Universal Render Pipeline/StencilDeferred");
                if (sh != null)
                    m_DeferredMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }
            if (m_DeferredMat == null)
                return false;

            int w = Mathf.Max(8, width);
            int h = Mathf.Max(8, height);
            // Only indirect light depends on the camera's HDR precision.
            // Keep material, normals and depth attachments across format switches.
            bool reuse = m_GBufferRTs[0] != null && m_GBufferW == w && m_GBufferH == h
                && m_GBufferOctNormals == accurateGbufferNormals && m_GBufferRTs[0].IsCreated()
                && m_GBufferRTs[1].IsCreated() && m_GBufferRTs[2].IsCreated() && m_GBufferDepthRT.IsCreated();
            if (reuse)
            {
                var format = DeferredLights.GetGBufferFormat(3, isHdr, accurateGbufferNormals, colorFormat);
                if (m_GBufferRTs[3].graphicsFormat != format)
                    (m_GBufferRTs[3], m_OtherGBufferColor) = (m_OtherGBufferColor, m_GBufferRTs[3]);
                if (m_GBufferRTs[3] != null && m_GBufferRTs[3].graphicsFormat == format && m_GBufferRTs[3].IsCreated())
                {
                    m_GBufferIds[3] = new RenderTargetIdentifier(m_GBufferRTs[3]);
                    return true;
                }
                if (m_GBufferRTs[3] != null)
                {
                    m_GBufferRTs[3].Release();
                    CoreUtils.Destroy(m_GBufferRTs[3]);
                }
            }
            else
            {
                ReleaseGBufferResources();
                m_GBufferW = w;
                m_GBufferH = h;
                m_GBufferOctNormals = accurateGbufferNormals;
            }

            for (int i = reuse ? 3 : 0; i < 4; i++)
            {
                GraphicsFormat gbufFmt = DeferredLights.GetGBufferFormat(i, isHdr, accurateGbufferNormals, colorFormat);
                var gbufDesc = new RenderTextureDescriptor(w, h, gbufFmt, GraphicsFormat.None)
                {
                    useMipMap = false,
                    autoGenerateMips = false,
                    msaaSamples = 1,
                };
                m_GBufferRTs[i] = new RenderTexture(gbufDesc)
                {
                    name = "_GBuffer" + i,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                m_GBufferRTs[i].Create();
                m_GBufferIds[i] = new RenderTargetIdentifier(m_GBufferRTs[i]);
            }

            if (reuse) return true;
            var depthDesc = new RenderTextureDescriptor(w, h, GraphicsFormat.None, GraphicsFormat.D24_UNorm_S8_UInt)
            {
                shadowSamplingMode = ShadowSamplingMode.RawDepth,
                useMipMap = false,
                autoGenerateMips = false,
            };
            m_GBufferDepthRT = new RenderTexture(depthDesc)
            {
                name = "_DeferredDepthTexture",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            m_GBufferDepthRT.Create();
            return true;
        }

        private void ReleaseGBufferResources()
        {
            for (int i = 0; i < 4; i++)
            {
                if (m_GBufferRTs[i] != null)
                {
                    m_GBufferRTs[i].Release();
                    CoreUtils.Destroy(m_GBufferRTs[i]);
                    m_GBufferRTs[i] = null;
                }
            }
            if (m_OtherGBufferColor != null)
            {
                m_OtherGBufferColor.Release();
                CoreUtils.Destroy(m_OtherGBufferColor);
                m_OtherGBufferColor = null;
            }
            if (m_GBufferDepthRT != null)
            {
                m_GBufferDepthRT.Release();
                CoreUtils.Destroy(m_GBufferDepthRT);
                m_GBufferDepthRT = null;
            }
            m_GBufferW = 0;
            m_GBufferH = 0;
        }

        private static Matrix4x4 ComputeShadowWorldToTexMatrix(Matrix4x4 proj, Matrix4x4 view, float offsetX, float offsetY, float scaleX, float scaleY)
        {
            if (SystemInfo.usesReversedZBuffer)
            {
                proj.m20 = -proj.m20;
                proj.m21 = -proj.m21;
                proj.m22 = -proj.m22;
                proj.m23 = -proj.m23;
            }
            Matrix4x4 worldToShadow = proj * view;
            var textureScaleAndBias = Matrix4x4.identity;
            textureScaleAndBias.m00 = 0.5f * scaleX;
            textureScaleAndBias.m11 = 0.5f * scaleY;
            textureScaleAndBias.m22 = 0.5f;
            textureScaleAndBias.m03 = 0.5f * scaleX + offsetX;
            textureScaleAndBias.m13 = 0.5f * scaleY + offsetY;
            textureScaleAndBias.m23 = 0.5f;
            return textureScaleAndBias * worldToShadow;
        }

        private static bool IsBakedOnlyLight(VisibleLight vl)
        {
            var l = vl.light;
            if (l == null)
                return false;
            if (l.bakingOutput.lightmapBakeType == LightmapBakeType.Baked)
                return true;
            #if UNITY_EDITOR
            if (l.lightmapBakeType == LightmapBakeType.Baked)
                return true;
            #endif
            return false;
        }

        private int FindMainLightIndex(NativeArray<VisibleLight> visibleLights)
        {
            int bestIdx = -1;
            float bestIntensity = -1f;
            for (int i = 0; i < visibleLights.Length; i++)
            {
                var vl = visibleLights[i];
                if (vl.lightType == LightType.Directional && !IsBakedOnlyLight(vl))
                {
                    var l = vl.light;
                    float inten = l != null ? l.intensity : 1f;
                    if (inten > bestIntensity)
                    {
                        bestIntensity = inten;
                        bestIdx = i;
                    }
                }
            }
            return bestIdx;
        }

        private static int GetShadowFilterQuality(UniversalRenderPipelineAsset asset, Light light, UniversalAdditionalLightData extra)
        {
            if (asset == null || !asset.supportsSoftShadows || light == null || light.shadows != LightShadows.Soft)
                return 0;
            var quality = asset.softShadowQuality;
            if (extra != null && extra.softShadowQuality != SoftShadowQuality.UsePipelineSettings)
                quality = extra.softShadowQuality;
            return quality == SoftShadowQuality.Low || quality == SoftShadowQuality.High
                ? (int)quality : (int)SoftShadowQuality.Medium;
        }

        private static MixedLightingSetup DetectMixedLightingSetup(NativeArray<VisibleLight> visibleLights)
        {
            for (int i = 0; i < visibleLights.Length; i++)
            {
                var l = visibleLights[i].light;
                if (l == null || l.shadows == LightShadows.None)
                    continue;
                var bo = l.bakingOutput;
                if (bo.lightmapBakeType == LightmapBakeType.Mixed)
                {
                    if (bo.mixedLightingMode == MixedLightingMode.Shadowmask)
                        return MixedLightingSetup.ShadowMask;
                    if (bo.mixedLightingMode == MixedLightingMode.Subtractive)
                        return MixedLightingSetup.Subtractive;
                }
            }
            return MixedLightingSetup.None;
        }

        // Keep frame data indexed by the original culling result, before
        // additional lights are sorted and assigned their shadow atlas slots.
        private readonly List<Vector4> m_ShadowBias = new List<Vector4>(MaxAdditionalLights + 1);
        private readonly List<int> m_ShadowResolution = new List<int>(MaxAdditionalLights + 1);

        private void PrepareShadowData(UniversalShadowData shadows, UniversalRenderPipelineAsset asset,
            Camera camera, UniversalAdditionalCameraData camData, NativeArray<VisibleLight> lights)
        {
            shadows.Reset();
            if (asset == null) return;

            bool enabled = camData == null || camData.renderShadows;
            shadows.supportsMainLightShadows = enabled && asset.supportsMainLightShadows;
            shadows.supportsAdditionalLightShadows = enabled && asset.supportsAdditionalLightShadows;
            shadows.supportsSoftShadows = enabled && asset.supportsSoftShadows;
            shadows.shadowmapDepthBufferBits = 16;
            shadows.mainLightShadowmapWidth = shadows.mainLightShadowmapHeight = asset.mainLightShadowmapResolution;
            int atlas = DynamicPunctualShadowAtlasPacker.RoundDownPow2(asset.additionalLightsShadowmapResolution,
                256, Mathf.Min(4096, Mathf.Max(256, SystemInfo.maxTextureSize)));
            shadows.additionalLightsShadowmapWidth = shadows.additionalLightsShadowmapHeight = atlas;
            int count = camera.orthographic ? 1 : Mathf.Clamp(asset.shadowCascadeCount, 1, 4);
            shadows.mainLightShadowCascadesCount = count;
            shadows.mainLightShadowCascadeBorder = asset.cascadeBorder;
            shadows.mainLightShadowCascadesSplit = count == 2 ? new Vector3(asset.cascade2Split, 0f, 0f)
                : count == 3 ? new Vector3(asset.cascade3Split.x, asset.cascade3Split.y, 0f) : asset.cascade4Split;

            m_ShadowBias.Clear();
            m_ShadowResolution.Clear();
            for (int i = 0; i < lights.Length; ++i)
            {
                var visible = lights[i];
                var light = visible.light;
                UniversalAdditionalLightData extra = null;
                if (light != null) light.TryGetComponent(out extra);
                bool custom = extra != null && !extra.usePipelineSettings;
                m_ShadowBias.Add(custom ? new Vector4(light.shadowBias, light.shadowNormalBias, 0f, 0f)
                    : new Vector4(asset.shadowDepthBias, asset.shadowNormalBias, 0f, 0f));
                m_ShadowResolution.Add(visible.lightType == LightType.Directional ? shadows.mainLightShadowmapWidth
                    : DynamicPunctualShadowAtlasPacker.ResolveLightRequestedTileSize(asset, light, extra, atlas));
            }
            shadows.bias = m_ShadowBias;
            shadows.resolution = m_ShadowResolution;
        }

        private void SetupLightsAndShadows(
            ScriptableRenderContext context,
            CommandBuffer cmd,
            UniversalRenderPipelineAsset asset,
            Camera camera,
            ref CullingResults cullResults,
            RenderingMode actualMode,
            UniversalShadowData shadows,
            out int mainLightIndex)
        {
            var visibleLights = cullResults.visibleLights;
            mainLightIndex = FindMainLightIndex(visibleLights);

            // Preserve FrameBuilder's unity_SHAr..C and unity_AmbientSky/Equator/Ground.
            // _GlossyEnvironmentColor equals the L0 DC hemispherical irradiance of RenderSettings.ambientProbe
            // scaled by RenderSettings.reflectionIntensity (SPEC_PROTOCOLS_ADDENDUM.md §2.4).
            // Averaging the 6 cardinal evaluations cancels all L1/L2 terms identically with 0 B allocation.
            float reflIntensity = Mathf.Max(0f, RenderSettings.reflectionIntensity);
            var probe = RenderSettings.ambientProbe;
            probe.Evaluate(s_CardinalDirs, s_CardinalEvalBuf);
            float dcR = 0f, dcG = 0f, dcB = 0f;
            for (int d = 0; d < 6; d++)
            {
                dcR += s_CardinalEvalBuf[d].r;
                dcG += s_CardinalEvalBuf[d].g;
                dcB += s_CardinalEvalBuf[d].b;
            }
            dcR *= (1f / 6f);
            dcG *= (1f / 6f);
            dcB *= (1f / 6f);
            if (dcR + dcG + dcB <= 1e-6f)
            {
                Color ambientColor = RenderSettings.ambientMode == AmbientMode.Flat
                    ? RenderSettings.ambientLight
                    : RenderSettings.ambientSkyColor;
                Color ambientLinear = QualitySettings.activeColorSpace == ColorSpace.Linear ? ambientColor.linear : ambientColor;
                dcR = ambientLinear.r;
                dcG = ambientLinear.g;
                dcB = ambientLinear.b;
            }
            cmd.SetGlobalVector(s_GlossyEnvColorId, new Vector4(dcR * reflIntensity, dcG * reflIntensity, dcB * reflIntensity, 1f));

            var sky = ReflectionProbe.defaultTexture;
            if (sky != null)
                cmd.SetGlobalTexture(s_GlossyCubeId, sky);
            cmd.SetGlobalVector(s_GlossyDecodeId, sky != null ? ReflectionProbe.defaultTextureHDRDecodeValues : Vector4.zero);

            // Main directional light
            bool shadowsRendered = false;
            // 6000.0.71f1 shadow globals use a linear ramp in squared camera
            // distance. A zero-width border selects the measured hard cutoff.
            float distance = asset != null ? Mathf.Min(asset.shadowDistance, camera.farClipPlane) : 0f;
            float end = distance * distance;
            float border = Mathf.Clamp01(shadows.mainLightShadowCascadeBorder);
            float start = (1f - border) * (1f - border) * end;
            bool hardCutoff = border < 1e-4f || end <= start;
            float fadeScale = hardCutoff ? 1000f : 1f / (end - start);
            float fadeOffset = -(hardCutoff ? end : start) * fadeScale;
            cmd.SetGlobalVector(s_AddShadowFadeId, new Vector4(fadeScale, fadeOffset, 0f, 0f));
            bool softShadows = false;
            if (mainLightIndex >= 0)
            {
                var mainVl = visibleLights[mainLightIndex];
                Matrix4x4 l2w = mainVl.localToWorldMatrix;
                Vector3 dirToLight = new Vector3(-l2w.m02, -l2w.m12, -l2w.m22).normalized;
                cmd.SetGlobalVector(s_MainLightPosId, new Vector4(dirToLight.x, dirToLight.y, dirToLight.z, 0f));
                cmd.SetGlobalVector(s_MainLightColorId, mainVl.finalColor);
                cmd.SetGlobalVector(s_MainLightOccProbesId, new Vector4(0f, 0f, 0f, 0f));
                cmd.SetGlobalFloat(s_MainLightLayerMaskId, 1f);

                var mainLight = mainVl.light;
                bool allowShadows = shadows.supportsMainLightShadows
                    && mainLight != null && mainLight.shadows != LightShadows.None
                    && mainLight.shadowStrength > 0f;

                if (allowShadows && cullResults.GetShadowCasterBounds(mainLightIndex, out _))
                {
                    int res = shadows.mainLightShadowmapWidth;
                    int cascadeCount = shadows.mainLightShadowCascadesCount;
                    int tileRes = cascadeCount > 1 ? (res >> 1) : res;
                    Vector3 splitRatios = shadows.mainLightShadowCascadesSplit;

                    var shadowRT = EnsureShadowMap(res, cascadeCount);
                    int height = shadowRT.height;
                    cmd.SetRenderTarget(shadowRT);
                    cmd.SetViewport(new Rect(0, 0, res, height));
                    cmd.ClearRenderTarget(true, false, Color.black);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();

                    for (int i = 0; i < 5; i++) m_MainLightShadowMatrices[i] = Matrix4x4.zero;
                    for (int i = 0; i < 4; i++) m_CascadeSplitSpheres[i] = Vector4.zero;

                    mainLight.TryGetComponent<UniversalAdditionalLightData>(out var mainUldBias);
                    float mainSoftScale = asset.supportsSoftShadows && mainLight.shadows == LightShadows.Soft
                        ? ShadowUtils.CasterKernelRadius(LightType.Directional, mainUldBias, asset) : 1f;
                    Vector4 mainBias = shadows.bias[mainLightIndex];
                    cmd.DisableShaderKeyword(ShaderKeywordStrings.CastingPunctualLightShadow);
                    cmd.SetGlobalVector(s_LightDirectionId, new Vector4(dirToLight.x, dirToLight.y, dirToLight.z, 0f));

                    bool anySplitValid = false;
                    for (int c = 0; c < cascadeCount; c++)
                    {
                        if (!cullResults.ComputeDirectionalShadowMatricesAndCullingPrimitives(
                            mainLightIndex, c, cascadeCount, splitRatios, tileRes, mainLight.shadowNearPlane,
                            out Matrix4x4 viewMat, out Matrix4x4 projMat, out ShadowSplitData splitData))
                        {
                            continue;
                        }

                        anySplitValid = true;
                        int tileX = (c % 2) * tileRes;
                        int tileY = (c / 2) * tileRes;
                        float scaleX = (float)tileRes / res;
                        float scaleY = (float)tileRes / height;
                        float offsetX = (float)tileX / res;
                        float offsetY = (float)tileY / height;

                        Vector4 shadowBias = ShadowUtils.ComputeShadowBias(
                            ref mainVl, mainBias.x, mainBias.y, mainSoftScale, projMat, tileRes);

                        cmd.SetGlobalDepthBias(1.0f, 2.5f);
                        cmd.SetViewport(new Rect(tileX, tileY, tileRes, tileRes));
                        cmd.SetViewProjectionMatrices(viewMat, projMat);
                        cmd.SetGlobalVector(s_ShadowBiasId, shadowBias);
                        context.ExecuteCommandBuffer(cmd);
                        cmd.Clear();

                        var shadowSettings = new ShadowDrawingSettings(cullResults, mainLightIndex)
                        {
                            splitData = splitData,
                            useRenderingLayerMaskTest = false,
                        };
                        context.DrawShadows(ref shadowSettings);
                        cmd.SetGlobalDepthBias(0.0f, 0.0f);
                        context.ExecuteCommandBuffer(cmd);
                        cmd.Clear();

                        m_MainLightShadowMatrices[c] = ComputeShadowWorldToTexMatrix(projMat, viewMat, offsetX, offsetY, scaleX, scaleY);
                        m_CascadeSplitSpheres[c] = splitData.cullingSphere;
                    }

                    if (anySplitValid)
                    {
                        shadowsRendered = true;
                        softShadows = asset.supportsSoftShadows && mainLight.shadows == LightShadows.Soft;
                        float invRes = 1f / res;
                        cmd.SetGlobalTexture(s_MainLightShadowmapId, shadowRT);
                        cmd.SetGlobalMatrixArray(s_MainLightWorldToShadowId, m_MainLightShadowMatrices);
                        cmd.SetGlobalVector(s_CascadeSplit0Id, m_CascadeSplitSpheres[0]);
                        cmd.SetGlobalVector(s_CascadeSplit1Id, m_CascadeSplitSpheres[1]);
                        cmd.SetGlobalVector(s_CascadeSplit2Id, m_CascadeSplitSpheres[2]);
                        cmd.SetGlobalVector(s_CascadeSplit3Id, m_CascadeSplitSpheres[3]);
                        cmd.SetGlobalVector(s_CascadeRadiiId, new Vector4(
                            m_CascadeSplitSpheres[0].w * m_CascadeSplitSpheres[0].w,
                            m_CascadeSplitSpheres[1].w * m_CascadeSplitSpheres[1].w,
                            m_CascadeSplitSpheres[2].w * m_CascadeSplitSpheres[2].w,
                            m_CascadeSplitSpheres[3].w * m_CascadeSplitSpheres[3].w));
                        cmd.SetGlobalVector(s_MainLightShadowParamsId, new Vector4(mainLight.shadowStrength,
                            GetShadowFilterQuality(asset, mainLight, mainUldBias), fadeScale, fadeOffset));
                        cmd.SetGlobalVector(s_MainLightShadowmapSizeId, new Vector4(invRes, 1f / height, res, height));
                    }
                }
            }
            else
            {
                cmd.SetGlobalVector(s_MainLightPosId, new Vector4(0f, 0f, 1f, 0f));
                cmd.SetGlobalVector(s_MainLightColorId, Vector4.zero);
            }

            Color subShadow = QualitySettings.activeColorSpace == ColorSpace.Linear
                ? RenderSettings.subtractiveShadowColor.linear
                : RenderSettings.subtractiveShadowColor;
            cmd.SetGlobalVector(s_SubtractiveShadowColorId, new Vector4(subShadow.r, subShadow.g, subShadow.b, subShadow.a));

            if (shadowsRendered)
            {
                if (!camera.orthographic && asset != null && asset.shadowCascadeCount > 1)
                {
                    cmd.DisableShaderKeyword(ShaderKeywordStrings.MainLightShadows);
                    cmd.EnableShaderKeyword(ShaderKeywordStrings.MainLightShadowCascades);
                }
                else
                {
                    cmd.EnableShaderKeyword(ShaderKeywordStrings.MainLightShadows);
                    cmd.DisableShaderKeyword(ShaderKeywordStrings.MainLightShadowCascades);
                }
                if (softShadows)
                    cmd.EnableShaderKeyword(ShaderKeywordStrings.SoftShadows);
                else
                    cmd.DisableShaderKeyword(ShaderKeywordStrings.SoftShadows);
            }
            else if (shadows.supportsMainLightShadows)
            {
                // Empty main-light shadowmap mode (matches URP MainLightShadowCasterPass when no realtime
                // directional caster is visible): keep _MAIN_LIGHT_SHADOWS active with zero shadow strength.
                cmd.SetGlobalTexture(s_MainLightShadowmapId, Texture2D.whiteTexture);
                cmd.EnableShaderKeyword(ShaderKeywordStrings.MainLightShadows);
                cmd.DisableShaderKeyword(ShaderKeywordStrings.MainLightShadowCascades);
                cmd.DisableShaderKeyword(ShaderKeywordStrings.SoftShadows);
                cmd.SetGlobalVector(s_MainLightShadowParamsId, Vector4.zero);
            }
            else
            {
                cmd.DisableShaderKeyword(ShaderKeywordStrings.MainLightShadows);
                cmd.DisableShaderKeyword(ShaderKeywordStrings.MainLightShadowCascades);
                cmd.DisableShaderKeyword(ShaderKeywordStrings.SoftShadows);
                cmd.SetGlobalVector(s_MainLightShadowParamsId, Vector4.zero);
            }

            // Additional lights (Point & Spot) + per-object light index map + 4096px dynamic punctual shadow atlas
            bool isForwardPlus = actualMode == RenderingMode.ForwardPlus;
            int addCount = 0;
            for (int i = 0; i < visibleLights.Length && addCount < MaxAdditionalLights; i++)
            {
                if (i == mainLightIndex) continue;
                var vl = visibleLights[i];
                if (vl.lightType == LightType.Directional) continue;
                if (IsBakedOnlyLight(vl)) continue;
                UniversalRenderPipeline.InitializeLightConstants_Common(
                    visibleLights, i,
                    out m_AddLightPositions[addCount],
                    out m_AddLightColors[addCount],
                    out m_AddLightAttenuations[addCount],
                    out m_AddLightSpotDirs[addCount],
                    out m_AddLightOcclusionProbes[addCount]);
                m_AddLightVisIndices[addCount] = i;
                m_AddShadowParams[addCount] = new Vector4(0f, 0f, 0f, -1f);
                m_LightFirstSlice[addCount] = -1;
                m_LightSliceCount[addCount] = 0;
                addCount++;
            }
            m_LastAddLightCount = addCount;

            // SPEC_V8_3D §1.2.1: Setup per-object light index map so unity_LightData & unity_LightIndices
            // cull additional lights per renderer in Forward, ForwardOnly (e.g. ToonShader), and Transparent passes.
            if (addCount > 0 && !isForwardPlus)
            {
                var lightIndexMap = cullResults.GetLightIndexMap(Allocator.Temp);
                try
                {
                    for (int i = 0; i < lightIndexMap.Length; i++)
                        lightIndexMap[i] = -1;
                    for (int a = 0; a < addCount; a++)
                    {
                        int visIdx = m_AddLightVisIndices[a];
                        if (visIdx >= 0 && visIdx < lightIndexMap.Length)
                            lightIndexMap[visIdx] = a;
                    }
                    cullResults.SetLightIndexMap(lightIndexMap);
                }
                finally
                {
                    lightIndexMap.Dispose();
                }
            }

            // SPEC_V8_3D §1.3: Dynamic 4096px power-of-two punctual shadow atlas (>24 slices, automatic resolution halving)
            bool addShadowsRendered = false;
            bool anySoftAddShadow = false;
            LastAdditionalShadowSliceCount = 0;
            LastAdditionalShadowAtlasResolution = 0;
            LastAdditionalShadowDownscaled = false;
            if (addCount > 0 && shadows.supportsAdditionalLightShadows)
            {
                int atlasRes = shadows.additionalLightsShadowmapWidth;
                int totalSlices = 0;
                for (int a = 0; a < addCount && totalSlices < MaxAdditionalShadowSlices; a++)
                {
                    int visIdx = m_AddLightVisIndices[a];
                    var vl = visibleLights[visIdx];
                    var light = vl.light;
                    if (light == null || light.shadows == LightShadows.None || light.shadowStrength <= 0.001f)
                        continue;
                    if (vl.lightType != LightType.Spot && vl.lightType != LightType.Point)
                        continue;
                    if (!cullResults.GetShadowCasterBounds(visIdx, out _))
                        continue;

                    int neededSlices = vl.lightType == LightType.Point ? 6 : 1;
                    if (totalSlices + neededSlices > MaxAdditionalShadowSlices)
                        continue;

                    int reqTile = shadows.resolution[visIdx];
                    m_LightFirstSlice[a] = totalSlices;
                    m_LightSliceCount[a] = neededSlices;
                    for (int s = 0; s < neededSlices; s++)
                        m_ShadowAtlasPacker.SetSliceRequest(totalSlices + s, reqTile);
                    totalSlices += neededSlices;
                }

                if (totalSlices > 0)
                {
                    int placedSlices = m_ShadowAtlasPacker.Pack(totalSlices, atlasRes);
                    LastAdditionalShadowAtlasResolution = atlasRes;
                    LastAdditionalShadowDownscaled = m_ShadowAtlasPacker.WasDownscaled;

                    var placedRects = m_ShadowAtlasPacker.PlacedRects;
                    RenderTexture addShadowRT = null;
                    float invAtlas = 1f / atlasRes;
                    int renderedSliceCount = 0;

                    for (int a = 0; a < addCount; a++)
                    {
                        int firstSlice = m_LightFirstSlice[a];
                        int sliceCnt = m_LightSliceCount[a];
                        if (firstSlice < 0 || sliceCnt <= 0)
                            continue;

                        int visIdx = m_AddLightVisIndices[a];
                        var vl = visibleLights[visIdx];
                        var light = vl.light;

                        if (addShadowRT == null)
                        {
                            addShadowRT = EnsureAdditionalShadowMap(atlasRes);
                            cmd.EnableShaderKeyword(ShaderKeywordStrings.CastingPunctualLightShadow);
                            cmd.SetRenderTarget(addShadowRT);
                            cmd.SetViewport(new Rect(0, 0, atlasRes, atlasRes));
                            cmd.ClearRenderTarget(true, false, Color.black);
                            context.ExecuteCommandBuffer(cmd);
                            cmd.Clear();
                        }

                        bool lightRenderedAnySlice = false;
                        light.TryGetComponent<UniversalAdditionalLightData>(out var uldBias);
                        int filterQuality = GetShadowFilterQuality(asset, light, uldBias);
                        float punctualSoftScale = filterQuality == 0 ? 1f
                            : ShadowUtils.CasterKernelRadius(vl.lightType, uldBias, asset);
                        Vector4 rawBias = shadows.bias[visIdx];

                        if (vl.lightType == LightType.Spot)
                        {
                            var rect = placedRects[firstSlice];
                            if (rect.size > 0 && cullResults.ComputeSpotShadowMatricesAndCullingPrimitives(visIdx, out Matrix4x4 sView, out Matrix4x4 sProj, out ShadowSplitData sSplit))
                            {
                                int tx = rect.x;
                                int ty = rect.y;
                                int tileRes = rect.size;
                                float scaleX = (float)tileRes / atlasRes;
                                float scaleY = (float)tileRes / atlasRes;
                                float offX = (float)tx / atlasRes;
                                float offY = (float)ty / atlasRes;

                                Vector4 spotBias = ShadowUtils.ComputeShadowBias(
                                    ref vl, rawBias.x, rawBias.y, punctualSoftScale, sProj, tileRes);

                                Vector3 spotDir = new Vector3(-vl.localToWorldMatrix.m02, -vl.localToWorldMatrix.m12, -vl.localToWorldMatrix.m22).normalized;
                                Vector4 spotPos = vl.localToWorldMatrix.GetColumn(3);
                                cmd.SetGlobalDepthBias(1.0f, 2.5f);
                                cmd.SetViewport(new Rect(tx, ty, tileRes, tileRes));
                                cmd.SetViewProjectionMatrices(sView, sProj);
                                cmd.SetGlobalVector(s_ShadowBiasId, spotBias);
                                cmd.SetGlobalVector(s_LightDirectionId, new Vector4(spotDir.x, spotDir.y, spotDir.z, 0f));
                                cmd.SetGlobalVector(s_LightPositionId, new Vector4(spotPos.x, spotPos.y, spotPos.z, 1f));
                                context.ExecuteCommandBuffer(cmd);
                                cmd.Clear();

                                var sSettings = new ShadowDrawingSettings(cullResults, visIdx) { splitData = sSplit, useRenderingLayerMaskTest = false };
                                context.DrawShadows(ref sSettings);
                                cmd.SetGlobalDepthBias(0.0f, 0.0f);
                                context.ExecuteCommandBuffer(cmd);
                                cmd.Clear();

                                m_AddWorldToShadow[firstSlice] = ComputeShadowWorldToTexMatrix(sProj, sView, offX, offY, scaleX, scaleY);
                                m_AddShadowBounds[firstSlice] = new Vector4(offX + invAtlas, offY + invAtlas, offX + scaleX - invAtlas, offY + scaleY - invAtlas);
                                lightRenderedAnySlice = true;
                                renderedSliceCount++;
                            }
                        }
                        else
                        {
                            cmd.SetInvertCulling(true);
                            context.ExecuteCommandBuffer(cmd);
                            cmd.Clear();
                            for (int face = 0; face < 6; face++)
                            {
                                int slice = firstSlice + face;
                                var rect = placedRects[slice];
                                int tileRes = rect.size;
                                if (tileRes > 0)
                                {
                                    float ptFovBias = ShadowUtils.PointShadowFovBias(tileRes, filterQuality != 0);
                                    if (cullResults.ComputePointShadowMatricesAndCullingPrimitives(visIdx, (CubemapFace)face, ptFovBias, out Matrix4x4 pView, out Matrix4x4 pProj, out ShadowSplitData pSplit))
                                    {
                                        int tx = rect.x;
                                        int ty = rect.y;
                                        float scaleX = (float)tileRes / atlasRes;
                                        float scaleY = (float)tileRes / atlasRes;
                                        float offX = (float)tx / atlasRes;
                                        float offY = (float)ty / atlasRes;

                                        Vector4 ptBias = ShadowUtils.ComputeShadowBias(
                                            ref vl, rawBias.x, rawBias.y, punctualSoftScale, pProj, tileRes, ptFovBias);
                                        Vector4 ptPos = vl.localToWorldMatrix.GetColumn(3);
                                        Vector3 ptDir = new Vector3(-vl.localToWorldMatrix.m02, -vl.localToWorldMatrix.m12, -vl.localToWorldMatrix.m22).normalized;

                                        cmd.SetGlobalDepthBias(1.0f, 2.5f);
                                        cmd.SetViewport(new Rect(tx, ty, tileRes, tileRes));
                                        cmd.SetViewProjectionMatrices(pView, pProj);
                                        cmd.SetGlobalVector(s_ShadowBiasId, ptBias);
                                        cmd.SetGlobalVector(s_LightPositionId, new Vector4(ptPos.x, ptPos.y, ptPos.z, 1f));
                                        cmd.SetGlobalVector(s_LightDirectionId, new Vector4(ptDir.x, ptDir.y, ptDir.z, 0f));
                                        context.ExecuteCommandBuffer(cmd);
                                        cmd.Clear();

                                        var pSettings = new ShadowDrawingSettings(cullResults, visIdx) { splitData = pSplit, useRenderingLayerMaskTest = false };
                                        context.DrawShadows(ref pSettings);
                                        cmd.SetGlobalDepthBias(0.0f, 0.0f);
                                        context.ExecuteCommandBuffer(cmd);
                                        cmd.Clear();

                                        m_AddWorldToShadow[slice] = ComputeShadowWorldToTexMatrix(pProj, pView, offX, offY, scaleX, scaleY);
                                        m_AddShadowBounds[slice] = new Vector4(offX + invAtlas * 0.5f, offY + invAtlas * 0.5f, offX + scaleX - invAtlas * 0.5f, offY + scaleY - invAtlas * 0.5f);
                                        lightRenderedAnySlice = true;
                                        renderedSliceCount++;
                                        continue;
                                    }
                                }
                                m_AddWorldToShadow[slice] = Matrix4x4.zero;
                                m_AddShadowBounds[slice] = Vector4.zero;
                            }
                            cmd.SetInvertCulling(false);
                            context.ExecuteCommandBuffer(cmd);
                            cmd.Clear();
                        }

                        if (lightRenderedAnySlice)
                        {
                            anySoftAddShadow |= filterQuality != 0;
                            m_AddShadowParams[a] = new Vector4(light.shadowStrength, filterQuality, vl.lightType == LightType.Point ? 1f : 0f, firstSlice);
                            addShadowsRendered = true;
                        }
                    }

                    LastAdditionalShadowSliceCount = renderedSliceCount;

                    if (addShadowRT != null)
                        cmd.DisableShaderKeyword(ShaderKeywordStrings.CastingPunctualLightShadow);

                    if (addShadowsRendered && addShadowRT != null)
                    {
                        cmd.SetGlobalTexture(s_AddLightShadowmapId, addShadowRT);
                        cmd.SetGlobalMatrixArray(s_AddLightWorldToShadowId, m_AddWorldToShadow);
                        cmd.SetGlobalVectorArray(s_AddShadowParamsId, m_AddShadowParams);
                        cmd.SetGlobalVectorArray(s_AddShadowBoundsId, m_AddShadowBounds);
                        cmd.SetGlobalVector(s_AddShadowmapSizeId, new Vector4(invAtlas, invAtlas, atlasRes, atlasRes));
                        cmd.EnableShaderKeyword(ShaderKeywordStrings.AdditionalLightShadows);
                        if (anySoftAddShadow)
                            cmd.EnableShaderKeyword(ShaderKeywordStrings.SoftShadows);
                    }
                }
            }
            if (!addShadowsRendered)
            {
                cmd.DisableShaderKeyword(ShaderKeywordStrings.AdditionalLightShadows);
            }

            if (asset != null && asset.reflectionProbeBlending)
                cmd.EnableShaderKeyword(ShaderKeywordStrings.ReflectionProbeBlending);
            else
                cmd.DisableShaderKeyword(ShaderKeywordStrings.ReflectionProbeBlending);

            if (asset != null && asset.reflectionProbeBoxProjection)
                cmd.EnableShaderKeyword(ShaderKeywordStrings.ReflectionProbeBoxProjection);
            else
                cmd.DisableShaderKeyword(ShaderKeywordStrings.ReflectionProbeBoxProjection);

            int maxPerObject = asset != null ? Mathf.Clamp(asset.maxAdditionalLightsCount, 0, UniversalRenderPipeline.maxPerObjectLights) : 4;
            if (isForwardPlus)
            {
                cmd.SetGlobalVector(s_AddLightsCountId, new Vector4(0f, addCount, 0f, 0f));
                m_ReflectionProbeManager.UpdateGpuData(cmd, ref cullResults);
            }
            else
            {
                cmd.SetGlobalVector(s_AddLightsCountId, addCount > 0 ? new Vector4(maxPerObject, addCount, 0f, 0f) : Vector4.zero);
            }

            if (addCount > 0)
            {
                cmd.SetGlobalVectorArray(s_AddLightsPosId, m_AddLightPositions);
                cmd.SetGlobalVectorArray(s_AddLightsColorId, m_AddLightColors);
                cmd.SetGlobalVectorArray(s_AddLightsAttenId, m_AddLightAttenuations);
                cmd.SetGlobalVectorArray(s_AddLightsSpotDirId, m_AddLightSpotDirs);
                cmd.SetGlobalVectorArray(s_AddLightsOccProbesId, m_AddLightOcclusionProbes);
                cmd.EnableShaderKeyword(ShaderKeywordStrings.AdditionalLightsPixel);
            }
            else
            {
                cmd.DisableShaderKeyword(ShaderKeywordStrings.AdditionalLightsPixel);
            }

            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        private RenderTexture RenderDepthPrepass(ScriptableRenderContext context, CommandBuffer cmd, Camera camera, ref CullingResults cullResults, int width, int height)
        {
            var depthRT = EnsureCameraDepthRT(width, height);
            context.SetupCameraProperties(camera);
            SetCurrentShaderTimeValues(cmd);
            cmd.SetRenderTarget(depthRT);
            cmd.SetViewport(new Rect(0, 0, depthRT.width, depthRT.height));
            cmd.ClearRenderTarget(true, false, Color.black);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            var sort = new SortingSettings(camera) { criteria = SortingCriteria.CommonOpaque };
            var draw = new DrawingSettings(s_DepthOnlyTag, sort) { enableInstancing = true };
            var filter = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask);
            context.DrawRenderers(cullResults, ref draw, ref filter);

            cmd.SetGlobalTexture(s_CameraDepthTexId, depthRT);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
            return depthRT;
        }

        internal override void RenderCameraInternal(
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
            // Do not clear m_ActiveRenderPassQueue here: user scripts enqueue passes in RenderPipelineManager.beginCameraRendering.
            // Queue is cleared after AfterRendering passes complete (UniversalRenderPipeline.RenderCameraStack / non-deferred end).
            m_ActiveSSAOPass = null;

            // Reset SSAO, APV, Forward+, GBuffer oct normals, and deterministic shader time at start of camera render
            SetCurrentShaderTimeValues(cmd);
            cmd.DisableShaderKeyword(ShaderKeywordStrings.ScreenSpaceOcclusion);
            cmd.DisableShaderKeyword(k_KwProbeVolumesL1);
            cmd.DisableShaderKeyword(k_KwProbeVolumesL2);
            cmd.DisableShaderKeyword(k_KwUseLegacyLightmaps);
            cmd.DisableShaderKeyword(k_KwForwardPlus);
            cmd.DisableShaderKeyword(k_KwGBufferNormalsOct);
            cmd.DisableShaderKeyword(ShaderKeywordStrings.RenderPassEnabled);
            cmd.SetGlobalTexture(s_ScreenSpaceOccTexId, Texture2D.whiteTexture);
            cmd.SetGlobalVector(s_AmbientOccParamId, Vector4.zero);

            VolumeStack volStack = (camData != null && camData.volumeStack != null) ? camData.volumeStack : VolumeManager.instance.stack;
            ProbeVolumesOptions apvOptions = volStack != null ? volStack.GetComponent<ProbeVolumesOptions>() : null;

            bool supportProbeVolume = asset != null && asset.lightProbeSystem == LightProbeSystem.ProbeVolumes && SystemInfo.supportsComputeShaders;
            var probeRefVolume = ProbeReferenceVolume.instance;
            probeRefVolume.SetEnableStateFromSRP(supportProbeVolume);
            probeRefVolume.SetVertexSamplingEnabled(asset != null && (asset.shEvalMode == ShEvalMode.PerVertex || asset.shEvalMode == ShEvalMode.Mixed));
            if (supportProbeVolume && probeRefVolume.isInitialized)
            {
                probeRefVolume.PerformPendingOperations();
                if (camera.cameraType != CameraType.Reflection && camera.cameraType != CameraType.Preview)
                    probeRefVolume.UpdateCellStreaming(cmd, camera, apvOptions);
                probeRefVolume.BindAPVRuntimeResources(cmd, true);
                bool enableAPV = probeRefVolume.UpdateShaderVariablesProbeVolumes(
                    cmd,
                    apvOptions,
                    Time.frameCount,
                    asset.useRenderingLayers);
                LastEnableProbeVolumes = enableAPV ? 1 : 0;
                cmd.SetGlobalFloat(s_EnableProbeVolumesId, (float)LastEnableProbeVolumes);
                cmd.EnableShaderKeyword(asset.probeVolumeSHBands == ProbeVolumeSHBands.SphericalHarmonicsL2
                    ? k_KwProbeVolumesL2
                    : k_KwProbeVolumesL1);
                cmd.EnableShaderKeyword(k_KwUseLegacyLightmaps);
            }
            else
            {
                probeRefVolume.BindAPVRuntimeResources(cmd, false);
                LastEnableProbeVolumes = 0;
                cmd.SetGlobalFloat(s_EnableProbeVolumesId, 0f);
            }
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            var uRen = frameData.GetOrCreate<UniversalRenderingData>();
            uRen.cullResults = cullResults;
            uRen.supportsDynamicBatching = asset != null && asset.supportsDynamicBatching;
            var uCam = frameData.GetOrCreate<UniversalCameraData>();
            uCam.camera = camera;
            if (!isOverlay && uCam.baseCamera == null)
                uCam.baseCamera = camera;
            Camera sizeCam = (isOverlay && uCam.baseCamera != null) ? uCam.baseCamera : camera;
            uCam.cameraType = camera.cameraType;
            uCam.backgroundColor = camera.backgroundColor;
            uCam.targetTexture = sizeCam.targetTexture;
            uCam.isTargetFlipped = useIntermediate || sizeCam.targetTexture != null;
            uCam.worldSpaceCameraPos = camera.transform.position;
            uCam.renderType = isOverlay ? CameraRenderType.Overlay : CameraRenderType.Base;
            uCam.renderer = this;
            uCam.isHdrEnabled = asset != null && asset.supportsHDR && sizeCam.allowHDR;
            if (isOverlay)
                uCam.antialiasing = camData != null ? camData.antialiasing : AntialiasingMode.None;
            uCam.antialiasingQuality = camData != null ? camData.antialiasingQuality : AntialiasingQuality.High;
            uCam.isDitheringEnabled = camData != null && camData.dithering;
            uCam.isStopNaNEnabled = camData != null && camData.stopNaN;
            uCam.isDefaultViewport = sizeCam.rect == new Rect(0f, 0f, 1f, 1f);
            uCam.maxShadowDistance = asset != null ? Mathf.Min(asset.shadowDistance, camera.farClipPlane) : 0f;
            uCam.requiresDepthTexture = (camData != null && camData.requiresDepthTexture) || (asset != null && asset.supportsCameraDepthTexture);
            uCam.requiresOpaqueTexture = UniversalRenderPipeline.ResolveRequiresOpaqueTexture(camData, asset);
            uCam.volumeLayerMask = camData != null ? camData.volumeLayerMask : (LayerMask)1;
            uCam.volumeTrigger = (camData != null && camData.volumeTrigger != null) ? camData.volumeTrigger : camera.transform;
            uCam.resolveFinalTarget = !isOverlay;
            float effectiveScale = (useIntermediate && asset != null && sizeCam.cameraType == CameraType.Game && Mathf.Abs(1f - asset.renderScale) >= 0.05f)
                ? Mathf.Clamp(asset.renderScale, UniversalRenderPipeline.minRenderScale, UniversalRenderPipeline.maxRenderScale)
                : 1f;
            int rtW = Mathf.Max(1, Mathf.RoundToInt(sizeCam.pixelWidth * effectiveScale));
            int rtH = Mathf.Max(1, Mathf.RoundToInt(sizeCam.pixelHeight * effectiveScale));
            uCam.renderScale = effectiveScale;
            if (!isOverlay && m_UseStpMotionVectors)
                ConfigureCameraTarget(colorTarget, EnsureCopiedDepthRT(rtW, rtH));
            uCam.postProcessEnabled = uCam.postProcessEnabled || (camData != null && camData.renderPostProcessing);
            uCam.clearDepth = camData == null || camData.clearDepth;
            var uLight = frameData.GetOrCreate<UniversalLightData>();
            var shadowData = frameData.GetOrCreate<UniversalShadowData>();
            PrepareShadowData(shadowData, asset, camera, camData, cullResults.visibleLights);
            var renderingData = new RenderingData(frameData);

            // Resolve actual rendering mode BEFORE shadow/light setup (SPEC_V8_3D §1.1):
            // Fall back from Deferred to Forward when overlay, GL.wireframe, DeferredLights unavailable,
            // or IsRuntimeSupportedThisFrame() is false (OpenGLCore/GLES3, low MRT count, DX11 SM<=40).
            RenderingMode requestedMode = renderingModeRequested;
            bool accurateGbufferNormals = m_Data != null && m_Data.accurateGbufferNormals;
            if (m_DeferredLights != null)
            {
                m_DeferredLights.AccurateGbufferNormals = accurateGbufferNormals;
                m_DeferredLights.MixedLightingSetup = DetectMixedLightingSetup(cullResults.visibleLights);
                m_DeferredLights.UseRenderingLayers = asset != null && asset.useRenderingLayers;
            }
            bool useDeferred = requestedMode == RenderingMode.Deferred
                && !isOverlay
                && !GL.wireframe
                && m_DeferredLights != null
                && m_DeferredLights.IsRuntimeSupportedThisFrame()
                && EnsureGBufferResources(rtW, rtH, uCam.isHdrEnabled, accurateGbufferNormals, uCam.cameraTargetDescriptor.graphicsFormat);
            renderingModeActual = (requestedMode == RenderingMode.Deferred && !useDeferred)
                ? RenderingMode.Forward
                : requestedMode;

            bool isForwardPlus = renderingModeActual == RenderingMode.ForwardPlus;
            if (isForwardPlus)
                cmd.EnableShaderKeyword(k_KwForwardPlus);
            if (useDeferred && accurateGbufferNormals)
                cmd.EnableShaderKeyword(k_KwGBufferNormalsOct);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            AddRenderPasses(ref renderingData);
            SortPassesStable();

            // 1. BeforeRendering .. BeforeRenderingShadows
            ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, int.MinValue, (int)RenderPassEvent.BeforeRenderingShadows + 1, useRenderGraph);

            // 2. Shadow map & light setup (using resolved renderingModeActual)
            SetupLightsAndShadows(context, cmd, asset, camera, ref cullResults, renderingModeActual, shadowData, out int mainLightIndex);
            uLight.mainLightIndex = mainLightIndex;

            PerObjectData perObjLightFlags = GetPerObjectLightFlags(
                m_LastAddLightCount,
                isForwardPlus,
                asset != null && asset.reflectionProbeBlending);

            // 3. AfterRenderingShadows .. AfterRenderingPrePasses
            ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.BeforeRenderingShadows + 1, (int)RenderPassEvent.BeforeRenderingOpaques, useRenderGraph);

            PruneTemporalStates(Time.frameCount);
            bool wantsStp = !isOverlay && m_UseStpMotionVectors;
            LastCopiedDepthUsedOutputDepth = false;

            bool needsForwardNormals = !useDeferred && (
                (m_ActiveSSAOPass != null && m_ActiveSSAOPass.RequiresNormals)
                || AnyQueuedPassRequires(ScriptableRenderPassInput.Normal));
            bool needsForwardDepthPrepass = !useDeferred && (
                needsForwardNormals
                || m_ActiveSSAOPass != null
                || wantsStp
                || AnyQueuedPassRequires(ScriptableRenderPassInput.Depth)
                || (asset != null && asset.supportsCameraDepthTexture)
                || (camData != null && camData.requiresDepthTexture));

            bool primeDepth = !isOverlay && !useDeferred && CanPrimeDepth(camera, asset)
                && (depthPrimingMode == DepthPrimingMode.Forced || needsForwardDepthPrepass);
            needsForwardDepthPrepass |= primeDepth;
            RenderTexture prepassDepthRT = null;
            m_LastPrepassDepthRT = null;
            if (needsForwardNormals)
            {
                var normalsRT = RenderDepthNormalsPrepass(context, cmd, camera, ref cullResults, rtW, rtH, out prepassDepthRT);
                if (m_ActiveSSAOPass != null)
                    m_ActiveSSAOPass.ExecuteWithDepth(context, cmd, camera, prepassDepthRT, rtW, rtH, normalsRT: normalsRT, octEncodedNormals: false);
            }
            else if (needsForwardDepthPrepass)
            {
                prepassDepthRT = RenderDepthPrepass(context, cmd, camera, ref cullResults, rtW, rtH);
                if (m_ActiveSSAOPass != null)
                    m_ActiveSSAOPass.ExecuteWithDepth(context, cmd, camera, prepassDepthRT, rtW, rtH, normalsRT: null, octEncodedNormals: false);
            }
            if (primeDepth)
            {
                // Retain the rasterized depth for Equal. Sample only the copy
                // while the original is bound as a writable attachment.
                var sampledDepth = EnsureCopiedDepthRT(rtW, rtH);
                m_CopyDepthPass.ExecuteCopy(cmd, prepassDepthRT, sampledDepth, copyToDepth: true);
                cmd.SetGlobalTexture(s_CameraDepthTexId, sampledDepth);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();
                ConfigureCameraTarget(colorTarget, prepassDepthRT);
                LastCopiedDepthUsedOutputDepth = true;
            }
            // The stack can clear the raster depth on an overlay. STP must
            // sample the same base-camera depth used to compute motion.
            m_LastPrepassDepthRT = primeDepth ? m_CopiedDepthRT : prepassDepthRT;

            // 4. Bind camera properties, viewport & clear
            Rect viewport = (!useIntermediate && camera.targetTexture == null)
                ? camera.pixelRect
                : new Rect(0, 0, rtW, rtH);

            if (useDeferred)
            {
                // 4a. Deferred GBuffer Pass
                context.SetupCameraProperties(camera);
                SetCurrentShaderTimeValues(cmd);
                cmd.EnableShaderKeyword(ShaderKeywordStrings.RenderPassEnabled);
                cmd.SetRenderTarget(m_GBufferIds, m_GBufferDepthRT);
                cmd.SetViewport(new Rect(0, 0, m_GBufferW, m_GBufferH));
                cmd.ClearRenderTarget(true, true, Color.clear);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                var gbufSort = new SortingSettings(camera) { criteria = SortingCriteria.CommonOpaque };
                var gbufFilter = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask);
                if (m_ActiveSSAOPass != null || AnyQueuedPassRequires(ScriptableRenderPassInput.Normal))
                {
                    // Seed the shared depth and normal attachments for geometry
                    // shaded only in the later forward pass. A nearer G-buffer
                    // fragment will overwrite both, a farther fragment neither.
                    cmd.SetRenderTarget(m_GBufferRTs[2], m_GBufferDepthRT);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                    var normalsOnly = new DrawingSettings(s_DepthNormalsOnlyTag, gbufSort)
                    {
                        enableInstancing = true,
                        enableDynamicBatching = asset != null && asset.supportsDynamicBatching,
                    };
                    context.DrawRenderers(cullResults, ref normalsOnly, ref gbufFilter);
                    cmd.SetRenderTarget(m_GBufferIds, m_GBufferDepthRT);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }
                var gbufDraw = new DrawingSettings(s_UniversalGBufferTag, gbufSort)
                {
                    enableDynamicBatching = asset != null && asset.supportsDynamicBatching,
                    enableInstancing = true,
                    perObjectData = PerObjectData.LightProbe
                        | PerObjectData.Lightmaps
                        | PerObjectData.ShadowMask
                        | PerObjectData.OcclusionProbe
                        | PerObjectData.OcclusionProbeProxyVolume
                        | PerObjectData.ReflectionProbes
                        | PerObjectData.ReflectionProbeData
                        | PerObjectData.LightProbeProxyVolume,
                };
                context.DrawRenderers(cullResults, ref gbufDraw, ref gbufFilter);

                cmd.SetGlobalTexture(s_CameraDepthTexId, m_GBufferDepthRT);
                cmd.SetGlobalTexture(s_CameraNormalsTexId, m_GBufferRTs[2]);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                // 4a-ssao. Deferred SSAO runs after GBuffer using GBuffer depth + GBuffer2 normals (_SOURCE_DEPTH_NORMALS)
                if (m_ActiveSSAOPass != null)
                    m_ActiveSSAOPass.ExecuteWithDepth(context, cmd, camera, m_GBufferDepthRT, m_GBufferW, m_GBufferH, normalsRT: m_GBufferRTs[2], octEncodedNormals: accurateGbufferNormals);
                prepassDepthRT = m_GBufferDepthRT;
                m_LastPrepassDepthRT = m_GBufferDepthRT;

                // 4b. Bind main color target, clear & draw Skybox
                context.SetupCameraProperties(camera);
                SetCurrentShaderTimeValues(cmd);
                BindCameraTarget(cmd);
                cmd.SetViewport(viewport);
                bool clearDepth = camera.clearFlags != CameraClearFlags.Nothing;
                bool clearColor = camera.clearFlags == CameraClearFlags.SolidColor || camera.clearFlags == CameraClearFlags.Skybox;
                if (clearDepth || clearColor)
                {
                    Color bg = QualitySettings.activeColorSpace == ColorSpace.Linear ? camera.backgroundColor.linear : camera.backgroundColor;
                    cmd.ClearRenderTarget(clearDepth, clearColor, bg);
                }
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.BeforeRenderingOpaques, (int)RenderPassEvent.AfterRenderingOpaques, useRenderGraph);

                if (camera.clearFlags == CameraClearFlags.Skybox)
                    context.DrawSkybox(camera);

                // 4c. Deferred Lighting Composite Pass:
                // Pass 0 (_DIRECTIONAL): GBuffer3 GI + emission + directional main light + fog
                // Pass 1 (_POINT / _SPOT, Blend One One): every visible punctual light (no Forward maxAdditionalLights cap!)
                Matrix4x4 invVP = (camera.projectionMatrix * camera.worldToCameraMatrix).inverse;
                cmd.SetGlobalTexture(s_GBuffer0Id, m_GBufferRTs[0]);
                // The SSAO-only resolve samples the global _GBuffer1. Do not
                // overwrite it with the direct lights' material attachment.
                cmd.SetGlobalTexture(s_DeferredMaterialId, m_GBufferRTs[1]);
                cmd.SetGlobalTexture(s_GBuffer2Id, m_GBufferRTs[2]);
                cmd.SetGlobalTexture(s_GBuffer3Id, m_GBufferRTs[3]);
                cmd.SetGlobalTexture(s_DeferredDepthTexId, m_GBufferDepthRT);
                cmd.SetGlobalMatrix(s_DeferredInvVPId, invVP);
                cmd.SetGlobalFloat(s_DeferredReversedZId, SystemInfo.usesReversedZBuffer ? 1f : 0f);
                Vector3 camPosWS = camera.transform.position;
                cmd.SetGlobalVector(s_DeferredCameraPosId, new Vector4(camPosWS.x, camPosWS.y, camPosWS.z, 1f));
                var viewRow = camera.worldToCameraMatrix.GetRow(2);
                viewRow.w = camera.orthographic ? 1f : 0f;
                cmd.SetGlobalVector(s_DeferredOrthoViewId, viewRow);

                m_DeferredMat.shaderKeywords = null;
                BindCameraTarget(cmd);
                cmd.SetViewport(viewport);
                if (mainLightIndex >= 0)
                {
                    m_DeferredMat.EnableKeyword(k_KwDeferredDirectional);
                    m_DeferredMat.EnableKeyword(k_KwDeferredFirstLight);
                    m_DeferredMat.EnableKeyword(k_KwDeferredMainLight);
                    cmd.Blit(m_GBufferRTs[0], colorTarget, m_DeferredMat, 0);
                }
                else
                {
                    // SPEC_PROTOCOLS_ADDENDUM_V6.md §4.2: when zero realtime directional lights exist (e.g., baked-only
                    // directional light), NEVER enable _DIRECTIONAL or _DEFERRED_FIRST_LIGHT; run Pass 2 (SSAOOnly).
                    cmd.Blit(m_GBufferRTs[0], colorTarget, m_DeferredMat, 2);
                }
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                var visLights = cullResults.visibleLights;
                if (visLights.Length > 0)
                {
                    m_DeferredMat.DisableKeyword(k_KwDeferredDirectional);
                    m_DeferredMat.DisableKeyword(k_KwDeferredFirstLight);
                    m_DeferredMat.DisableKeyword(k_KwDeferredMainLight);
                    int nextAdditional = 0;
                    for (int li = 0; li < visLights.Length; li++)
                    {
                        if (li == mainLightIndex) continue;
                        var vl = visLights[li];
                        if (IsBakedOnlyLight(vl)) continue;
                        if (vl.lightType != LightType.Point && vl.lightType != LightType.Spot && vl.lightType != LightType.Directional)
                            continue;

                        // Both arrays are in visible-light order. Reuse the values
                        // uploaded for Forward and advance past skipped entries once.
                        while (nextAdditional < m_LastAddLightCount && m_AddLightVisIndices[nextAdditional] < li)
                            ++nextAdditional;
                        int shadowSlot = nextAdditional < m_LastAddLightCount && m_AddLightVisIndices[nextAdditional] == li
                            ? nextAdditional : -1;
                        Vector4 lPos, lColor, lAtten, lSpotDir;
                        if (shadowSlot >= 0)
                        {
                            lPos = m_AddLightPositions[shadowSlot];
                            lColor = m_AddLightColors[shadowSlot];
                            lAtten = m_AddLightAttenuations[shadowSlot];
                            lSpotDir = m_AddLightSpotDirs[shadowSlot];
                        }
                        else
                        {
                            UniversalRenderPipeline.InitializeLightConstants_Common(
                                visLights, li, out lPos, out lColor, out lAtten, out lSpotDir, out _);
                        }
                        if (lColor.x <= 1e-5f && lColor.y <= 1e-5f && lColor.z <= 1e-5f)
                            continue;

                        if (vl.lightType == LightType.Spot)
                        {
                            m_DeferredMat.DisableKeyword(k_KwDeferredPoint);
                            m_DeferredMat.EnableKeyword(k_KwDeferredSpot);
                        }
                        else if (vl.lightType == LightType.Point)
                        {
                            m_DeferredMat.DisableKeyword(k_KwDeferredSpot);
                            m_DeferredMat.EnableKeyword(k_KwDeferredPoint);
                        }
                        else
                        {
                            // Secondary directional light (Pass 1 evaluates _DeferredLightPos.w == 0 without punctual attenuation)
                            m_DeferredMat.DisableKeyword(k_KwDeferredPoint);
                            m_DeferredMat.DisableKeyword(k_KwDeferredSpot);
                        }

                        cmd.SetGlobalVector(s_DeferredLightPosId, lPos);
                        cmd.SetGlobalVector(s_DeferredLightColorId, lColor);
                        cmd.SetGlobalVector(s_DeferredLightAttenId, lAtten);
                        cmd.SetGlobalVector(s_DeferredLightSpotDirId, lSpotDir);
                        cmd.SetGlobalFloat(s_DeferredSingleLightIndexId, (float)shadowSlot);
                        BindCameraTarget(cmd);
                        cmd.SetViewport(viewport);
                        cmd.Blit(m_GBufferRTs[0], colorTarget, m_DeferredMat, 1);
                        context.ExecuteCommandBuffer(cmd);
                        cmd.Clear();
                    }
                    m_DeferredMat.DisableKeyword(k_KwDeferredPoint);
                    m_DeferredMat.DisableKeyword(k_KwDeferredSpot);
                }

                // Restore camera matrices, render target & viewport after fullscreen Blit
                context.SetupCameraProperties(camera);
                SetCurrentShaderTimeValues(cmd);
                cmd.DisableShaderKeyword(ShaderKeywordStrings.RenderPassEnabled);
                BindCameraTarget(cmd);
                cmd.SetViewport(viewport);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                // Populate colorTarget depth buffer so ForwardOnly and Transparent passes depth-test cleanly against Deferred geometry
                var depthPopulateSort = new SortingSettings(camera) { criteria = SortingCriteria.CommonOpaque };
                var depthPopulateDraw = new DrawingSettings(s_DepthOnlyTag, depthPopulateSort) { enableInstancing = true };
                var depthPopulateFilter = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask);
                context.DrawRenderers(cullResults, ref depthPopulateDraw, ref depthPopulateFilter);

                // 4d. Forward-only & unlit opaque fallback objects (materials without a UniversalGBuffer pass, e.g. ToonShader)
                var fwdOnlySort = new SortingSettings(camera) { criteria = SortingCriteria.CommonOpaque };
                var fwdOnlyDraw = new DrawingSettings(s_UniversalForwardOnlyTag, fwdOnlySort)
                {
                    enableDynamicBatching = asset != null && asset.supportsDynamicBatching,
                    enableInstancing = true,
                    perObjectData = perObjLightFlags,
                    mainLightIndex = mainLightIndex,
                };
                fwdOnlyDraw.SetShaderPassName(1, s_SrpDefaultUnlitTag);
                var fwdOnlyFilter = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask);
                context.DrawRenderers(cullResults, ref fwdOnlyDraw, ref fwdOnlyFilter);

                if (m_ActiveSSAOPass != null && m_ActiveSSAOPass.AfterOpaque)
                    m_ActiveSSAOPass.ExecuteAfterOpaqueComposite(context, cmd, colorTarget, viewport);

                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.AfterRenderingOpaques, (int)RenderPassEvent.AfterRenderingTransparents, useRenderGraph);
            }
            else
            {
                if (isOverlay)
                    viewport = UniversalRenderPipeline.SetupOverlayCameraPropertiesAndGlobals(context, cmd, uCam.baseCamera, camera, useIntermediate, rtW, rtH);
                else
                    context.SetupCameraProperties(camera);
                SetCurrentShaderTimeValues(cmd);
                BindCameraTarget(cmd);
                cmd.SetViewport(viewport);
                if (isOverlay)
                {
                    if (camData == null || camData.clearDepth)
                        cmd.ClearRenderTarget(true, false, Color.clear);
                }
                else
                {
                    bool clearDepth = !primeDepth && camera.clearFlags != CameraClearFlags.Nothing;
                    bool clearColor = camera.clearFlags == CameraClearFlags.SolidColor || camera.clearFlags == CameraClearFlags.Skybox;
                    if (clearDepth || clearColor)
                    {
                        Color bg = QualitySettings.activeColorSpace == ColorSpace.Linear ? camera.backgroundColor.linear : camera.backgroundColor;
                        cmd.ClearRenderTarget(clearDepth, clearColor, bg);
                    }
                }
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                // 5. BeforeRenderingOpaques
                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.BeforeRenderingOpaques, (int)RenderPassEvent.AfterRenderingOpaques, useRenderGraph);

                if (primeDepth || wantsStp)
                {
                    BindCameraTarget(cmd);
                    cmd.SetViewport(viewport);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }

                // 6. Draw Opaques (Forward / Forward+)
                var opaqueSorting = new SortingSettings(camera) { criteria = SortingCriteria.CommonOpaque };
                var opaqueDrawing = CreateForwardDrawingSettings(opaqueSorting, asset, perObjLightFlags, mainLightIndex);
                var opaqueFiltering = new FilteringSettings(RenderQueueRange.opaque, camera.cullingMask);
                if (primeDepth)
                {
                    var state = new RenderStateBlock(RenderStateMask.Depth)
                    {
                        depthState = new DepthState(false, CompareFunction.Equal)
                    };
                    context.DrawRenderers(cullResults, ref opaqueDrawing, ref opaqueFiltering, ref state);
                }
                else
                    context.DrawRenderers(cullResults, ref opaqueDrawing, ref opaqueFiltering);

                if (m_ActiveSSAOPass != null && m_ActiveSSAOPass.AfterOpaque)
                    m_ActiveSSAOPass.ExecuteAfterOpaqueComposite(context, cmd, colorTarget, viewport);

                // 7. AfterRenderingOpaques .. BeforeRenderingSkybox
                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.AfterRenderingOpaques, (int)RenderPassEvent.AfterRenderingSkybox, useRenderGraph);

                // 8. Draw Skybox
                if (!isOverlay && camera.clearFlags == CameraClearFlags.Skybox)
                    context.DrawSkybox(camera);

                // 9. AfterRenderingSkybox .. BeforeRenderingTransparents
                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.AfterRenderingSkybox, (int)RenderPassEvent.AfterRenderingTransparents, useRenderGraph);
            }

            // Motion uses opaque depth. Transparent materials can write depth
            // and need to sample the current camera's motion texture.
            if (wantsStp && prepassDepthRT != null)
            {
                if (!primeDepth && m_CopyDepthPass != null)
                {
                    var copiedDepth = EnsureCopiedDepthRT(rtW, rtH);
                    // Forward draws have updated the raster attachment since
                    // the prepass. Preserve it for overlays and sample its copy.
                    if (useDeferred)
                        m_LastPrepassDepthRT = EnsureCameraDepthRT(rtW, rtH);
                    m_CopyDepthPass.ExecuteCopy(cmd, copiedDepth, m_LastPrepassDepthRT, copyToDepth: true);
                    LastCopiedDepthUsedOutputDepth = true;
                    cmd.SetGlobalTexture(s_CameraDepthTexId, m_LastPrepassDepthRT);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }
                if (m_MotionVectorPass != null)
                {
                    var state = GetTemporalState(camera);
                    if (camData != null && camData.resetHistory)
                        state.previousViewProjection = null;
                    m_MotionVectorPass.ExecuteMotionVectors(context, cmd, camera, ref cullResults,
                        m_LastPrepassDepthRT, m_NonJitteredProjMatrix, m_JitteredProjMatrix,
                        ref state.previousViewProjection, rtW, rtH);
                }
                context.SetupCameraProperties(camera);
                BindCameraTarget(cmd);
                cmd.SetViewport(viewport);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();
            }

            // Copy opaque color buffer to _CameraOpaqueTexture when requested (for water/glass refraction)
            bool wantsOpaqueTex = !isOverlay && (
                UniversalRenderPipeline.ResolveRequiresOpaqueTexture(camData, asset)
                || AnyQueuedPassRequires(ScriptableRenderPassInput.Color));
            if (wantsOpaqueTex)
            {
                var opaqueRT = EnsureOpaqueTexture(rtW, rtH, uCam.isHdrEnabled);
                if (!uCam.isTargetFlipped && SystemInfo.graphicsUVStartsAtTop)
                    cmd.Blit(colorTarget, opaqueRT, new Vector2(1f, -1f), new Vector2(0f, 1f));
                else
                    cmd.Blit(colorTarget, opaqueRT);
                cmd.SetGlobalTexture(s_CameraOpaqueTexId, opaqueRT);
                cmd.SetGlobalVector(s_CameraOpaqueTexelSizeId, new Vector4(1f / opaqueRT.width, 1f / opaqueRT.height, opaqueRT.width, opaqueRT.height));
            }
            // A color-only fullscreen pass can leave depth detached, even
            // when no opaque texture was requested by the camera.
            BindCameraTarget(cmd);
            cmd.SetViewport(viewport);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            // 10. Draw Transparents
            var transSorting = new SortingSettings(camera) { criteria = SortingCriteria.CommonTransparent };
            var transDrawing = CreateForwardDrawingSettings(transSorting, asset, perObjLightFlags, mainLightIndex);
            var transFiltering = new FilteringSettings(RenderQueueRange.transparent, camera.cullingMask);
            context.DrawRenderers(cullResults, ref transDrawing, ref transFiltering);

            // 11. AfterRenderingTransparents .. BeforeRenderingPostProcessing
            ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.AfterRenderingTransparents, (int)RenderPassEvent.BeforeRenderingPostProcessing, useRenderGraph);

            if (!deferPostPasses)
            {
                ExecuteQueuedPassesInRange(context, cmd, renderGraph, frameData, ref renderingData, (int)RenderPassEvent.BeforeRenderingPostProcessing, int.MaxValue, useRenderGraph);
                ClearPasses();
            }

            // Disable per-camera Forward+/APV/GBuffer globals so they never leak to other cameras/renderers
            cmd.DisableShaderKeyword(k_KwProbeVolumesL1);
            cmd.DisableShaderKeyword(k_KwProbeVolumesL2);
            cmd.DisableShaderKeyword(k_KwUseLegacyLightmaps);
            cmd.DisableShaderKeyword(k_KwForwardPlus);
            cmd.DisableShaderKeyword(k_KwGBufferNormalsOct);
            cmd.DisableShaderKeyword(ShaderKeywordStrings.RenderPassEnabled);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
            m_UseStpMotionVectors = false;
        }

        private static DrawingSettings CreateForwardDrawingSettings(
            SortingSettings sorting,
            UniversalRenderPipelineAsset asset,
            PerObjectData perObjectData,
            int mainLightIndex)
        {
            var drawing = new DrawingSettings(s_UniversalForwardTag, sorting)
            {
                enableDynamicBatching = asset != null && asset.supportsDynamicBatching,
                enableInstancing = true,
                perObjectData = perObjectData,
                mainLightIndex = mainLightIndex,
            };
            drawing.SetShaderPassName(1, s_UniversalForwardOnlyTag);
            drawing.SetShaderPassName(2, s_SrpDefaultUnlitTag);
            return drawing;
        }

        internal override void RenderOverlaySameRenderer(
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
            SetCurrentShaderTimeValues(cmd);
            cmd.DisableShaderKeyword(ShaderKeywordStrings.ScreenSpaceOcclusion);
            cmd.DisableShaderKeyword(k_KwForwardPlus);
            cmd.DisableShaderKeyword(k_KwGBufferNormalsOct);
            cmd.DisableShaderKeyword(ShaderKeywordStrings.RenderPassEnabled);
            cmd.SetGlobalTexture(s_ScreenSpaceOccTexId, Texture2D.whiteTexture);
            cmd.SetGlobalVector(s_AmbientOccParamId, Vector4.zero);

            RenderingMode actualMode = renderingModeRequested == RenderingMode.Deferred
                ? RenderingMode.Forward
                : renderingModeRequested;
            bool isForwardPlus = actualMode == RenderingMode.ForwardPlus;
            if (isForwardPlus)
                cmd.EnableShaderKeyword(k_KwForwardPlus);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            try
            {
                var shadowData = overlayFrameData.GetOrCreate<UniversalShadowData>();
                shadowData.Reset();
                PrepareShadowData(shadowData, asset, overlayCam, overlayData, overlayCull.visibleLights);
                SetupLightsAndShadows(context, cmd, asset, overlayCam, ref overlayCull, actualMode, shadowData, out int mainLightIndex);

                PerObjectData perObjLightFlags = GetPerObjectLightFlags(
                    m_LastAddLightCount,
                    isForwardPlus,
                    asset != null && asset.reflectionProbeBlending);

                Rect viewport = UniversalRenderPipeline.SetupOverlayCameraPropertiesAndGlobals(
                    context, cmd, baseCam, overlayCam, useIntermediate, scaledW, scaledH);
                SetCurrentShaderTimeValues(cmd);
                BindCameraTarget(cmd);
                cmd.SetViewport(viewport);
                if (overlayData == null || overlayData.clearDepth)
                    cmd.ClearRenderTarget(true, false, Color.clear);
                context.ExecuteCommandBuffer(cmd);
                cmd.Clear();

                var opSort = new SortingSettings(overlayCam) { criteria = SortingCriteria.CommonOpaque };
                var opDraw = CreateForwardDrawingSettings(opSort, asset, perObjLightFlags, mainLightIndex);
                var opFilter = new FilteringSettings(RenderQueueRange.opaque, overlayCam.cullingMask);
                context.DrawRenderers(overlayCull, ref opDraw, ref opFilter);

                var trSort = new SortingSettings(overlayCam) { criteria = SortingCriteria.CommonTransparent };
                var trDraw = CreateForwardDrawingSettings(trSort, asset, perObjLightFlags, mainLightIndex);
                var trFilter = new FilteringSettings(RenderQueueRange.transparent, overlayCam.cullingMask);
                context.DrawRenderers(overlayCull, ref trDraw, ref trFilter);
            }
            finally
            {
                if (isForwardPlus)
                {
                    cmd.DisableShaderKeyword(k_KwForwardPlus);
                    context.ExecuteCommandBuffer(cmd);
                    cmd.Clear();
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing) return;
            if (m_ShadowMapRT != null) { m_ShadowMapRT.Release(); CoreUtils.Destroy(m_ShadowMapRT); m_ShadowMapRT = null; m_ShadowMapRes = 0; }
            if (m_AdditionalShadowMapRT != null) { m_AdditionalShadowMapRT.Release(); CoreUtils.Destroy(m_AdditionalShadowMapRT); m_AdditionalShadowMapRT = null; m_AdditionalShadowMapRes = 0; }
            if (m_CameraDepthRT != null) { m_CameraDepthRT.Release(); CoreUtils.Destroy(m_CameraDepthRT); m_CameraDepthRT = null; m_DepthW = 0; m_DepthH = 0; }
            if (m_CopiedDepthRT != null) { m_CopiedDepthRT.Release(); CoreUtils.Destroy(m_CopiedDepthRT); m_CopiedDepthRT = null; m_CopiedDepthW = 0; m_CopiedDepthH = 0; }
            if (m_CameraNormalsRT != null) { m_CameraNormalsRT.Release(); CoreUtils.Destroy(m_CameraNormalsRT); m_CameraNormalsRT = null; m_NormalsW = 0; m_NormalsH = 0; }
            if (m_CameraOpaqueRT != null) { m_CameraOpaqueRT.Release(); CoreUtils.Destroy(m_CameraOpaqueRT); m_CameraOpaqueRT = null; m_OpaqueW = 0; m_OpaqueH = 0; }
            ReleaseGBufferResources();
            if (m_DeferredMat != null) { CoreUtils.Destroy(m_DeferredMat); m_DeferredMat = null; }
            m_ReflectionProbeManager.Dispose();
            m_CopyDepthPass?.Dispose();
            m_MotionVectorPass?.Dispose();
            m_StpNoise = null;
            if (m_StpFallbackTiles != null)
            {
                foreach (var tile in m_StpFallbackTiles)
                    CoreUtils.Destroy(tile);
                m_StpFallbackTiles = null;
            }
            m_StpInColorHandle?.Release(); m_StpInColorHandle = null; m_StpCachedInColorRT = null;
            m_StpInDepthHandle?.Release(); m_StpInDepthHandle = null; m_StpCachedInDepthRT = null;
            m_StpInMotionHandle?.Release(); m_StpInMotionHandle = null; m_StpCachedInMotionRT = null;
            m_StpOutputHandle?.Release(); m_StpOutputHandle = null;
            if (m_StpOutputRT != null) { m_StpOutputRT.Release(); CoreUtils.Destroy(m_StpOutputRT); m_StpOutputRT = null; }
            m_StpOtherHandle?.Release(); m_StpOtherHandle = null;
            if (m_StpOtherRT != null) { m_StpOtherRT.Release(); CoreUtils.Destroy(m_StpOtherRT); m_StpOtherRT = null; }
            foreach (var kvp in m_StpHistories)
                kvp.Value.history.Dispose();
            m_StpHistories.Clear();
        }
    }
}
