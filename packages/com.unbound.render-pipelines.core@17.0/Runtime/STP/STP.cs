// Clean-room Spatial-Temporal Post-Processing (STP) upscaler for com.unbound.render-pipelines.core@17.0.
// Matches SPEC_V8_3D.md Section 2.4 (Halton jitter, StpSetup / StpPreTaa / StpTaa compute pipeline).
using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;

namespace UnityEngine.Rendering
{
    public static partial class STP
    {
        private static readonly GUIContent[] s_DebugViewDescriptions = new[]
        {
            new GUIContent("Clipped Input Color"),
            new GUIContent("Log Input Luma"),
            new GUIContent("Dilated Motion"),
            new GUIContent("Temporal Convergence"),
        };

        private static readonly int[] s_DebugViewIndices = new[] { 0, 1, 2, 3 };

        public static GUIContent[] debugViewDescriptions => s_DebugViewDescriptions;
        public static int[] debugViewIndices => s_DebugViewIndices;
        public static PerViewConfig[] perViewConfigs { get; set; } = new PerViewConfig[2];

        public static bool IsSupported()
        {
            return SystemInfo.supportsComputeShaders;
        }

        public static Vector2 Jit16(int frameIndex)
        {
            // The 17.0 sequence begins with the origin of the Halton lattice.
            // Frame 16 is a distinct sample. Wrapping here desynchronizes the
            // projection and the resolve every sixteen frames.
            return new Vector2(HaltonSequence.Get(frameIndex, 2) - 0.5f,
                               HaltonSequence.Get(frameIndex, 3) - 0.5f);
        }

        private static readonly int s_StpInputColorId = Shader.PropertyToID("_StpInputColor");
        private static readonly int s_StpInputDepthId = Shader.PropertyToID("_StpInputDepth");
        private static readonly int s_StpInputMotionId = Shader.PropertyToID("_StpInputMotion");
        private static readonly int s_StpSetupOutId = Shader.PropertyToID("_StpSetupOut");
        private static readonly int s_StpVelocityOutId = Shader.PropertyToID("_StpVelocityOut");
        private static readonly int s_StpPreTaaMinId = Shader.PropertyToID("_StpPreTaaMin");
        private static readonly int s_StpPreTaaMaxId = Shader.PropertyToID("_StpPreTaaMax");
        private static readonly int s_StpHistoryColorId = Shader.PropertyToID("_StpHistoryColor");
        private static readonly int s_StpOutputColorId = Shader.PropertyToID("_StpOutputColor");
        private static readonly int s_StpOutputHistoryId = Shader.PropertyToID("_StpOutputHistory");
        private static readonly int s_StpSizeParamsId = Shader.PropertyToID("_StpSizeParams");
        private static readonly int s_StpJitterParamsId = Shader.PropertyToID("_StpJitterParams");
        private static readonly int s_StpPlatformParamsId = Shader.PropertyToID("_StpPlatformParams");

        private static readonly ProfilingSampler s_SetupSampler = new ProfilingSampler("STP Setup");
        private static readonly ProfilingSampler s_PreTaaSampler = new ProfilingSampler("STP PreTAA");
        private static readonly ProfilingSampler s_TaaSampler = new ProfilingSampler("STP TAA");

        private static ComputeShader s_CachedSetupCS;
        private static int s_CachedSetupKernel = -1;
        private static ComputeShader s_CachedPreTaaCS;
        private static int s_CachedPreTaaKernel = -1;
        private static ComputeShader s_CachedTaaCS;
        private static int s_CachedTaaKernel = -1;
#if UNITY_EDITOR
        private static ComputeShader s_FallbackSetupCS;
        private static ComputeShader s_FallbackPreTaaCS;
        private static ComputeShader s_FallbackTaaCS;
#endif

        private static int GetSetupKernel(ComputeShader cs)
        {
            if (cs != s_CachedSetupCS || s_CachedSetupKernel < 0)
            {
                s_CachedSetupCS = cs;
                s_CachedSetupKernel = cs.FindKernel("StpSetup");
            }
            return s_CachedSetupKernel;
        }

