using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Rendering;
#endif

namespace UnityEngine.Rendering.Tests
{
    public class CoreRPV8RegressionTests
    {
        [SupportedOnRenderPipeline(typeof(V8TestPipelineAsset))]
        private sealed class V8TestGlobalSettings : RenderPipelineGlobalSettings<V8TestGlobalSettings, V8TestPipeline>
        {
            [SerializeField]
            private RenderPipelineGraphicsSettingsContainer m_Settings = new RenderPipelineGraphicsSettingsContainer();
            protected override List<IRenderPipelineGraphicsSettings> settingsList => m_Settings.settingsList;
            public void AddSetting(IRenderPipelineGraphicsSettings s) => m_Settings.settingsList.Add(s);
        }

        private sealed class V8TestPipelineAsset : RenderPipelineAsset<V8TestPipeline>
        {
            public Action<ScriptableRenderContext, Camera> OnRenderCamera;
            protected override RenderPipeline CreatePipeline() => new V8TestPipeline(this);
        }

        private sealed class V8TestPipeline : RenderPipeline
        {
            private readonly V8TestPipelineAsset m_Asset;
            public V8TestPipeline(V8TestPipelineAsset asset) => m_Asset = asset;

            protected override void Render(ScriptableRenderContext context, Camera[] cameras)
            {
                for (int i = 0; i < cameras.Length; i++)
                    m_Asset.OnRenderCamera?.Invoke(context, cameras[i]);
            }
        }

        private static Color ReadPixel(RenderTexture rt, int x, int y)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply(false, false);
            Color c = tex.GetPixel(x, y);
            RenderTexture.active = prev;
            UnityEngine.Object.DestroyImmediate(tex);
            return c;
        }

        [Test]
        public void STP_Jit16_ProducesDeterministicHalton23InHalfUnitSquare()
        {
            Assert.IsTrue(STP.IsSupported());
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < 16; i++)
            {
                Vector2 j = STP.Jit16(i);
                Assert.GreaterOrEqual(j.x, -0.5f);
                Assert.LessOrEqual(j.x, 0.5f);
                Assert.GreaterOrEqual(j.y, -0.5f);
                Assert.LessOrEqual(j.y, 0.5f);
                Assert.AreEqual(new Vector2(HaltonSequence.Get(i, 2) - .5f, HaltonSequence.Get(i, 3) - .5f), j);
                Assert.AreNotEqual(j, STP.Jit16(i + 16), "Frame 16 continues the Halton sequence");
                sum += j;
            }
            // Halton(2,3) first 16 samples are centered near 0
            Assert.Less(Mathf.Abs(sum.x / 16f), 0.15f);
            Assert.Less(Mathf.Abs(sum.y / 16f), 0.15f);
        }

        [Test]
        public void Blitter_BlitTexture_DoesNotPolluteGlobalBlitScaleBias()
        {
            int id = Shader.PropertyToID("_BlitScaleBias");
            Vector4 sentinel = new Vector4(1f, 1f, 0f, 0f);
            Shader.SetGlobalVector(id, sentinel);

            var srcRt = new RenderTexture(16, 16, 0, GraphicsFormat.R8G8B8A8_UNorm);
            srcRt.Create();
            var rth = RTHandles.Alloc(srcRt);
            var cmd = new CommandBuffer();
            try
            {
                // Issue a Y-flipped blit; global _BlitScaleBias must NOT be overwritten
                Blitter.BlitTexture(cmd, rth, new Vector4(1f, -1f, 0f, 1f), 0f, false);
                Graphics.ExecuteCommandBuffer(cmd);
                Vector4 after = Shader.GetGlobalVector(id);
                Assert.AreEqual(sentinel, after, "Blitter.BlitTexture must keep _BlitScaleBias on its MaterialPropertyBlock, never leaking to global shader state.");
            }
            finally
            {
                cmd.Release();
                rth.Release();
                srcRt.Release();
                UnityEngine.Object.DestroyImmediate(srcRt);
            }
        }

        [Test]
        public void ProbeReferenceVolume_InitializeBindAndSHCoefficients_WorksWithoutStubs()
        {
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(new Color(0.5f, 0.25f, 0.75f, 1f));
            var coeff = new SHCoefficients(sh, new Vector4(1f, 0.5f, 0.25f, 1f));
            var coeff2 = new SHCoefficients(sh, new Vector4(1f, 0.5f, 0.25f, 1f));
            Assert.AreEqual(coeff, coeff2);
            Assert.IsTrue(coeff == coeff2);
            Assert.IsFalse(coeff != coeff2);
            Assert.AreEqual(coeff.GetHashCode(), coeff2.GetHashCode());
            Assert.Greater(coeff.SHAr.w, 0.1f);
            Assert.Greater(coeff.SHAb.w, coeff.SHAg.w);
            Assert.AreEqual(0.5f, coeff.ProbesOcclusion.y, 1e-5f);

            var prv = ProbeReferenceVolume.instance;
            Assert.IsNotNull(prv);
            bool wasInit = prv.isInitialized;
            var cmd = new CommandBuffer();
            try
            {
                if (!wasInit)
                {
                    var sysParams = new ProbeVolumeSystemParameters
                    {
                        memoryBudget = ProbeVolumeTextureMemoryBudget.MemoryBudgetLow,
                        shBands = ProbeVolumeSHBands.SphericalHarmonicsL1,
                        supportScenarios = false,
                        supportScenarioBlending = false,
                        supportGPUStreaming = false,
                        supportDiskStreaming = false,
                    };
                    prv.Initialize(in sysParams);
                }
                Assert.IsTrue(prv.isInitialized);
                var res = prv.GetRuntimeResources();
                Assert.IsNotNull(res.index);
                Assert.IsNotNull(res.cellIndices);
                prv.BindAPVRuntimeResources(cmd, false);
                bool updated = prv.UpdateShaderVariablesProbeVolumes(cmd, null, 0);
                Assert.IsFalse(updated, "No baking set loaded yet -> returns false cleanly");
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
                if (!wasInit && prv.isInitialized)
                    prv.Cleanup();
            }
        }

        [Test]
        public void ContractUtilities_BitArray_QuickSort_ListBuffer_Quality_Params_Work()
        {
            // BitArrayUtilities
            byte b8 = 0;
            BitArrayUtilities.Set8(3, ref b8, true);
            Assert.IsTrue(BitArrayUtilities.Get8(3, b8));
            BitArrayUtilities.Set8(3, ref b8, false);
            Assert.IsFalse(BitArrayUtilities.Get8(3, b8));

            ulong d1 = 0, d2 = 0, d3 = 0, d4 = 0;
            BitArrayUtilities.Set256(200, ref d1, ref d2, ref d3, ref d4, true);
            Assert.IsTrue(BitArrayUtilities.Get256(200, d1, d2, d3, d4));
            Assert.IsFalse(BitArrayUtilities.Get256(199, d1, d2, d3, d4));

            // DynamicArrayExtensions.QuickSort
            var dyn = new DynamicArray<int>();
            dyn.Add(5); dyn.Add(1); dyn.Add(4); dyn.Add(2); dyn.Add(3);
            dyn.QuickSort();
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(i + 1, dyn[i]);
            dyn.QuickSort((a, b) => b.CompareTo(a));
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(5 - i, dyn[i]);

            // ListBuffer<T> + QuickSort
            unsafe
            {
                int* buf = stackalloc int[8];
                int count = 0;
                var lb = new ListBuffer<int>(buf, &count, 8);
                Assert.IsTrue(lb.TryAdd(30));
                Assert.IsTrue(lb.TryAdd(10));
                Assert.IsTrue(lb.TryAdd(20));
                Assert.AreEqual(3, lb.Count);
                lb.QuickSort();
                Assert.AreEqual(10, lb[0]);
                Assert.AreEqual(20, lb[1]);
                Assert.AreEqual(30, lb[2]);
            }

            // MaterialQualityUtilities
            Assert.AreEqual(MaterialQuality.High, MaterialQualityUtilities.FromIndex(2));
            Assert.AreEqual(2, MaterialQuality.High.ToFirstIndex());
            Assert.AreEqual(MaterialQuality.High, (MaterialQuality.Low | MaterialQuality.High).GetHighestQuality());
            Assert.AreEqual(MaterialQuality.Low, (MaterialQuality.Low | MaterialQuality.High).GetClosestQuality(MaterialQuality.Medium));

            // Volume parameters
            var ep = new EnumParameter<MaterialQuality>(MaterialQuality.High, true);
            Assert.AreEqual(MaterialQuality.High, ep.value);
            Assert.IsTrue(ep.overrideState);

            var op = new ObjectParameter<string>("hello");
            Assert.AreEqual("hello", op.value);
            Assert.IsTrue(op.overrideState);

            var c1 = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            var c2 = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            var acp = new AnimationCurveParameter(c1, true);
            var clone = (AnimationCurveParameter)acp.Clone();
            Assert.IsNotNull(clone.value);
            acp.Interp(c1, c2, 1f);
            Assert.AreSame(c2, acp.value);

            // RTHandleStaticHelpers
            RTHandleStaticHelpers.SetRTHandleStaticWrapper(BuiltinRenderTextureType.CameraTarget);
            Assert.IsNotNull(RTHandleStaticHelpers.s_RTHandleWrapper);
        }

        [UnityTest]
        public IEnumerator CoreCopy_CubeToOctahedralWithPadding_DecodesHdrWithoutMagenta()
        {
            var cube = new Cubemap(16, TextureFormat.RGBAHalf, false);
            var facePixels = new Color[16 * 16];
            for (int i = 0; i < facePixels.Length; i++)
                facePixels[i] = new Color(0.25f, 0.50f, 0.75f, 1.0f);
            for (int f = 0; f < 6; f++)
                cube.SetPixels(facePixels, (CubemapFace)f);
            cube.Apply(false, false);

            var atlas = new RenderTexture(64, 64, 0, GraphicsFormat.R16G16B16A16_SFloat);
            atlas.Create();
            var cmd = new CommandBuffer();
            try
            {
                cmd.SetRenderTarget(atlas);
                cmd.ClearRenderTarget(false, true, Color.black);
                // HDR decode multiplier 2.0 -> expected (0.50, 1.00, 1.50)
                Blitter.BlitCubeToOctahedral2DQuadWithPadding(
                    cmd,
                    cube,
                    new Vector2(64f, 64f),
                    new Vector4(1f, 1f, 0f, 0f),
                    0,
                    bilinear: true,
                    paddingInPixels: 2,
                    decodeInstructions: new Vector4(2.0f, 1.0f, 0.0f, 0.0f));
                Graphics.ExecuteCommandBuffer(cmd);
                yield return null;

                Color center = ReadPixel(atlas, 32, 32);
                Assert.AreEqual(0.50f, center.r, 0.05f, $"Unexpected R from octahedral HDR blit: {center}");
                Assert.AreEqual(1.00f, center.g, 0.05f, $"Unexpected G from octahedral HDR blit: {center}");
                Assert.AreEqual(1.50f, center.b, 0.05f, $"Unexpected B from octahedral HDR blit: {center}");
                // Confirm it is NOT InternalErrorShader magenta (1, 0, 1)
                Assert.Greater(center.g, 0.5f, "Octahedral blit rendered magenta error shader");
            }
            finally
            {
                cmd.Release();
                atlas.Release();
                UnityEngine.Object.DestroyImmediate(atlas);
                UnityEngine.Object.DestroyImmediate(cube);
            }
        }

        [UnityTest]
        public IEnumerator STP_ComputePipeline_UpscalesAndPreservesColor()
        {
            var prevPipeline = GraphicsSettings.defaultRenderPipeline;
            var asset = ScriptableObject.CreateInstance<V8TestPipelineAsset>();
            var camGo = new GameObject("STPTestCam");
            var cam = camGo.AddComponent<Camera>();
            var rtSys = new RTHandleSystem();
            rtSys.Initialize(64, 64);

            var inColorRt = new RenderTexture(32, 32, 0, GraphicsFormat.R16G16B16A16_SFloat);
            inColorRt.Create();
            var inDepthRt = new RenderTexture(32, 32, 0, GraphicsFormat.D24_UNorm_S8_UInt);
            inDepthRt.Create();
            var inMotionRt = new RenderTexture(32, 32, 0, GraphicsFormat.R16G16_SFloat);
            inMotionRt.Create();
            var outColorRt = new RenderTexture(64, 64, 0, GraphicsFormat.R16G16B16A16_SFloat) { enableRandomWrite = true };
            outColorRt.Create();

            var inColorH = rtSys.Alloc(inColorRt);
            var inDepthH = rtSys.Alloc(inDepthRt);
            var inMotionH = rtSys.Alloc(inMotionRt);
            var outColorH = rtSys.Alloc(outColorRt);
            var histCtx = new STP.HistoryContext();
            var rg = new RenderGraph("STPTestGraph");
            try
            {
                var initCmd = new CommandBuffer();
                initCmd.SetRenderTarget(inColorRt);
                initCmd.ClearRenderTarget(false, true, new Color(0.25f, 0.50f, 0.75f, 1.0f));
                initCmd.SetRenderTarget(inMotionRt);
                initCmd.ClearRenderTarget(false, true, Color.black);
                Graphics.ExecuteCommandBuffer(initCmd);
                initCmd.Release();

                var histInfo = new STP.HistoryUpdateInfo
                {
                    preUpscaleSize = new Vector2Int(32, 32),
                    postUpscaleSize = new Vector2Int(64, 64),
                    useHwDrs = false,
                    useTexArray = false,
                };

                V8TestGlobalSettings testGlobalSettings = null;
#if UNITY_EDITOR
                var prevGlobalSettings = GraphicsSettings.GetSettingsForRenderPipeline<V8TestPipeline>();
                var setupCS = AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpSetup.compute");
                var preTaaCS = AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpPreTaa.compute");
                var taaCS = AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpTaa.compute");
                Assert.IsNotNull(setupCS, "StpSetup.compute must load");
                Assert.IsNotNull(preTaaCS, "StpPreTaa.compute must load");
                Assert.IsNotNull(taaCS, "StpTaa.compute must load");

                var stpResType = typeof(STP).GetNestedType("RuntimeResources", BindingFlags.NonPublic | BindingFlags.Public);
                Assert.IsNotNull(stpResType, "STP.RuntimeResources type must exist");
                var stpRes = (IRenderPipelineGraphicsSettings)Activator.CreateInstance(stpResType);
                stpResType.GetField("m_setupCS", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(stpRes, setupCS);
                stpResType.GetField("m_preTaaCS", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(stpRes, preTaaCS);
                stpResType.GetField("m_taaCS", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(stpRes, taaCS);
                testGlobalSettings = ScriptableObject.CreateInstance<V8TestGlobalSettings>();
                testGlobalSettings.AddSetting(stpRes);
                EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<V8TestPipeline>(testGlobalSettings);
#endif
                try
                {
                int frame = 0;
                bool useNullOptionalInputs = false;
                asset.OnRenderCamera = (context, camera) =>
                {
                    var cmd = CommandBufferPool.Get("STP_Test");
                    try
                    {
                        bool hasValidHist = !useNullOptionalInputs && histCtx.Update(ref histInfo);
                        rg.BeginRecording(new RenderGraphParameters
                        {
                            executionName = "STPFrame",
                            commandBuffer = cmd,
                            scriptableRenderContext = context,
                            currentFrameIndex = frame,
                        });
                        var cfg = new STP.Config
                        {
                            inputColor = rg.ImportTexture(inColorH),
                            inputDepth = useNullOptionalInputs ? TextureHandle.nullHandle : rg.ImportTexture(inDepthH),
                            inputMotion = useNullOptionalInputs ? TextureHandle.nullHandle : rg.ImportTexture(inMotionH),
                            destination = rg.ImportTexture(outColorH),
                            historyContext = useNullOptionalInputs ? null : histCtx,
                            currentImageSize = new Vector2Int(32, 32),
                            priorImageSize = new Vector2Int(32, 32),
                            outputImageSize = new Vector2Int(64, 64),
                            frameIndex = frame,
                            hasValidHistory = hasValidHist,
                        };
                        STP.Execute(rg, ref cfg);
                        rg.EndRecordingAndExecute();
                        rg.EndFrame();
                        context.ExecuteCommandBuffer(cmd);
                        context.Submit();
                    }
                    finally
                    {
                        CommandBufferPool.Release(cmd);
                    }
                };

                GraphicsSettings.defaultRenderPipeline = asset;
                yield return null;
                frame = 0;
                cam.Render();
                frame = 1;
                cam.Render();
                yield return null;

                Color center = ReadPixel(outColorRt, 32, 32);
                Assert.AreEqual(0.25f, center.r, 0.05f, $"STP output R mismatch: {center}");
                Assert.AreEqual(0.50f, center.g, 0.05f, $"STP output G mismatch: {center}");
                Assert.AreEqual(0.75f, center.b, 0.05f, $"STP output B mismatch: {center}");

                // Control: exercise null historyContext + invalid depth/motion handles (non-aliased UAV + fallback SRVs)
                useNullOptionalInputs = true;
                frame = 2;
                cam.Render();
                yield return null;
                Color centerFallback = ReadPixel(outColorRt, 32, 32);
                Assert.AreEqual(0.25f, centerFallback.r, 0.05f, $"STP no-history R mismatch: {centerFallback}");
                Assert.AreEqual(0.50f, centerFallback.g, 0.05f, $"STP no-history G mismatch: {centerFallback}");
                Assert.AreEqual(0.75f, centerFallback.b, 0.05f, $"STP no-history B mismatch: {centerFallback}");
                }
                finally
                {
#if UNITY_EDITOR
                    EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<V8TestPipeline>(prevGlobalSettings);
#endif
                    if (testGlobalSettings != null)
                        UnityEngine.Object.DestroyImmediate(testGlobalSettings);
                }
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = prevPipeline;
                rg.Cleanup();
                histCtx.Dispose();
                rtSys.Release(inColorH);
                rtSys.Release(inDepthH);
                rtSys.Release(inMotionH);
                rtSys.Release(outColorH);
                rtSys.Dispose();
                inColorRt.Release();
                inDepthRt.Release();
                inMotionRt.Release();
                outColorRt.Release();
                UnityEngine.Object.DestroyImmediate(inColorRt);
                UnityEngine.Object.DestroyImmediate(inDepthRt);
                UnityEngine.Object.DestroyImmediate(inMotionRt);
                UnityEngine.Object.DestroyImmediate(outColorRt);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        private sealed class PoolTestPassData
        {
            public bool SawDefaultResources;
            public bool SawPool;
            public int[] TempArr;
            public MaterialPropertyBlock TempMpb;
        }

        [Test]
        public void RenderGraph_Pool_And_ContractMembers_ZeroSteadyStateAlloc()
        {
            Assert.AreEqual(8, RenderGraph.kMaxMRTCount);

            var rg = new RenderGraph("PoolTestGraph");
            var cmd = new CommandBuffer();
            var rt = new RenderTexture(16, 16, 0, GraphicsFormat.R8G8B8A8_UNorm);
            rt.Create();
            var rth = RTHandles.Alloc(rt);
            try
            {
                int[] firstArr = null;
                MaterialPropertyBlock firstMpb = null;

                for (int frame = 0; frame < 4; frame++)
                {
                    rg.BeginRecording(new RenderGraphParameters
                    {
                        executionName = "PoolFrame",
                        commandBuffer = cmd,
                        currentFrameIndex = frame,
                    });
                    TextureHandle imported = rg.ImportTexture(rth);
                    TextureDesc desc = rg.GetTextureDesc(imported);
                    Assert.AreEqual(16, desc.width);
                    Assert.AreEqual(16, desc.height);

                    using (var builder = rg.AddRasterRenderPass<PoolTestPassData>("PoolCheckPass", out var passData))
                    {
                        passData.SawDefaultResources = false;
                        passData.SawPool = false;
                        passData.TempArr = null;
                        passData.TempMpb = null;
                        builder.SetRenderAttachment(imported, 0, AccessFlags.Write);
                        builder.SetRenderFunc(static (PoolTestPassData data, RasterGraphContext ctx) =>
                        {
                            data.SawDefaultResources = ctx.defaultResources != null;
                            data.SawPool = ctx.renderGraphPool != null;
                            if (ctx.renderGraphPool != null)
                            {
                                data.TempArr = ctx.renderGraphPool.GetTempArray<int>(8);
                                data.TempArr[0] = 42;
                                data.TempMpb = ctx.renderGraphPool.GetTempMaterialPropertyBlock();
                            }
                        });
                    }
                    rg.EndRecordingAndExecute();
                    rg.EndFrame();

                    // Re-verify pooling reuse directly via second pass after warmup
                    if (frame == 0)
                    {
                        // Validate via subsequent frame reuse
                    }
                }

                // Direct verification of pool reuse across EndFrame cycles (0 B steady-state alloc)
                for (int i = 0; i < 3; i++)
                {
                    rg.BeginRecording(new RenderGraphParameters
                    {
                        executionName = "PoolReuse",
                        commandBuffer = cmd,
                        currentFrameIndex = 10 + i,
                    });
                    TextureHandle imported = rg.ImportTexture(rth);
                    PoolTestPassData captured = null;
                    using (var builder = rg.AddRasterRenderPass<PoolTestPassData>("ReusePass", out var passData))
                    {
                        captured = passData;
                        builder.SetRenderAttachment(imported, 0, AccessFlags.Write);
                        builder.SetRenderFunc(static (PoolTestPassData data, RasterGraphContext ctx) =>
                        {
                            data.SawDefaultResources = ctx.defaultResources != null;
                            data.SawPool = ctx.renderGraphPool != null;
                            data.TempArr = ctx.renderGraphPool.GetTempArray<int>(8);
                            data.TempMpb = ctx.renderGraphPool.GetTempMaterialPropertyBlock();
                        });
                    }
                    rg.EndRecordingAndExecute();
                    Assert.IsTrue(captured.SawDefaultResources, "RasterGraphContext.defaultResources must be populated");
                    Assert.IsTrue(captured.SawPool, "RasterGraphContext.renderGraphPool must be populated");
                    Assert.IsNotNull(captured.TempArr);
                    Assert.AreEqual(8, captured.TempArr.Length);
                    Assert.AreEqual(0, captured.TempArr[0], "Pooled temp array must be cleared on reuse");
                    Assert.IsNotNull(captured.TempMpb);
                    if (firstArr == null)
                    {
                        firstArr = captured.TempArr;
                        firstMpb = captured.TempMpb;
                    }
                    else
                    {
                        Assert.AreSame(firstArr, captured.TempArr, "Temp array must be reused from pool with 0 B allocation");
                        Assert.AreSame(firstMpb, captured.TempMpb, "Temp MaterialPropertyBlock must be reused from pool with 0 B allocation");
                    }
                    rg.EndFrame();
                }
            }
            finally
            {
                rg.Cleanup();
                cmd.Release();
                rth.Release();
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        [Test]
        public void CommonUtilities_TrySwap_TryRemoveRange_SerializableEnum_And_BlitParams_Work()
        {
            var list = new List<int> { 10, 20, 30, 40 };
            Assert.IsTrue(list.TrySwap(0, 3, out var err));
            Assert.IsNull(err);
            Assert.AreEqual(40, list[0]);
            Assert.AreEqual(10, list[3]);
            Assert.IsFalse(list.TrySwap(-1, 2, out err));
            Assert.IsNotNull(err);

            Assert.IsTrue(list.TryRemoveElementsInRange(1, 2, out err));
            Assert.IsNull(err);
            Assert.AreEqual(2, list.Count);
            Assert.AreEqual(40, list[0]);
            Assert.AreEqual(10, list[1]);
            Assert.IsFalse(list.TryRemoveElementsInRange(1, 5, out err));
            Assert.IsNotNull(err);

            var se = new SerializableEnum(typeof(MaterialQuality));
            se.value = MaterialQuality.High;
            Assert.AreEqual(MaterialQuality.High, se.value);

            int customTexId = Shader.PropertyToID("_CustomSourceTex");
            int customSbId = Shader.PropertyToID("_CustomScaleBias");
            int customMipId = Shader.PropertyToID("_CustomMip");
            int customSliceId = Shader.PropertyToID("_CustomSlice");
            var blitParams = new RenderGraphUtils.BlitMaterialParameters(
                TextureHandle.nullHandle, TextureHandle.nullHandle,
                Vector2.one, Vector2.zero, null, 0, null,
                RenderGraphUtils.FullScreenGeometryType.ProceduralTriangle,
                customTexId, customSliceId, customMipId, customSbId);
            Assert.AreEqual(customTexId, blitParams.sourceTexturePropertyID);
            Assert.AreEqual(customSbId, blitParams.scaleBiasPropertyID);
            Assert.AreEqual(customMipId, blitParams.sourceMipPropertyID);
            Assert.AreEqual(customSliceId, blitParams.sourceSlicePropertyID);
        }

        [Test]
        public void ColorUtils_ColorBalanceToLMSCoeffs_MatchesVonKriesDirection()
        {
            Vector3 neutral = ColorUtils.ColorBalanceToLMSCoeffs(0f, 0f);
            Assert.AreEqual(1f, neutral.x, 1e-4f);
            Assert.AreEqual(1f, neutral.y, 1e-4f);
            Assert.AreEqual(1f, neutral.z, 1e-4f);

            Vector3 warm = ColorUtils.ColorBalanceToLMSCoeffs(50f, 0f);
            Assert.Greater(warm.x, warm.z, "Positive temperature must warm (L > S)");

            Vector3 cool = ColorUtils.ColorBalanceToLMSCoeffs(-50f, 0f);
            Assert.Greater(cool.z, cool.x, "Negative temperature must cool (S > L)");

            Vector3 tinted = ColorUtils.ColorBalanceToLMSCoeffs(0f, 50f);
            Assert.AreNotEqual(neutral, tinted);
        }

        [UnityTest]
        public IEnumerator ACES_BlackPreservation_And_MidGray_GPUReadback()
        {
            var shader = Shader.Find("Hidden/CoreSRP/Tests/V8AcesProbe");
            Assert.IsNotNull(shader, "V8AcesProbe shader must compile and load");
            var mat = new Material(shader);
            var rt = new RenderTexture(8, 8, 0, GraphicsFormat.R16G16B16A16_SFloat);
            rt.Create();
            var cmd = new CommandBuffer();
            try
            {
                // Pure black (0,0,0) MUST stay black (regression for darkSurround_to_dimSurround 0/0 blue explosion)
                mat.SetVector("_ProbeColor", Vector4.zero);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.magenta);
                cmd.DrawProcedural(Matrix4x4.identity, mat, 0, MeshTopology.Triangles, 3, 1);
                Graphics.ExecuteCommandBuffer(cmd);
                yield return null;

                Color blackOut = ReadPixel(rt, 4, 4);
                Assert.AreEqual(0f, blackOut.r, 1e-3f, $"ACES black R exploded: {blackOut}");
                Assert.AreEqual(0f, blackOut.g, 1e-3f, $"ACES black G exploded: {blackOut}");
                Assert.AreEqual(0f, blackOut.b, 1e-3f, $"ACES black B exploded: {blackOut}");

                // 18% mid-gray -> AMPAS ACES 1.0.3 linear output ~0.10-0.11
                cmd.Clear();
                mat.SetVector("_ProbeColor", new Vector4(0.18f, 0.18f, 0.18f, 1f));
                cmd.SetRenderTarget(rt);
                cmd.DrawProcedural(Matrix4x4.identity, mat, 0, MeshTopology.Triangles, 3, 1);
                Graphics.ExecuteCommandBuffer(cmd);
                yield return null;

                Color grayOut = ReadPixel(rt, 4, 4);
                Assert.Greater(grayOut.r, 0.08f, $"ACES mid-gray R too low: {grayOut}");
                Assert.Less(grayOut.r, 0.14f, $"ACES mid-gray R too high: {grayOut}");
                Assert.AreEqual(grayOut.r, grayOut.g, 0.01f, $"ACES mid-gray must remain neutral: {grayOut}");
                Assert.AreEqual(grayOut.r, grayOut.b, 0.01f, $"ACES mid-gray must remain neutral: {grayOut}");
            }
            finally
            {
                cmd.Release();
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(mat);
            }
        }

        [UnityTest]
        public IEnumerator CoreCopy_AllPasses_CompileAndRenderWithoutMagenta()
        {
            var shader = Shader.Find("Hidden/CoreSRP/CoreCopy");
            Assert.IsNotNull(shader, "Hidden/CoreSRP/CoreCopy must exist");
            Assert.GreaterOrEqual(shader.passCount, 5);
            var mat = new Material(shader);
            var srcTex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var pixels = new Color[64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0.2f, 0.8f, 0.4f, 1f);
            srcTex.SetPixels(pixels);
            srcTex.Apply(false, false);

            var rt = new RenderTexture(16, 16, 0, GraphicsFormat.R16G16B16A16_SFloat);
            rt.Create();
            var cmd = new CommandBuffer();
            try
            {
                // Pass 4 (QuadBilinear) uses VertQuad (4-vertex quad) and previously collided with Blit.hlsl FragQuadBilinear
                var mpb = new MaterialPropertyBlock();
                mpb.SetTexture("_BlitTexture", srcTex);
                mpb.SetVector("_BlitScaleBias", new Vector4(1f, 1f, 0f, 0f));
                mpb.SetVector("_BlitScaleBiasRt", new Vector4(1f, 1f, 0f, 0f));
                mpb.SetFloat("_BlitMipLevel", 0f);
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(false, true, Color.black);
                cmd.DrawProcedural(Matrix4x4.identity, mat, 4, MeshTopology.Quads, 4, 1, mpb);
                Graphics.ExecuteCommandBuffer(cmd);
                yield return null;

                Color outCol = ReadPixel(rt, 8, 8);
                Assert.Greater(outCol.g, 0.5f, $"CoreCopy Pass 4 rendered error/magenta: {outCol}");
                Assert.Less(outCol.r, 0.5f, $"CoreCopy Pass 4 unexpected R: {outCol}");
            }
            finally
            {
                cmd.Release();
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(srcTex);
                UnityEngine.Object.DestroyImmediate(mat);
            }
        }

        [Test]
        public void APV_BindBeforeInit_And_BoundsGuards_DoNotThrow()
        {
            var prv = ProbeReferenceVolume.instance;
            Assert.IsNotNull(prv);
            bool wasInit = prv.isInitialized;
            var cmd = new CommandBuffer();
            try
            {
                if (wasInit) prv.Cleanup();
                // Must bind safe fallback buffers cleanly even when uninitialized
                Assert.DoesNotThrow(() => prv.BindAPVRuntimeResources(cmd, false));
                Graphics.ExecuteCommandBuffer(cmd);
            }
            finally
            {
                cmd.Release();
            }
        }

        [UnityTest]
        public IEnumerator STP_V8R3_LinearHdrEnergyConservation_AutoResolveShaders_AndMotionYSign_GPUReadback()
        {
            // Verify 16-entry Halton(2, 3) jitter sequence bounds and distinctness
            Vector2 j0 = STP.Jit16(0);
            Vector2 j1 = STP.Jit16(1);
            Assert.AreNotEqual(j0, j1, "STP.Jit16 must advance per frame");
            for (int i = 0; i < 16; i++)
            {
                Vector2 j = STP.Jit16(i);
                Assert.That(j.x, Is.InRange(-0.5f, 0.5f));
                Assert.That(j.y, Is.InRange(-0.5f, 0.5f));
            }
            Assert.AreEqual(new Vector2(-.5f, -.5f), j0);
            Assert.AreEqual(-.46875f, STP.Jit16(16).x, 1e-6f);
            Assert.AreEqual(.0925926f, STP.Jit16(16).y, 1e-6f);

            var prevPipeline = GraphicsSettings.defaultRenderPipeline;
            var asset = ScriptableObject.CreateInstance<V8TestPipelineAsset>();
            var camGo = new GameObject("STPV8R3Cam");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            var rtSys = new RTHandleSystem();
            rtSys.Initialize(64, 64);

            var inColorRt = new RenderTexture(32, 32, 0, GraphicsFormat.R16G16B16A16_SFloat);
            inColorRt.Create();
            var inDepthRt = new RenderTexture(32, 32, 0, GraphicsFormat.D24_UNorm_S8_UInt);
            inDepthRt.Create();
            var inMotionRt = new RenderTexture(32, 32, 0, GraphicsFormat.R16G16_SFloat);
            inMotionRt.Create();
            var outColorRt = new RenderTexture(64, 64, 0, GraphicsFormat.R16G16B16A16_SFloat) { enableRandomWrite = true };
            outColorRt.Create();

            var inColorTex = new Texture2D(32, 32, TextureFormat.RGBAHalf, false, true);
            var inMotionTex = new Texture2D(32, 32, TextureFormat.RGBAHalf, false, true);
            var inColorH = rtSys.Alloc(inColorRt);
            var inDepthH = rtSys.Alloc(inDepthRt);
            var inMotionH = rtSys.Alloc(inMotionRt);
            var outColorH = rtSys.Alloc(outColorRt);
            var histCtx = new STP.HistoryContext();
            var motionHistCtx = new STP.HistoryContext();
            var rg = new RenderGraph("STPV8R3Graph");
            try
            {
                var histInfo = new STP.HistoryUpdateInfo
                {
                    preUpscaleSize = new Vector2Int(32, 32),
                    postUpscaleSize = new Vector2Int(64, 64),
                    useHwDrs = false,
                    useTexArray = false,
                };

                // Deliberately do NOT manually register STP.RuntimeResources so Editor AssetDatabase fallback is exercised!
                int frame = 0;
                STP.HistoryContext activeHistCtx = histCtx;
                asset.OnRenderCamera = (context, camera) =>
                {
                    var cmd = CommandBufferPool.Get("STP_V8R3_Test");
                    try
                    {
                        bool hasValidHist = activeHistCtx.Update(ref histInfo);
                        rg.BeginRecording(new RenderGraphParameters
                        {
                            executionName = "STPV8R3Frame",
                            commandBuffer = cmd,
                            scriptableRenderContext = context,
                            currentFrameIndex = frame,
                        });
                        var cfg = new STP.Config
                        {
                            inputColor = rg.ImportTexture(inColorH),
                            inputDepth = rg.ImportTexture(inDepthH),
                            inputMotion = rg.ImportTexture(inMotionH),
                            destination = rg.ImportTexture(outColorH),
                            historyContext = activeHistCtx,
                            currentImageSize = new Vector2Int(32, 32),
                            priorImageSize = new Vector2Int(32, 32),
                            outputImageSize = new Vector2Int(64, 64),
                            frameIndex = frame,
                            hasValidHistory = hasValidHist,
                        };
                        STP.Execute(rg, ref cfg);
                        rg.EndRecordingAndExecute();
                        rg.EndFrame();
                        context.ExecuteCommandBuffer(cmd);
                        context.Submit();
                    }
                    finally
                    {
                        CommandBufferPool.Release(cmd);
                    }
                };

                GraphicsSettings.defaultRenderPipeline = asset;
                yield return null;

                // 1. Auto-resolve compute shaders + Linear HDR energy conservation vs Reinhard Jensen darkening & fallback blit:
                //    Frame 0: 2px horizontal HDR stripes (20 vs 1). Frame 1: swap stripes (1 vs 20) with zero velocity.
                //    Every interior pixel's 3x3 neighborhood spans [1, 20], so history is unclipped.
                //    - Fallback blit outputs cur=1 on even bands (min < 1.5), whereas STP compute blends with history=20.
                //    - Reinhard tonemap blending suffers severe Jensen darkening on (20, 1) (spatial mean drops to ~5.5..7.0).
                //    - Linear HDR STP preserves the arithmetic mean (20 + 1) / 2 = 10.5.
                var pix = new Color[32 * 32];
                var zeroMotion = new Color[32 * 32];
                for (int y = 0; y < 32; y++)
                {
                    float v = ((y / 2) % 2 == 0) ? 20.0f : 1.0f;
                    for (int x = 0; x < 32; x++)
                    {
                        pix[y * 32 + x] = new Color(v, v, v, 1.0f);
                        zeroMotion[y * 32 + x] = Color.black;
                    }
                }
                inColorTex.SetPixels(pix);
                inColorTex.Apply(false, false);
                inMotionTex.SetPixels(zeroMotion);
                inMotionTex.Apply(false, false);
                Graphics.Blit(inColorTex, inColorRt);
                Graphics.Blit(inMotionTex, inMotionRt);
                frame = 0;
                cam.Render();
                yield return null;

                // Swap stripes on Frame 1
                for (int y = 0; y < 32; y++)
                {
                    float v = ((y / 2) % 2 == 0) ? 1.0f : 20.0f;
                    for (int x = 0; x < 32; x++)
                        pix[y * 32 + x] = new Color(v, v, v, 1.0f);
                }
                inColorTex.SetPixels(pix);
                inColorTex.Apply(false, false);
                Graphics.Blit(inColorTex, inColorRt);
                frame = 1;
                cam.Render();
                yield return null;

                // Readback interior 16x16 block (4 full 4px output stripe periods)
                var prevActive = RenderTexture.active;
                RenderTexture.active = outColorRt;
                var rbEnergy = new Texture2D(64, 64, TextureFormat.RGBAFloat, false, true);
                rbEnergy.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                rbEnergy.Apply(false, false);
                RenderTexture.active = prevActive;
                try
                {
                    double sumR = 0.0;
                    float minR = float.MaxValue;
                    int count = 0;
                    for (int y = 24; y < 40; y++)
                    {
                        for (int x = 24; x < 40; x++)
                        {
                            Color c = rbEnergy.GetPixel(x, y);
                            Assert.IsFalse(float.IsNaN(c.r) || float.IsInfinity(c.r), $"STP output must be finite at ({x},{y}): {c}");
                            sumR += c.r;
                            if (c.r < minR) minR = c.r;
                            count++;
                        }
                    }
                    float meanR = (float)(sumR / count);
                    // Linear blend preserves arithmetic mean ~10.5 (Reinhard tonemap crushes this to < 7.5)
                    Assert.Greater(meanR, 9.0f, $"Linear HDR STP must conserve mean energy ~10.5 (Reinhard darkens <7.5); got mean={meanR:F3}, min={minR:F3}");
                    Assert.Less(meanR, 12.0f, $"Linear HDR STP mean energy must not overshoot; got mean={meanR:F3}");
                    // Compute TAA must actually blend history (20) into cur (1); fallback blit would yield minR ~ 1.0
                    Assert.Greater(minR, 2.5f, $"STP compute TAA must blend history into swapped band (fallback blit gives ~1.0); got minR={minR:F3}, mean={meanR:F3}");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(rbEnergy);
                }

                // 2. Motion Y-sign control (UNITY_UV_STARTS_AT_TOP):
                //    Frame A (fresh history): bright green (0, 10, 0) in bottom band y in [4..11] (bottom-up UV ~0.25),
                //    black (0, 0, 0) in top band y in [20..27] (bottom-up UV ~0.75).
                //    Frame B: middle band y in [12..19] has alternating (0,10,0)/(0,1,0) so variance box spans [0,10],
                //    with left half motion.y = +0.25 (reprojects from bottom = BRIGHT) and right half motion.y = -0.25
                //    (reprojects from top = DARK). Inverted Y-sign swaps left and right and fails this check!
                activeHistCtx = motionHistCtx;
                for (int y = 0; y < 32; y++)
                {
                    bool bottomBand = (y >= 4 && y <= 11);
                    for (int x = 0; x < 32; x++)
                    {
                        pix[y * 32 + x] = bottomBand ? new Color(0f, 10f, 0f, 1f) : Color.black;
                        zeroMotion[y * 32 + x] = Color.black;
                    }
                }
                inColorTex.SetPixels(pix);
                inColorTex.Apply(false, false);
                inMotionTex.SetPixels(zeroMotion);
                inMotionTex.Apply(false, false);
                Graphics.Blit(inColorTex, inColorRt);
                Graphics.Blit(inMotionTex, inMotionRt);
                frame = 0;
                cam.Render();
                yield return null;

                var splitMotion = new Color[32 * 32];
                for (int y = 0; y < 32; y++)
                {
                    bool midBand = (y >= 12 && y <= 19);
                    float gVal = midBand ? ((y % 2 == 0) ? 10.0f : 1.0f) : 0.0f;
                    for (int x = 0; x < 32; x++)
                    {
                        pix[y * 32 + x] = new Color(0f, gVal, 0f, 1f);
                        float vy = (x < 16) ? 0.25f : -0.25f;
                        splitMotion[y * 32 + x] = new Color(0f, vy, 0f, 0f);
                    }
                }
                inColorTex.SetPixels(pix);
                inColorTex.Apply(false, false);
                inMotionTex.SetPixels(splitMotion);
                inMotionTex.Apply(false, false);
                Graphics.Blit(inColorTex, inColorRt);
                Graphics.Blit(inMotionTex, inMotionRt);
                frame = 1;
                cam.Render();
                yield return null;

                RenderTexture.active = outColorRt;
                var rbMotion = new Texture2D(64, 64, TextureFormat.RGBAFloat, false, true);
                rbMotion.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                rbMotion.Apply(false, false);
                RenderTexture.active = prevActive;
                try
                {
                    double leftG = 0.0, rightG = 0.0;
                    int cnt = 0;
                    for (int y = 28; y < 36; y++)
                    {
                        for (int x = 10; x < 22; x++)
                        {
                            leftG += rbMotion.GetPixel(x, y).g;
                            rightG += rbMotion.GetPixel(x + 32, y).g;
                            cnt++;
                        }
                    }
                    float avgLeftG = (float)(leftG / cnt);
                    float avgRightG = (float)(rightG / cnt);
                    Assert.Greater(avgLeftG, avgRightG + 1.5f,
                        $"Positive bottom-up velocity (+0.25, left) must reproject from bright bottom stripe while -0.25 (right) pulls from dark top stripe (leftG={avgLeftG:F3}, rightG={avgRightG:F3})");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(rbMotion);
                }
            }
            finally
            {
                GraphicsSettings.defaultRenderPipeline = prevPipeline;
                rg.Cleanup();
                histCtx.Dispose();
                motionHistCtx.Dispose();
                inColorH.Release();
                inDepthH.Release();
                inMotionH.Release();
                outColorH.Release();
                rtSys.Dispose();
                inColorRt.Release();
                inDepthRt.Release();
                inMotionRt.Release();
                outColorRt.Release();
                UnityEngine.Object.DestroyImmediate(inColorTex);
                UnityEngine.Object.DestroyImmediate(inMotionTex);
                UnityEngine.Object.DestroyImmediate(inColorRt);
                UnityEngine.Object.DestroyImmediate(inDepthRt);
                UnityEngine.Object.DestroyImmediate(inMotionRt);
                UnityEngine.Object.DestroyImmediate(outColorRt);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        [UnityTest]
        public IEnumerator STP_V8R4_UnboundedHaltonJitter_AndReversedZClosestDepthDilation()
        {
            // 1. Verify unbounded Halton(2, 3) sequence at frameIndex=55 (index 54) differs from the next jitter sample
            float hx54 = HaltonSequence.Get(54, 2) - 0.5f;
            float hy54 = HaltonSequence.Get(54, 3) - 0.5f;
            Assert.AreEqual(-0.078125f, hx54, 1e-6f, "Halton(54, 2) - 0.5 mismatch");
            Assert.AreEqual(-0.47530864f, hy54, 1e-6f, "Halton(54, 3) - 0.5 mismatch");
            Vector2 next = STP.Jit16(55);
            Assert.Greater(Mathf.Abs(hx54 - next.x) + Mathf.Abs(hy54 - next.y), 0.05f,
                "Unbounded Halton sequence at frame 55 must diverge from the next sample");

            // 2. Verify StpSetup.compute runtime _StpPlatformParams reversed-Z closest-depth dilation:
            //    On reversed-Z platforms (Vulkan/Metal/D3D), depth=0.9 is CLOSER than depth=0.1.
            //    When pixel (x=16, y=16) has background depth (0.1) and motion (-0.25 -> dark top band),
            //    while its immediate neighbor (x=17, y=16) has closer foreground depth (0.9) and motion (+0.25 -> bright bottom band),
            //    3x3 closest-depth dilation MUST pick the closer pixel's velocity (+0.25)!
            //    Before R4, #if defined(UNITY_REVERSED_Z) was undefined in compute shaders so it picked the FARTHEST pixel.
            var prevPipeline = GraphicsSettings.defaultRenderPipeline;
            var asset = ScriptableObject.CreateInstance<V8TestPipelineAsset>();
            var camGo = new GameObject("STPR4DilationCam");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            var rtSys = new RTHandleSystem();
            rtSys.Initialize(64, 64);

            var inColorRt = new RenderTexture(32, 32, 0, GraphicsFormat.R16G16B16A16_SFloat);
            inColorRt.Create();
            var inDepthRt = new RenderTexture(32, 32, 0, GraphicsFormat.R32_SFloat);
            inDepthRt.Create();
            var inMotionRt = new RenderTexture(32, 32, 0, GraphicsFormat.R16G16_SFloat);
            inMotionRt.Create();
            var outColorRt = new RenderTexture(64, 64, 0, GraphicsFormat.R16G16B16A16_SFloat) { enableRandomWrite = true };
            outColorRt.Create();

            var inColorTex = new Texture2D(32, 32, TextureFormat.RGBAFloat, false, true);
            var inDepthTex = new Texture2D(32, 32, TextureFormat.RFloat, false, true);
            var inMotionTex = new Texture2D(32, 32, TextureFormat.RGBAFloat, false, true);

            var inColorH = rtSys.Alloc(inColorRt);
            var inDepthH = rtSys.Alloc(inDepthRt);
            var inMotionH = rtSys.Alloc(inMotionRt);
            var outColorH = rtSys.Alloc(outColorRt);
            var histCtx = new STP.HistoryContext();
            var rg = new RenderGraph("STPR4DilationGraph");
            V8TestGlobalSettings testGlobalSettings = null;
#if UNITY_EDITOR
            var prevGlobalSettings = GraphicsSettings.GetSettingsForRenderPipeline<V8TestPipeline>();
            var setupCS = AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpSetup.compute");
            var preTaaCS = AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpPreTaa.compute");
            var taaCS = AssetDatabase.LoadAssetAtPath<ComputeShader>("Packages/com.unity.render-pipelines.core/Runtime/STP/StpTaa.compute");
            var stpResType = typeof(STP).GetNestedType("RuntimeResources", BindingFlags.NonPublic | BindingFlags.Public);
            var stpRes = (IRenderPipelineGraphicsSettings)Activator.CreateInstance(stpResType);
            stpResType.GetField("m_setupCS", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(stpRes, setupCS);
            stpResType.GetField("m_preTaaCS", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(stpRes, preTaaCS);
            stpResType.GetField("m_taaCS", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(stpRes, taaCS);
            testGlobalSettings = ScriptableObject.CreateInstance<V8TestGlobalSettings>();
            testGlobalSettings.AddSetting(stpRes);
            EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<V8TestPipeline>(testGlobalSettings);
#endif
            try
            {
                var histInfo = new STP.HistoryUpdateInfo
                {
                    preUpscaleSize = new Vector2Int(32, 32),
                    postUpscaleSize = new Vector2Int(64, 64),
                    useHwDrs = false,
                    useTexArray = false,
                };

                int frame = 0;
                asset.OnRenderCamera = (context, camera) =>
                {
                    var cmd = CommandBufferPool.Get("STP_R4Dilation");
                    try
                    {
                        bool hasValidHist = histCtx.Update(ref histInfo);
                        rg.BeginRecording(new RenderGraphParameters
                        {
                            executionName = "STPR4Frame",
                            commandBuffer = cmd,
                            scriptableRenderContext = context,
                            currentFrameIndex = frame,
                        });
                        var cfg = new STP.Config
                        {
                            inputColor = rg.ImportTexture(inColorH),
                            inputDepth = rg.ImportTexture(inDepthH),
                            inputMotion = rg.ImportTexture(inMotionH),
                            destination = rg.ImportTexture(outColorH),
                            historyContext = histCtx,
                            currentImageSize = new Vector2Int(32, 32),
                            priorImageSize = new Vector2Int(32, 32),
                            outputImageSize = new Vector2Int(64, 64),
                            frameIndex = frame,
                            hasValidHistory = hasValidHist && frame > 0,
                        };
                        STP.Execute(rg, ref cfg);
                        rg.EndRecordingAndExecute();
                        rg.EndFrame();
                        context.ExecuteCommandBuffer(cmd);
                        context.Submit();
                    }
                    finally
                    {
                        CommandBufferPool.Release(cmd);
                    }
                };

                GraphicsSettings.defaultRenderPipeline = asset;

                // Frame 0: bright green bottom band (y in [4..11]), dark top band (y in [20..27])
                var pix = new Color[32 * 32];
                var dep = new Color[32 * 32];
                var mot = new Color[32 * 32];
                float nearDepth = SystemInfo.usesReversedZBuffer ? 0.9f : 0.1f;
                float farDepth = SystemInfo.usesReversedZBuffer ? 0.1f : 0.9f;
                for (int y = 0; y < 32; y++)
                {
                    bool bottomBand = (y >= 4 && y <= 11);
                    for (int x = 0; x < 32; x++)
                    {
                        pix[y * 32 + x] = bottomBand ? new Color(0f, 10f, 0f, 1f) : Color.black;
                        dep[y * 32 + x] = new Color(farDepth, 0f, 0f, 1f);
                        mot[y * 32 + x] = Color.black;
                    }
                }
                inColorTex.SetPixels(pix); inColorTex.Apply(false, false);
                inDepthTex.SetPixels(dep); inDepthTex.Apply(false, false);
                inMotionTex.SetPixels(mot); inMotionTex.Apply(false, false);
                Graphics.Blit(inColorTex, inColorRt);
                Graphics.Blit(inDepthTex, inDepthRt);
                Graphics.Blit(inMotionTex, inMotionRt);
                frame = 0;
                cam.Render();
                yield return null;

                // Frame 1: middle band (y in [12..19]) alternating (0,10,0)/(0,1,0) so variance spans [0,10].
                // Every 2nd pixel (even x) is FAR with vy=-0.25 (dark top); odd x is NEAR with vy=+0.25 (bright bottom).
                // Under correct closest-depth 3x3 dilation, EVERY pixel in the middle band dilates NEAR (vy=+0.25 -> bright)!
                // Under inverted-Z dilation, EVERY pixel dilates FAR (vy=-0.25 -> dark)!
                for (int y = 0; y < 32; y++)
                {
                    bool midBand = (y >= 12 && y <= 19);
                    float gVal = midBand ? ((y % 2 == 0) ? 10.0f : 1.0f) : 0.0f;
                    for (int x = 0; x < 32; x++)
                    {
                        bool isNear = (x % 2 == 1);
                        pix[y * 32 + x] = new Color(0f, gVal, 0f, 1f);
                        dep[y * 32 + x] = new Color(isNear ? nearDepth : farDepth, 0f, 0f, 1f);
                        mot[y * 32 + x] = new Color(0f, isNear ? 0.25f : -0.25f, 0f, 0f);
                    }
                }
                inColorTex.SetPixels(pix); inColorTex.Apply(false, false);
                inDepthTex.SetPixels(dep); inDepthTex.Apply(false, false);
                inMotionTex.SetPixels(mot); inMotionTex.Apply(false, false);
                Graphics.Blit(inColorTex, inColorRt);
                Graphics.Blit(inDepthTex, inDepthRt);
                Graphics.Blit(inMotionTex, inMotionRt);
                frame = 1;
                cam.Render();
                yield return null;

                var prevActive = RenderTexture.active;
                RenderTexture.active = outColorRt;
                var rb = new Texture2D(64, 64, TextureFormat.RGBAFloat, false, true);
                rb.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
                rb.Apply(false, false);
                RenderTexture.active = prevActive;
                try
                {
                    double sumG = 0.0;
                    int cnt = 0;
                    for (int y = 28; y < 36; y++)
                    {
                        for (int x = 16; x < 48; x++)
                        {
                            sumG += rb.GetPixel(x, y).g;
                            cnt++;
                        }
                    }
                    float avgG = (float)(sumG / cnt);
                    Assert.Greater(avgG, 6.2f,
                        $"StpSetup 3x3 closest-depth dilation must select near depth ({nearDepth}) velocity +0.25 (bright history), not far depth ({farDepth}) -0.25 (dark); got avgG={avgG:F3}");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(rb);
                }
            }
            finally
            {
#if UNITY_EDITOR
                EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<V8TestPipeline>(prevGlobalSettings);
#endif
                if (testGlobalSettings != null)
                    UnityEngine.Object.DestroyImmediate(testGlobalSettings);
                GraphicsSettings.defaultRenderPipeline = prevPipeline;
                rg.Cleanup();
                histCtx.Dispose();
                inColorH.Release();
                inDepthH.Release();
                inMotionH.Release();
                outColorH.Release();
                rtSys.Dispose();
                inColorRt.Release();
                inDepthRt.Release();
                inMotionRt.Release();
                outColorRt.Release();
                UnityEngine.Object.DestroyImmediate(inColorTex);
                UnityEngine.Object.DestroyImmediate(inDepthTex);
                UnityEngine.Object.DestroyImmediate(inMotionTex);
                UnityEngine.Object.DestroyImmediate(inColorRt);
                UnityEngine.Object.DestroyImmediate(inDepthRt);
                UnityEngine.Object.DestroyImmediate(inMotionRt);
                UnityEngine.Object.DestroyImmediate(outColorRt);
                UnityEngine.Object.DestroyImmediate(camGo);
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void VersionHlsl_DefinesMajorMinorAndComparisonMacros()
        {
            string versionPath = null;
            string[] candidates = new[]
            {
                System.IO.Path.GetFullPath("Packages/com.unity.render-pipelines.core/ShaderLibrary/Version.hlsl"),
                System.IO.Path.GetFullPath("Packages/com.unbound.render-pipelines.core/ShaderLibrary/Version.hlsl"),
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (System.IO.File.Exists(candidates[i]))
                {
                    versionPath = candidates[i];
                    break;
                }
            }
            if (versionPath == null)
            {
                string envStore = Environment.GetEnvironmentVariable("UNBOUND_UNBOUND_PACKAGES");
                if (!string.IsNullOrEmpty(envStore))
                {
                    foreach (var root in envStore.Split(System.IO.Path.PathSeparator))
                    {
                        if (string.IsNullOrWhiteSpace(root)) continue;
                        string direct = System.IO.Path.Combine(root, "com.unbound.render-pipelines.core@17.0", "ShaderLibrary", "Version.hlsl");
                        if (System.IO.File.Exists(direct))
                        {
                            versionPath = direct;
                            break;
                        }
                    }
                }
            }
            Assert.IsNotNull(versionPath, "Could not locate com.unbound.render-pipelines.core ShaderLibrary/Version.hlsl");
            string text = System.IO.File.ReadAllText(versionPath);
            StringAssert.Contains("#define SHADER_LIBRARY_VERSION_MAJOR 17", text);
            StringAssert.Contains("#define SHADER_LIBRARY_VERSION_MINOR 0", text);
            StringAssert.Contains("#define VERSION_GREATER_EQUAL(major, minor)", text);
            StringAssert.Contains("#define VERSION_GREATER(major, minor)", text);
            StringAssert.Contains("#define VERSION_LOWER(major, minor)", text);
            StringAssert.Contains("#define VERSION_LOWER_EQUAL(major, minor)", text);
            StringAssert.Contains("#define VERSION_EQUAL(major, minor)", text);
        }

        private static bool TrySetUnboundGpuShaderCapsOverride(uint? value, out uint? prev)
        {
            var nativeType = Type.GetType("Unbound.Runtime.Native, UnityEngine.CoreModule", throwOnError: false);
            var field = nativeType?.GetField("GpuShaderCapsOverride", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null)
            {
                prev = null;
                return false;
            }
            prev = (uint?)field.GetValue(null);
            field.SetValue(null, value);
            return true;
        }

        [Test]
        public void Gles30_NoCompute_CoreUtilsEmptyResourcesAndProbeVolume_DoNotThrow()
        {
            // Simulate OpenGL ES 3.0 (supportsComputeShaders == false, graphicsShaderLevel == 45).
            const uint kGles30NoComputeCaps = 0x80000000u | (4u << 16) | (1u << 20);
            const uint kComputeCapableCaps = 0x80000000u | (1u << 3) | (4u << 16) | (1u << 20);
            if (!TrySetUnboundGpuShaderCapsOverride(kGles30NoComputeCaps, out uint? prevCaps))
                Assert.Ignore("Requires Unbound GpuShaderCapsOverride to emulate GLES 3.0 without compute shaders.");

            var pv = ProbeReferenceVolume.instance;
            var cmd = new CommandBuffer { name = "Gles30ApvBindTest" };
            try
            {
                Assert.IsFalse(SystemInfo.supportsComputeShaders, "Test override must disable compute shaders");
                Assert.IsNull(CoreUtils.emptyBuffer, "CoreUtils.emptyBuffer must return null instead of throwing on GLES 3.0");
                Assert.IsNull(CoreUtils.emptyUAV, "CoreUtils.emptyUAV must return null instead of throwing on GLES 3.0");

                var pvParams = new ProbeVolumeSystemParameters
                {
                    memoryBudget = ProbeVolumeTextureMemoryBudget.MemoryBudgetLow,
                    blendingMemoryBudget = ProbeVolumeBlendingTextureMemoryBudget.MemoryBudgetLow,
                    shBands = ProbeVolumeSHBands.SphericalHarmonicsL1,
                };
                Assert.DoesNotThrow(() => pv.Initialize(in pvParams));
                Assert.IsFalse(pv.isInitialized, "ProbeReferenceVolume must stay uninitialized when compute shaders are unsupported");
                Assert.DoesNotThrow(() => pv.BindAPVRuntimeResources(cmd, false));
                Assert.DoesNotThrow(() => pv.BindAPVRuntimeResources(cmd, true));

                // Control: compute-capable device allocates valid emptyBuffer and emptyUAV.
                TrySetUnboundGpuShaderCapsOverride(kComputeCapableCaps, out _);
                Assert.IsTrue(SystemInfo.supportsComputeShaders, "Control override must enable compute shaders");
                Assert.IsNotNull(CoreUtils.emptyBuffer, "CoreUtils.emptyBuffer must allocate when compute shaders are supported");
                Assert.IsTrue(CoreUtils.emptyBuffer.IsValid());
                Assert.IsNotNull(CoreUtils.emptyUAV, "CoreUtils.emptyUAV must allocate when compute shaders are supported");
            }
            finally
            {
                cmd.Release();
                pv.Cleanup();
                TrySetUnboundGpuShaderCapsOverride(prevCaps, out _);
            }
        }
    }
}