        private static int GetPreTaaKernel(ComputeShader cs)
        {
            if (cs != s_CachedPreTaaCS || s_CachedPreTaaKernel < 0)
            {
                s_CachedPreTaaCS = cs;
                s_CachedPreTaaKernel = cs.FindKernel("StpPreTaa");
            }
            return s_CachedPreTaaKernel;
        }

        private static int GetTaaKernel(ComputeShader cs)
        {
            if (cs != s_CachedTaaCS || s_CachedTaaKernel < 0)
            {
                s_CachedTaaCS = cs;
                s_CachedTaaKernel = cs.FindKernel("StpTaa");
            }
            return s_CachedTaaKernel;
        }

        private sealed class SetupPassData
        {
            public ComputeShader cs;
            public int kernel;
            public TextureHandle inputColor;
            public TextureHandle inputDepth;
            public TextureHandle inputMotion;
            public TextureHandle setupOut;
            public TextureHandle velocityOut;
            public Vector4 sizeParams;
            public Vector4 platformParams;
            public int groupsX;
            public int groupsY;
        }

        private sealed class PreTaaPassData
        {
            public ComputeShader cs;
            public int kernel;
            public TextureHandle inputColor;
            public TextureHandle preTaaMin;
            public TextureHandle preTaaMax;
            public Vector4 sizeParams;
            public int groupsX;
            public int groupsY;
        }

        private sealed class TaaPassData
        {
            public ComputeShader cs;
            public int kernel;
            public TextureHandle inputColor;
            public TextureHandle velocityIn;
            public TextureHandle preTaaMin;
            public TextureHandle preTaaMax;
            public TextureHandle historyColor;
            public TextureHandle outputColor;
            public TextureHandle outputHistory;
            public Vector4 sizeParams;
            public Vector4 jitterParams;
            public int groupsX;
            public int groupsY;
        }

        private static bool ResolveComputeShaders(out ComputeShader setupCS, out ComputeShader preTaaCS, out ComputeShader taaCS)
        {
            var resources = GraphicsSettings.GetRenderPipelineSettings<RuntimeResources>();
            setupCS = resources?.setupCS;
            preTaaCS = resources?.preTaaCS;
            taaCS = resources?.taaCS;
#if UNITY_EDITOR
            if (setupCS == null)
            {
                if (s_FallbackSetupCS == null)
                    s_FallbackSetupCS = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpSetup.compute");
                setupCS = s_FallbackSetupCS;
            }
            if (preTaaCS == null)
            {
                if (s_FallbackPreTaaCS == null)
                    s_FallbackPreTaaCS = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpPreTaa.compute");
                preTaaCS = s_FallbackPreTaaCS;
            }
            if (taaCS == null)
            {
                if (s_FallbackTaaCS == null)
                    s_FallbackTaaCS = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpTaa.compute");
                taaCS = s_FallbackTaaCS;
            }
#endif
            return setupCS != null && preTaaCS != null && taaCS != null;
        }

        public static TextureHandle Execute(RenderGraph renderGraph, ref Config config)
        {
            if (renderGraph == null || !config.inputColor.IsValid() || !config.destination.IsValid())
                return config.destination;

            if (!IsSupported() || !ResolveComputeShaders(out var setupCS, out var preTaaCS, out var taaCS))
            {
                renderGraph.AddBlitPass(config.inputColor, config.destination, Vector2.one, Vector2.zero, passName: "STP Fallback Blit");
                return config.destination;
            }

            int inW = Math.Max(1, config.currentImageSize.x);
            int inH = Math.Max(1, config.currentImageSize.y);
            int outW = Math.Max(1, config.outputImageSize.x);
            int outH = Math.Max(1, config.outputImageSize.y);

            Vector4 sizeParams = new Vector4(inW, inH, outW, outH);
            // Explicit per-view submissions use the projection sample index.
            // Legacy mono submissions use the one-based camera frame counter.
            int sampleIndex = config.numActiveViews > 0 ? config.frameIndex : Math.Max(0, config.frameIndex - 1);
            Vector2 jit = Jit16(sampleIndex);
            // Match the perspective m02/m12 offsets applied by the camera. Rendering to
            // a texture already compensates the platform's Y origin in the GPU projection.
            // The jitter and the unjittered motion are both in render-texture coordinates.
            bool validHist = config.hasValidHistory && config.historyContext != null && config.historyContext.isAllocated;
            // Bound temporal weight by the number of independent observations.
            // A cut restarts convergence even when the allocation is reused.
            int observations = config.historyContext?.RecordObservation(validHist) ?? 1;
            // A depth-backed cut can reject unsupported highlights. A color-only
            // input has no visibility information and retains spatial filtering.
            float historyState = validHist ? 1.0f : config.inputDepth.IsValid() ? 0.0f : -1.0f;
            Vector4 jitterParams = new Vector4(jit.x, jit.y, historyState, 1f / observations);
            Vector4 platformParams = new Vector4(
                config.inputDepth.IsValid() ? 1.0f : 0.0f,
                SystemInfo.usesReversedZBuffer ? 1.0f : 0.0f,
                config.inputMotion.IsValid() ? 1.0f : 0.0f,
                0.0f);

            var setupDesc = new TextureDesc(inW, inH)
            {
                colorFormat = GraphicsFormat.R16G16B16A16_SFloat,
                enableRandomWrite = true,
                name = "STP_Setup",
            };
            var velDesc = new TextureDesc(inW, inH)
            {
                colorFormat = GraphicsFormat.R16G16_SFloat,
                enableRandomWrite = true,
                name = "STP_DilatedVelocity",
            };
            var boundsDesc = new TextureDesc(inW, inH)
            {
                colorFormat = GraphicsFormat.R16G16B16A16_SFloat,
                enableRandomWrite = true,
                name = "STP_NeighborhoodMin",
            };
            var boundsMaxDesc = new TextureDesc(inW, inH)
            {
                colorFormat = GraphicsFormat.R16G16B16A16_SFloat,
                enableRandomWrite = true,
                name = "STP_NeighborhoodMax",
            };

            TextureHandle setupTex = renderGraph.CreateTexture(setupDesc);
            TextureHandle velTex = renderGraph.CreateTexture(velDesc);
            TextureHandle minTex = renderGraph.CreateTexture(boundsDesc);
            TextureHandle maxTex = renderGraph.CreateTexture(boundsMaxDesc);

            int inGroupsX = CoreUtils.DivRoundUp(inW, 8);
            int inGroupsY = CoreUtils.DivRoundUp(inH, 8);
            int outGroupsX = CoreUtils.DivRoundUp(outW, 8);
            int outGroupsY = CoreUtils.DivRoundUp(outH, 8);

            // Pass 1: StpSetup
            TextureHandle depthSrc = config.inputDepth.IsValid() ? config.inputDepth : renderGraph.defaultResources.blackTexture;
            TextureHandle motionSrc = config.inputMotion.IsValid() ? config.inputMotion : renderGraph.defaultResources.blackTexture;

            using (var builder = renderGraph.AddComputePass<SetupPassData>("StpSetup", out var passData, s_SetupSampler))
            {
                passData.cs = setupCS;
                passData.kernel = GetSetupKernel(setupCS);
                passData.inputColor = config.inputColor;
                passData.inputDepth = depthSrc;
                passData.inputMotion = motionSrc;
                passData.setupOut = setupTex;
                passData.velocityOut = velTex;
                passData.sizeParams = sizeParams;
                passData.platformParams = platformParams;
                passData.groupsX = inGroupsX;
                passData.groupsY = inGroupsY;

                builder.UseTexture(config.inputColor, AccessFlags.Read);
                builder.UseTexture(depthSrc, AccessFlags.Read);
                builder.UseTexture(motionSrc, AccessFlags.Read);
                builder.UseTexture(setupTex, AccessFlags.Write);
                builder.UseTexture(velTex, AccessFlags.Write);

                builder.SetRenderFunc(static (SetupPassData data, ComputeGraphContext ctx) =>
                {
                    var cmd = ctx.cmd;
                    cmd.SetComputeVectorParam(data.cs, s_StpSizeParamsId, data.sizeParams);
                    cmd.SetComputeVectorParam(data.cs, s_StpPlatformParamsId, data.platformParams);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpInputColorId, data.inputColor);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpInputDepthId, data.inputDepth);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpInputMotionId, data.inputMotion);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpSetupOutId, data.setupOut);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpVelocityOutId, data.velocityOut);
                    cmd.DispatchCompute(data.cs, data.kernel, data.groupsX, data.groupsY, 1);
                });
            }

            // Pass 2: StpPreTaa
            using (var builder = renderGraph.AddComputePass<PreTaaPassData>("StpPreTaa", out var passData, s_PreTaaSampler))
            {
                passData.cs = preTaaCS;
                passData.kernel = GetPreTaaKernel(preTaaCS);
                passData.inputColor = setupTex;
                passData.preTaaMin = minTex;
                passData.preTaaMax = maxTex;
                passData.sizeParams = sizeParams;
                passData.groupsX = inGroupsX;
                passData.groupsY = inGroupsY;

                builder.UseTexture(setupTex, AccessFlags.Read);
                builder.UseTexture(minTex, AccessFlags.Write);
                builder.UseTexture(maxTex, AccessFlags.Write);

                builder.SetRenderFunc(static (PreTaaPassData data, ComputeGraphContext ctx) =>
                {
                    var cmd = ctx.cmd;
                    cmd.SetComputeVectorParam(data.cs, s_StpSizeParamsId, data.sizeParams);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpInputColorId, data.inputColor);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpPreTaaMinId, data.preTaaMin);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpPreTaaMaxId, data.preTaaMax);
                    cmd.DispatchCompute(data.cs, data.kernel, data.groupsX, data.groupsY, 1);
                });
            }

            // Pass 3: StpTaa (never alias _StpOutputColor and _StpOutputHistory to the same UAV texture)
            TextureHandle histReadHandle = validHist
                ? renderGraph.ImportTexture(config.historyContext.previousHistory)
                : setupTex;
            TextureHandle histWriteHandle;
            if (config.historyContext != null && config.historyContext.isAllocated)
            {
                histWriteHandle = renderGraph.ImportTexture(config.historyContext.currentHistory);
            }
            else
            {
                var scratchHistDesc = new TextureDesc(outW, outH)
                {
                    colorFormat = GraphicsFormat.R16G16B16A16_SFloat,
                    enableRandomWrite = true,
                    name = "STP_ScratchHistory",
                };
                histWriteHandle = renderGraph.CreateTexture(scratchHistDesc);
            }

            using (var builder = renderGraph.AddComputePass<TaaPassData>("StpTaa", out var passData, s_TaaSampler))
            {
                passData.cs = taaCS;
                passData.kernel = GetTaaKernel(taaCS);
                passData.inputColor = setupTex;
                passData.velocityIn = velTex;
                passData.preTaaMin = minTex;
                passData.preTaaMax = maxTex;
                passData.historyColor = histReadHandle;
                passData.outputColor = config.destination;
                passData.outputHistory = histWriteHandle;
                passData.sizeParams = sizeParams;
                passData.jitterParams = jitterParams;
                passData.groupsX = outGroupsX;
                passData.groupsY = outGroupsY;

                builder.UseTexture(setupTex, AccessFlags.Read);
                builder.UseTexture(velTex, AccessFlags.Read);
                builder.UseTexture(minTex, AccessFlags.Read);
                builder.UseTexture(maxTex, AccessFlags.Read);
                builder.UseTexture(histReadHandle, AccessFlags.Read);
                builder.UseTexture(config.destination, AccessFlags.Write);
                builder.UseTexture(histWriteHandle, AccessFlags.Write);

                builder.SetRenderFunc(static (TaaPassData data, ComputeGraphContext ctx) =>
                {
                    var cmd = ctx.cmd;
                    cmd.SetComputeVectorParam(data.cs, s_StpSizeParamsId, data.sizeParams);
                    cmd.SetComputeVectorParam(data.cs, s_StpJitterParamsId, data.jitterParams);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpInputColorId, data.inputColor);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpVelocityOutId, data.velocityIn);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpPreTaaMinId, data.preTaaMin);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpPreTaaMaxId, data.preTaaMax);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpHistoryColorId, data.historyColor);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpOutputColorId, data.outputColor);
                    cmd.SetComputeTextureParam(data.cs, data.kernel, s_StpOutputHistoryId, data.outputHistory);
                    cmd.DispatchCompute(data.cs, data.kernel, data.groupsX, data.groupsY, 1);
                });
            }

            return config.destination;
        }

        public partial struct Config
        {
            public Vector2Int currentImageSize;
            public TextureHandle debugView;
            public int debugViewIndex;
            public float deltaTime;
            public TextureHandle destination;
            public bool enableHwDrs;
            public bool enableMotionScaling;
            public bool enableTexArray;
            public float farPlane;
            public int frameIndex;
            public bool hasValidHistory;
            public HistoryContext historyContext;
            public TextureHandle inputColor;
            public TextureHandle inputDepth;
            public TextureHandle inputMotion;
            public TextureHandle inputStencil;
            public float lastDeltaTime;
            public float nearPlane;
            public Texture2D noiseTexture;
            public int numActiveViews;
            public Vector2Int outputImageSize;
            public PerViewConfig[] perViewConfigs;
            public Vector2Int priorImageSize;
            public int stencilMask;
        }

        public sealed partial class HistoryContext : IDisposable
        {
            private RTHandle m_History0;
            private RTHandle m_History1;
            private Vector2Int m_PostSize;
            private Vector2Int m_PreSize;
            private int m_SwapIndex;
            private int m_Observations;
            internal int RecordObservation(bool valid)
            {
                m_Observations = valid ? Math.Min(32, m_Observations + 1) : 1;
                return m_Observations;
            }
            private bool m_HasHistory;

            internal bool isAllocated => m_History0 != null && m_History1 != null;
            internal RTHandle currentHistory => (m_SwapIndex & 1) == 0 ? m_History0 : m_History1;
            internal RTHandle previousHistory => (m_SwapIndex & 1) == 0 ? m_History1 : m_History0;

            public HistoryContext() { }

            public bool Update(ref HistoryUpdateInfo info)
            {
                int postW = Math.Max(1, info.postUpscaleSize.x);
                int postH = Math.Max(1, info.postUpscaleSize.y);
                var reqPost = new Vector2Int(postW, postH);

                if (!isAllocated || m_PostSize != reqPost)
                {
                    Dispose();
                    m_PostSize = reqPost;
                    m_PreSize = info.preUpscaleSize;
                    m_History0 = RTHandles.Alloc(postW, postH, colorFormat: GraphicsFormat.R16G16B16A16_SFloat, enableRandomWrite: true, name: "STP_History_0");
                    m_History1 = RTHandles.Alloc(postW, postH, colorFormat: GraphicsFormat.R16G16B16A16_SFloat, enableRandomWrite: true, name: "STP_History_1");
                    m_SwapIndex = 0;
                    // Current frame writes into m_History0 with no prior history; next frame swaps and reads m_History0.
                    m_HasHistory = true;
                    return false;
                }

                m_PreSize = info.preUpscaleSize;
                bool hadHistory = m_HasHistory;
                m_SwapIndex ^= 1;
                m_HasHistory = true;
                return hadHistory;
            }

            public void Dispose()
            {
                m_History0?.Release();
                m_History0 = null;
                m_History1?.Release();
                m_History1 = null;
                m_PostSize = Vector2Int.zero;
                m_PreSize = Vector2Int.zero;
                m_Observations = 0;
                m_SwapIndex = 0;
                m_HasHistory = false;
            }
        }

        public partial struct HistoryUpdateInfo
        {
            public Vector2Int postUpscaleSize;
            public Vector2Int preUpscaleSize;
            public bool useHwDrs;
            public bool useTexArray;
        }

        public partial struct PerViewConfig
        {
            public Matrix4x4 currentProj;
            public Matrix4x4 currentView;
            public Matrix4x4 lastLastProj;
            public Matrix4x4 lastLastView;
            public Matrix4x4 lastProj;
            public Matrix4x4 lastView;
        }

        [global::System.Serializable]
        [global::UnityEngine.Rendering.SupportedOnRenderPipeline]
        internal partial class RuntimeResources : IRenderPipelineResources
        {
            [global::UnityEngine.SerializeField]
            private ComputeShader m_setupCS;
            [global::UnityEngine.SerializeField]
            private ComputeShader m_preTaaCS;
            [global::UnityEngine.SerializeField]
            private ComputeShader m_taaCS;

            public int version => 0;
            public bool isAvailableInPlayerBuild => true;

            internal ComputeShader setupCS => m_setupCS;
            internal ComputeShader preTaaCS => m_preTaaCS;
            internal ComputeShader taaCS => m_taaCS;
        }
    }
}
