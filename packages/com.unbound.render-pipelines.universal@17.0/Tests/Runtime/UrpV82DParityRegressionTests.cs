using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public class UrpV82DParityRegressionTests
    {
        private readonly List<UnityEngine.Object> m_CreatedObjects = new List<UnityEngine.Object>();
        private readonly List<ComputeBuffer> m_CreatedBuffers = new List<ComputeBuffer>();
        private RenderPipelineAsset m_PrevRP;
        private RenderPipelineAsset m_PrevQualityRP;

        [SetUp]
        public void SetUp()
        {
            m_PrevRP = GraphicsSettings.defaultRenderPipeline;
            m_PrevQualityRP = QualitySettings.renderPipeline;
        }

        [TearDown]
        public void TearDown()
        {
            GraphicsSettings.defaultRenderPipeline = m_PrevRP;
            QualitySettings.renderPipeline = m_PrevQualityRP;

            for (int i = m_CreatedBuffers.Count - 1; i >= 0; i--)
                m_CreatedBuffers[i]?.Release();
            m_CreatedBuffers.Clear();

            for (int i = m_CreatedObjects.Count - 1; i >= 0; i--)
            {
                if (m_CreatedObjects[i] != null)
                {
                    if (m_CreatedObjects[i] is RenderTexture rt)
                        rt.Release();
                    UnityEngine.Object.DestroyImmediate(m_CreatedObjects[i]);
                }
            }
            m_CreatedObjects.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) m_CreatedObjects.Add(obj);
            return obj;
        }

        private ComputeBuffer TrackBuffer(ComputeBuffer buf)
        {
            if (buf != null) m_CreatedBuffers.Add(buf);
            return buf;
        }

        private static Texture2D ReadBack(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        private static Color SampleUV(Texture2D tex, float u, float v)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(u * (tex.width - 1)), 0, tex.width - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(v * (tex.height - 1)), 0, tex.height - 1);
            return tex.GetPixel(x, y);
        }

        private UniversalRenderPipelineAsset CreatePipeline(Renderer2DData rendererData, bool hdr = false)
        {
            var asset = Track(UniversalRenderPipelineAsset.Create(rendererData));
            asset.supportsHDR = hdr;
            asset.colorGradingMode = hdr ? ColorGradingMode.HighDynamicRange : ColorGradingMode.LowDynamicRange;
            asset.shadowDistance = 0f;
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;
            return asset;
        }

        private Texture2D MakeSolidTex(Color c, bool linear = false)
        {
            var tex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false, linear));
            var pixels = new Color[16];
            for (int i = 0; i < 16; i++) pixels[i] = c;
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private Texture2D MakeNormalTex(Vector3 normalTS)
        {
            Vector3 n = normalTS.normalized;
            // Standard RGBA normal map encoding: UnpackNormal reads rgb * 2 - 1 (with alpha = 1)
            Color enc = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            return MakeSolidTex(enc, linear: true);
        }

        private Sprite MakeQuadSprite(Texture2D tex)
        {
            return Track(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width));
        }

        private static string ResolveUrpPackageRoot()
        {
            string virtualPath = Path.GetFullPath("Packages/com.unity.render-pipelines.universal");
            if (Directory.Exists(virtualPath))
                return virtualPath;

            string unboundVirtual = Path.GetFullPath("Packages/com.unbound.render-pipelines.universal");
            if (Directory.Exists(unboundVirtual))
                return unboundVirtual;

            string cacheRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".cache", "unbound", "unbound-packages", "com.unbound.render-pipelines.universal@17.0");
            if (Directory.Exists(cacheRoot))
                return cacheRoot;

            return null;
        }

        // 1. All 6 VFX PassForward2D.template files: HLSLPROGRAM, #pragma target 4.5, *ForwardCommon.template, ENDHLSL
        [Test]
        public void Vfx2D_AllSixPassForward2DTemplates_HaveHlslProgramTarget45AndForwardCommonInclude()
        {
            string pkgRoot = ResolveUrpPackageRoot();
            Assert.IsNotNull(pkgRoot, "Could not resolve URP package root directory");

            string passesPath = Path.Combine(pkgRoot, "Editor", "VFXGraph", "Shaders", "VFXPasses.template");
            Assert.IsTrue(File.Exists(passesPath), $"Missing VFXPasses.template at {passesPath}");
            string passesText = File.ReadAllText(passesPath);
            StringAssert.Contains("${VFXBegin:VFXPassForward2D}\"Universal2D\"${VFXEnd}", passesText,
                "VFXPasses.template must map VFXPassForward2D to \"Universal2D\"");

            var expectedTemplates = new (string dir, string expectedInclude)[]
            {
                ("ParticlePlanarPrimitives", "Shaders/ParticlePlanarPrimitives/PassForwardCommon.template"),
                ("ParticleMeshes", "Shaders/ParticleMeshes/PassForwardCommon.template"),
                ("ParticleLines", "Shaders/ParticleLines/PassForwardCommon.template"),
                ("ParticleLinesSW", "Shaders/ParticleLinesSW/PassForwardCommon.template"),
                ("ParticlePoints", "Shaders/ParticlePoints/PassForwardCommon.template"),
                ("ParticleHexahedron", "Shaders/ParticleHexahedron/PassBasicForwardCommon.template"),
            };

            foreach (var (dir, expectedInclude) in expectedTemplates)
            {
                string tplPath = Path.Combine(pkgRoot, "Editor", "VFXGraph", "Shaders", "Templates", dir, "PassForward2D.template");
                Assert.IsTrue(File.Exists(tplPath), $"Missing template: {tplPath}");
                string text = File.ReadAllText(tplPath);

                StringAssert.Contains("Pass", text, $"{dir}/PassForward2D.template must declare a Pass block");
                StringAssert.Contains("\"LightMode\" = ${VFXPassForward2D}", text,
                    $"{dir}/PassForward2D.template must tag LightMode = ${{VFXPassForward2D}}");

                int hlslStart = text.IndexOf("HLSLPROGRAM", StringComparison.Ordinal);
                int targetIdx = text.IndexOf("#pragma target 4.5", StringComparison.Ordinal);
                int includeIdx = text.IndexOf($"${{VFXInclude(\"{expectedInclude}\")}}", StringComparison.Ordinal);
                int hlslEnd = text.IndexOf("ENDHLSL", StringComparison.Ordinal);

                Assert.GreaterOrEqual(hlslStart, 0, $"{dir}/PassForward2D.template missing HLSLPROGRAM");
                Assert.Greater(targetIdx, hlslStart, $"{dir}/PassForward2D.template missing #pragma target 4.5 inside HLSLPROGRAM");
                Assert.Greater(includeIdx, targetIdx, $"{dir}/PassForward2D.template must include {expectedInclude}");
                Assert.Greater(hlslEnd, includeIdx, $"{dir}/PassForward2D.template missing ENDHLSL after include");
                Assert.IsFalse(text.Contains("Pass.template"),
                    $"{dir}/PassForward2D.template must NOT include vertex-only Pass.template");
            }
        }

        // 2. Sprite-Lit-Default NormalsRendering pass:
        //    (a) Negative X scale tangent basis without GetOddNegativeScale()
        //    (b) unity_SpriteProps.xy flip symmetry
        //    (c) SKINNED_SPRITE GPU vertex skinning in NormalsRendering
        //    (d) Vertex/renderer color alpha modulation into _NormalMap
        [UnityTest]
        public IEnumerator Gpu2D_NormalsRendering_SkinnedSprite_NegativeScaleBasis_SpritePropsFlip_AndAlphaModulation()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            r2d.lightBlendStyles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            CreatePipeline(r2d, hdr: false);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("Cam2D_V8Normals"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;

            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            Assert.IsNotNull(shader, "Sprite-Lit-Default shader must resolve");

            var whiteTex = MakeSolidTex(Color.white);
            var whiteSprite = MakeQuadSprite(whiteTex);

            var nmQualField = typeof(Light2D).GetField("m_NormalMapQuality", BindingFlags.Instance | BindingFlags.NonPublic);
            var nmDistField = typeof(Light2D).GetField("m_NormalMapDistance", BindingFlags.Instance | BindingFlags.NonPublic);
            var outerRadField = typeof(Light2D).GetField("m_PointLightOuterRadius", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(nmQualField, "Light2D.m_NormalMapQuality field must exist");

            var lightGo = Track(new GameObject("PointLight2D_Normals"));
            var pt = lightGo.AddComponent<Light2D>();
            pt.lightType = Light2D.LightType.Point;
            pt.color = Color.white;
            pt.intensity = 2.0f;
            pt.blendStyleIndex = 0;
            pt.falloffIntensity = 0.0f;
            nmQualField.SetValue(pt, Light2D.NormalMapQuality.Accurate);
            nmDistField?.SetValue(pt, 0.15f);
            outerRadField?.SetValue(pt, 20f);

            // --- Control A: Negative X scale tangent basis (no GetOddNegativeScale inversion) ---
            // With normalOS=(0,0,-1), tangentOS=(1,0,0,-1), scale=(-6,6,1):
            //   normalWS=(0,0,-1), tangentWS=(-1,0,0), bitangentWS=cross(N,T)*tangentOS.w=(0,-1,0).
            // A normal map with normalTS=(0, +0.92, +0.39) must map to normalWS=(0, -0.92, -0.39) (pointing DOWN),
            // so a light BELOW (0,-3,0) must illuminate brighter than a light ABOVE (0,+3,0).
            var upNormalTex = MakeNormalTex(new Vector3(0f, 0.92f, 0.39f));
            var mirroredMat = Track(new Material(shader));
            mirroredMat.SetTexture("_NormalMap", upNormalTex);
            // Explicitly supply negative-scale parity sign (-1) to ensure NormalsRendering does NOT apply GetOddNegativeScale()
            mirroredMat.SetVector("unity_WorldTransformParams", new Vector4(0f, 0f, 0f, -1f));

            var mirroredGo = Track(new GameObject("MirroredSprite"));
            mirroredGo.transform.position = Vector3.zero;
            mirroredGo.transform.localScale = new Vector3(-6f, 6f, 1f);
            var mirroredSr = mirroredGo.AddComponent<SpriteRenderer>();
            mirroredSr.sprite = whiteSprite;
            mirroredSr.sharedMaterial = mirroredMat;

            lightGo.transform.position = new Vector3(0f, 3f, 0f);
            cam.Render();
            yield return null;
            var texAbove = Track(ReadBack(rt));
            Color cAbove = SampleUV(texAbove, 0.5f, 0.5f);

            lightGo.transform.position = new Vector3(0f, -3f, 0f);
            cam.Render();
            yield return null;
            var texBelow = Track(ReadBack(rt));
            Color cBelow = SampleUV(texBelow, 0.5f, 0.5f);

            Assert.Greater(cBelow.r, cAbove.r + 0.30f,
                $"Mirrored (-X scale) sprite with +Y normalTS must compute bitangentWS without GetOddNegativeScale (below={cBelow}, above={cAbove})");

            mirroredGo.SetActive(false);

            // --- Control B: unity_SpriteProps.xy flip symmetry in NormalsRenderingShared ---
            // Unscaled sprite with normalTS pointing RIGHT (+0.95, 0, +0.31), light on RIGHT (+3, 0, 0).
            var rightNormalTex = MakeNormalTex(new Vector3(0.95f, 0f, 0.31f));
            var flipMat = Track(new Material(shader));
            flipMat.SetTexture("_NormalMap", rightNormalTex);

            var flipGo = Track(new GameObject("FlipPropsSprite"));
            flipGo.transform.position = Vector3.zero;
            flipGo.transform.localScale = new Vector3(6f, 6f, 1f);
            var flipSr = flipGo.AddComponent<SpriteRenderer>();
            flipSr.sprite = whiteSprite;
            flipSr.sharedMaterial = flipMat;

            lightGo.transform.position = new Vector3(3f, 0f, 0f);
            flipMat.SetVector("unity_SpriteProps", new Vector4(1f, 1f, -1f, 0f));
            cam.Render();
            yield return null;
            var texUnflipped = Track(ReadBack(rt));
            Color cUnflipped = SampleUV(texUnflipped, 0.5f, 0.5f);

            flipMat.SetVector("unity_SpriteProps", new Vector4(-1f, 1f, -1f, 0f));
            cam.Render();
            yield return null;
            var texFlipped = Track(ReadBack(rt));
            Color cFlipped = SampleUV(texFlipped, 0.5f, 0.5f);

            Assert.Greater(cUnflipped.r, 0.45f, $"Right-facing normal with right light must be bright ({cUnflipped})");
            Assert.Less(cFlipped.r, cUnflipped.r - 0.30f,
                $"Setting unity_SpriteProps.x = -1 must flip normalTS.x away from right light (unflipped={cUnflipped}, flipped={cFlipped})");

            flipGo.SetActive(false);

            // --- Control C: SKINNED_SPRITE GPU vertex skinning in NormalsRendering ---
            // Background sprite covers entire viewport with RIGHT-facing normal (bright under right light).
            // Foreground skinned sprite has bind-pose at X in [-3.5, -1.5] (left side), but _DeformedVertexBuffer
            // moves its 4 vertices to X in [+0.5, +3.5] (right side) with a LEFT-facing normal (dark under right light).
            var bgGo = Track(new GameObject("BgSprite"));
            bgGo.transform.position = Vector3.zero;
            bgGo.transform.localScale = new Vector3(10f, 10f, 1f);
            var bgMat = Track(new Material(shader));
            bgMat.SetTexture("_NormalMap", rightNormalTex);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = whiteSprite;
            bgSr.sharedMaterial = bgMat;
            bgSr.sortingOrder = 0;

            var leftNormalTex = MakeNormalTex(new Vector3(-0.95f, 0f, 0.31f));
            var skinnedMat = Track(new Material(shader));
            skinnedMat.SetTexture("_NormalMap", leftNormalTex);
            skinnedMat.EnableKeyword("SKINNED_SPRITE");

            var baseVerts = whiteSprite.vertices;
            var shiftedVerts = new Vector3[baseVerts.Length];
            for (int i = 0; i < baseVerts.Length; i++)
            {
                // Scale bind-pose [-0.5, 0.5] to width 3, height 5, shifted +4.5 in X from bind-pose center (-2.5 -> +2.0)
                shiftedVerts[i] = new Vector3(baseVerts[i].x * 3.0f + 4.5f, baseVerts[i].y * 5.0f, 0f);
            }
            var deformedBuf = TrackBuffer(new ComputeBuffer(shiftedVerts.Length, sizeof(float) * 3));
            deformedBuf.SetData(shiftedVerts);

            var skinnedGo = Track(new GameObject("SkinnedSprite"));
            skinnedGo.transform.position = new Vector3(-2.5f, 0f, 0f);
            skinnedGo.transform.localScale = Vector3.one;
            var skinnedSr = skinnedGo.AddComponent<SpriteRenderer>();
            skinnedSr.sprite = whiteSprite;
            skinnedSr.sharedMaterial = skinnedMat;
            skinnedSr.sortingOrder = 5;

            // Use MaterialPropertyBlock so sprite draws unbatched with exact per-mesh SV_VertexID 0..N-1
            var mpb = new MaterialPropertyBlock();
            mpb.SetBuffer("_DeformedVertexBuffer", deformedBuf);
            mpb.SetVector("unity_SpriteProps", new Vector4(1f, 1f, 0f, 0f));
            skinnedSr.SetPropertyBlock(mpb);

            lightGo.transform.position = new Vector3(5f, 0f, 0f);
            cam.Render();
            yield return null;
            var texSkinned = Track(ReadBack(rt));
            // At X=+2.0 (u=0.75, v=0.5): deformed skinned sprite is drawn with LEFT-facing normal -> must be DARK.
            // At X=-2.5 (u=0.1875, v=0.5): bind-pose region is vacated -> background RIGHT-facing normal -> must be BRIGHT.
            Color cDeformedPos = SampleUV(texSkinned, 0.75f, 0.5f);
            Color cBindPosePos = SampleUV(texSkinned, 0.1875f, 0.5f);

            Assert.Greater(cBindPosePos.r, 0.45f,
                $"Vacated bind-pose region must retain background right-facing normal lighting ({cBindPosePos})");
            Assert.Less(cDeformedPos.r, cBindPosePos.r - 0.30f,
                $"SKINNED_SPRITE NormalsRendering pass must deform vertices to posed position (deformed={cDeformedPos}, bindPose={cBindPosePos})");

            skinnedGo.SetActive(false);

            // --- Control D: Vertex / Renderer Color Alpha Modulation into _NormalMap ---
            // Foreground sprite has opaque _MainTex, LEFT-facing normal, and SpriteRenderer.color.a = 0.0.
            // It must NOT overwrite the background's RIGHT-facing normal in _NormalMap!
            var fadedGo = Track(new GameObject("FadedForegroundSprite"));
            fadedGo.transform.position = Vector3.zero;
            fadedGo.transform.localScale = new Vector3(6f, 6f, 1f);
            var fadedMat = Track(new Material(shader));
            fadedMat.SetTexture("_NormalMap", leftNormalTex);
            var fadedSr = fadedGo.AddComponent<SpriteRenderer>();
            fadedSr.sprite = whiteSprite;
            fadedSr.sharedMaterial = fadedMat;
            fadedSr.color = new Color(1f, 1f, 1f, 0f);
            fadedSr.sortingOrder = 10;

            lightGo.transform.position = new Vector3(3f, 0f, 0f);
            cam.Render();
            yield return null;
            var texFaded = Track(ReadBack(rt));
            Color cFadedCenter = SampleUV(texFaded, 0.5f, 0.5f);

            Assert.Greater(cFadedCenter.r, 0.45f,
                $"Zero-alpha foreground sprite (unity_SpriteColor.a=0) must NOT overwrite background normal in _NormalMap ({cFadedCenter})");

            // Control: raising foreground alpha to 1.0 DOES overwrite _NormalMap with left-facing normal (turning center dark)
            fadedSr.color = Color.white;
            cam.Render();
            yield return null;
            var texOpaqueFg = Track(ReadBack(rt));
            Color cOpaqueFgCenter = SampleUV(texOpaqueFg, 0.5f, 0.5f);

            Assert.Less(cOpaqueFgCenter.r, cFadedCenter.r - 0.30f,
                $"Opaque foreground sprite with left-facing normal must darken center (faded={cFadedCenter}, opaque={cOpaqueFgCenter})");
        }

        // 3. CopyCameraSortingLayerTexture descriptor downsampling & filtering contract
        [UnityTest]
        public IEnumerator Gpu2D_CopyCameraSortingLayerTexture_DownsamplingAndFiltering_MatchesContract()
        {
            // Verify CopyCameraSortingLayerPass.ConfigureDescriptor contract directly
            var passType = typeof(Renderer2DData).Assembly.GetType("UnityEngine.Rendering.Universal.CopyCameraSortingLayerPass");
            Assert.IsNotNull(passType, "CopyCameraSortingLayerPass type must exist in Unity.RenderPipelines.Universal.2D.Runtime");
            var cfgMethod = passType.GetMethod("ConfigureDescriptor", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(cfgMethod, "CopyCameraSortingLayerPass.ConfigureDescriptor must exist");

            var expectedModes = new (Downsampling mode, int expectedW, int expectedH, FilterMode expectedFilter)[]
            {
                (Downsampling.None,        128, 128, FilterMode.Point),
                (Downsampling._2xBilinear,  64,  64, FilterMode.Bilinear),
                (Downsampling._4xBox,       32,  32, FilterMode.Point),
                (Downsampling._4xBilinear,  32,  32, FilterMode.Bilinear),
            };

            foreach (var (mode, expW, expH, expFilter) in expectedModes)
            {
                var desc = new RenderTextureDescriptor(128, 128, GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormat.D24_UNorm_S8_UInt)
                {
                    msaaSamples = 4,
                };
                object[] invokeArgs = { mode, desc, FilterMode.Trilinear };
                cfgMethod.Invoke(null, invokeArgs);
                var outDesc = (RenderTextureDescriptor)invokeArgs[1];
                var outFilter = (FilterMode)invokeArgs[2];

                Assert.AreEqual(expW, outDesc.width, $"ConfigureDescriptor({mode}) width");
                Assert.AreEqual(expH, outDesc.height, $"ConfigureDescriptor({mode}) height");
                Assert.AreEqual(1, outDesc.msaaSamples, $"ConfigureDescriptor({mode}) msaaSamples must be 1");
                Assert.AreEqual(GraphicsFormat.None, outDesc.depthStencilFormat, $"ConfigureDescriptor({mode}) depthStencilFormat must be None");
                Assert.AreEqual(expFilter, outFilter, $"ConfigureDescriptor({mode}) FilterMode");
            }

            // End-to-end Vulkan GPU verification through Renderer2D for all 4 Downsampling modes
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            var useTexField = typeof(Renderer2DData).GetField("m_UseCameraSortingLayersTexture", BindingFlags.Instance | BindingFlags.NonPublic);
            var dsField = typeof(Renderer2DData).GetField("m_CameraSortingLayerDownsamplingMethod", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(useTexField);
            Assert.IsNotNull(dsField);
            useTexField.SetValue(r2d, true);

            CreatePipeline(r2d, hdr: false);

            var rt = Track(new RenderTexture(128, 128, 16, RenderTextureFormat.ARGB32));
            rt.Create();

            var camGo = Track(new GameObject("Cam2D_SortingLayerCopy"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.8f, 0.1f, 0.2f, 1f);
            cam.targetTexture = rt;

            int texId = Shader.PropertyToID("_CameraSortingLayerTexture");
            int texelSizeId = Shader.PropertyToID("_CameraSortingLayerTexture_TexelSize");

            foreach (var (mode, expW, expH, expFilter) in expectedModes)
            {
                dsField.SetValue(r2d, mode);
                cam.Render();
                yield return null;

                var boundTex = Shader.GetGlobalTexture(texId) as RenderTexture;
                Assert.IsNotNull(boundTex, $"_CameraSortingLayerTexture must be bound for mode {mode}");
                Assert.AreEqual(expW, boundTex.width, $"_CameraSortingLayerTexture width for {mode}");
                Assert.AreEqual(expH, boundTex.height, $"_CameraSortingLayerTexture height for {mode}");
                Assert.AreEqual(expFilter, boundTex.filterMode, $"_CameraSortingLayerTexture FilterMode for {mode}");

                Vector4 ts = Shader.GetGlobalVector(texelSizeId);
                Assert.AreEqual(1f / expW, ts.x, 1e-4f, $"TexelSize.x for {mode}");
                Assert.AreEqual(1f / expH, ts.y, 1e-4f, $"TexelSize.y for {mode}");
                Assert.AreEqual(expW, ts.z, 1e-3f, $"TexelSize.z for {mode}");
                Assert.AreEqual(expH, ts.w, 1e-3f, $"TexelSize.w for {mode}");

                // Verify captured color content matches camera clear color (red-dominant, not black fallback)
                var snap = Track(ReadBack(boundTex));
                Color c = SampleUV(snap, 0.5f, 0.5f);
                Assert.Greater(c.r, 0.6f, $"_CameraSortingLayerTexture({mode}) must capture active color target, got {c}");
                Assert.Less(c.g, 0.25f, $"_CameraSortingLayerTexture({mode}) green channel must match clear color, got {c}");

                // Steady-state reuse control: second frame with identical mode must reuse the exact same RT instance
                cam.Render();
                yield return null;
                var boundTexSecond = Shader.GetGlobalTexture(texId) as RenderTexture;
                Assert.AreSame(boundTex, boundTexSecond,
                    $"_CameraSortingLayerTexture({mode}) must reuse the pooled RenderTexture without per-frame reallocation");
            }
        }

        [UnityTest]
        public IEnumerator Gpu2D_V8R3_SpriteUnlitNoDuplicatePass_AndGlobalLight2DRawColorClear()
        {
            // 1. Sprite-Unlit-Default must have exactly 2 passes (Universal2D + UniversalForward, no duplicate SRPDefaultUnlit pass)
            var unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            Assert.IsNotNull(unlitShader, "Universal Render Pipeline/2D/Sprite-Unlit-Default must exist");
            Assert.AreEqual(2, unlitShader.passCount,
                $"Sprite-Unlit-Default must have exactly 2 passes (Universal2D + UniversalForward, no duplicate SRPDefaultUnlit pass), got {unlitShader.passCount}");
            var unlitMatCheck = Track(new Material(unlitShader));
            Assert.GreaterOrEqual(unlitMatCheck.FindPass("Sprite Unlit"), 0, "Sprite-Unlit-Default must keep Sprite Unlit pass");
            Assert.GreaterOrEqual(unlitMatCheck.FindPass("Sprite Unlit Forward"), 0, "Sprite-Unlit-Default must keep Sprite Unlit Forward pass");
            Assert.AreEqual(-1, unlitMatCheck.FindPass("SRPDefaultUnlit"), "Sprite-Unlit-Default must not contain duplicate SRPDefaultUnlit pass");

            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            CreatePipeline(r2d, hdr: false);

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            var camGo = Track(new GameObject("Cam2D_V8R3"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;

            var whiteTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false));
            var whitePix = new Color[16];
            for (int i = 0; i < 16; i++) whitePix[i] = Color.white;
            whiteTex.SetPixels(whitePix);
            whiteTex.Apply();
            var whiteSprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 1f));

            // 2. Global Light2D clears lightmap with raw (gl.color * intensity) without .linear gamma conversion
            var globalLightGo = Track(new GameObject("V8R3GlobalLight2D"));
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.5f, 0.5f, 0.5f, 1.0f);
            globalLight.intensity = 1.0f;

            var litSpriteGo = Track(new GameObject("V8R3LitSprite"));
            litSpriteGo.transform.position = Vector3.zero;
            litSpriteGo.transform.localScale = new Vector3(4f, 4f, 1f);
            var sr = litSpriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSprite;
            sr.sharedMaterial = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")));
            sr.color = Color.white;

            cam.Render();
            yield return null;
            var snapMid = Track(ReadBack(rt));
            Color cMid = SampleUV(snapMid, 0.5f, 0.5f);
            // Raw 0.5 (not .linear 0.214): on non-HDR ARGB32 target, output luminance must be near 0.5 (> 0.38)
            Assert.Greater(cMid.r, 0.38f,
                $"Global Light2D (color=0.5, intensity=1.0) must clear raw color*intensity (not .linear ~0.214), got {cMid}");

            // Control: lowering Global Light2D intensity to 0.25 measurably darkens the sprite
            globalLight.intensity = 0.25f;
            cam.Render();
            yield return null;
            var snapLow = Track(ReadBack(rt));
            Color cLow = SampleUV(snapLow, 0.5f, 0.5f);
            Assert.Less(cLow.r, cMid.r - 0.15f,
                $"Lowering Global Light2D intensity must darken lit sprite (mid={cMid}, low={cLow})");

            // 3. Unlit sprite with SpriteRenderer.color tint renders accurately independent of Global Light2D
            sr.sharedMaterial = Track(new Material(unlitShader));
            sr.color = new Color(0.9f, 0.15f, 0.2f, 1.0f);
            cam.Render();
            yield return null;
            var snapUnlit = Track(ReadBack(rt));
            Color cUnlit = SampleUV(snapUnlit, 0.5f, 0.5f);
            Assert.Greater(cUnlit.r, 0.75f, $"Sprite-Unlit-Default must render bright red tint independent of 2D lights, got {cUnlit}");
            Assert.Less(cUnlit.g, 0.30f, $"Sprite-Unlit-Default green channel must match tint, got {cUnlit}");
        }

        [UnityTest]
        public IEnumerator Gpu2D_V8R4_InactiveBlendStyleBlack_LinearSpotAngle_AndNeutralNormalClear()
        {
            var r2d = Track(ScriptableObject.CreateInstance<Renderer2DData>());
            r2d.lightBlendStyles[0] = new Light2DBlendStyle { name = "Multiply", blendMode = Light2DBlendStyle.BlendMode.Multiply };
            r2d.lightBlendStyles[1] = new Light2DBlendStyle { name = "Additive", blendMode = Light2DBlendStyle.BlendMode.Additive };
            CreatePipeline(r2d, hdr: false);

            var rt = Track(new RenderTexture(128, 128, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            var camGo = Track(new GameObject("Cam2D_V8R4"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;

            var whiteTex = MakeSolidTex(Color.white);
            var whiteSprite = MakeQuadSprite(whiteTex);

            // Large white lit quad covering the whole viewport
            var spriteGo = Track(new GameObject("V8R4SpotReceiver"));
            spriteGo.transform.position = Vector3.zero;
            spriteGo.transform.localScale = new Vector3(12f, 12f, 1f);
            var sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSprite;
            sr.sharedMaterial = Track(new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")));
            sr.color = Color.white;

            // Point Light2D acting as 120-deg spotlight pointing UP (+Y): innerAngle=0, outerAngle=120, falloffIntensity=0
            // At 30 deg off-axis (halfway between 0 and 60 deg half-angle):
            //   Linear-in-angle (radians) => (60 - 30) / (60 - 0) = 0.50
            //   Old linear-in-cosine      => (cos30 - cos60) / (1 - cos60) = 0.732
            var spotGo = Track(new GameObject("V8R4SpotLight2D"));
            spotGo.transform.position = new Vector3(0f, -2f, 0f);
            var spot = spotGo.AddComponent<Light2D>();
            spot.lightType = Light2D.LightType.Point;
            spot.color = Color.white;
            spot.intensity = 1.0f;
            spot.blendStyleIndex = 0;
            spot.pointLightInnerAngle = 0f;
            spot.pointLightOuterAngle = 120f;
            // falloffIntensity = 0.5 maps _FalloffLookup to linear identity (base=0.5, exp=1.0)
            spot.falloffIntensity = 0.5f;
            typeof(Light2D).GetField("m_PointLightOuterRadius", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(spot, 10f);
            typeof(Light2D).GetField("m_PointLightInnerRadius", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(spot, 9.9f);

            cam.Render();
            yield return null;

            // 1. Inactive blend style 1 must bind Texture2D.blackTexture (never whiteTexture)
            Texture inactiveTex = Shader.GetGlobalTexture("_ShapeLightTexture1");
            Assert.AreSame(Texture2D.blackTexture, inactiveTex,
                $"Inactive 2D blend style _ShapeLightTexture1 must bind Texture2D.blackTexture, got {inactiveTex}");

            // 2. Spot linear-in-angle check at distance r=3 from (0,-2):
            //    0 deg (on-axis): (0, 1) -> u=0.5, v=0.6
            //   30 deg (halfway): (1.5, -2 + 2.598) = (1.5, 0.598) -> u=0.65, v=0.5598
            //   75 deg (outside): (2.898, -2 + 0.776) = (2.898, -1.224) -> u=0.7898, v=0.3776
            var snapSpot = Track(ReadBack(rt));
            Color cOnAxis = SampleUV(snapSpot, 0.5f, 0.6f);
            Color cMidAngle = SampleUV(snapSpot, 0.65f, 0.5598f);
            Color cOutside = SampleUV(snapSpot, 0.7898f, 0.3776f);

            Assert.Greater(cOnAxis.r, 0.85f, $"Spot on-axis (0 deg) must be bright, got {cOnAxis}");
            Assert.Less(cOutside.r, 0.05f, $"Spot outside cone (75 deg) must be dark, got {cOutside}");
            // Note: on sRGB/linear output, 0.50 linear encodes to ~0.735 sRGB OR 0.50 in Gamma;
            // compare ratio against linear-in-cosine (0.732 -> ~0.87 sRGB). In both color spaces,
            // linear-in-angle produces a strictly darker mid-cone than linear-in-cosine.
            float linearMid = Mathf.GammaToLinearSpace(cMidAngle.r);
            float linearAxis = Mathf.GammaToLinearSpace(cOnAxis.r);
            float ratio = (QualitySettings.activeColorSpace == ColorSpace.Linear)
                ? (linearMid / Mathf.Max(0.01f, linearAxis))
                : (cMidAngle.r / Mathf.Max(0.01f, cOnAxis.r));
            Assert.Less(ratio, 0.62f,
                $"Spot 30 deg / 60 deg half-angle must follow linear-in-angle (~0.50), not cosine (~0.732); ratio={ratio:F3}, mid={cMidAngle}, axis={cOnAxis}");
            Assert.Greater(ratio, 0.35f,
                $"Spot 30 deg / 60 deg half-angle must not fall to zero; ratio={ratio:F3}, mid={cMidAngle}, axis={cOnAxis}");

            // 3. Neutral _NormalMap clear (0.5, 0.5, 0.5) AND zero-normal Light2D shader response:
            //    When nothing renders into _NormalMap under an Accurate normal-mapped Light2D,
            //    the cleared neutral (0.5, 0.5, 0.5) normal decodes to (0, 0, 0), producing zero NdotL
            //    in _ShapeLightTexture0 rather than a fake camera-facing (0, 0, -1) fallback.
            typeof(Light2D).GetField("m_NormalMapQuality", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(spot, Light2D.NormalMapQuality.Accurate);
            spriteGo.SetActive(false); // Nothing draws into _NormalMap -> entire RT holds clear color!
            cam.Render();
            yield return null;

            Texture normTex = Shader.GetGlobalTexture("_NormalMap");
            var normRt = normTex as RenderTexture;
            Assert.IsNotNull(normRt, "_NormalMap global texture must be allocated when normal-mapped Light2D is active");
            Color clearNorm = SampleUV(Track(ReadBack(normRt)), 0.5f, 0.5f);
            Assert.AreEqual(0.5f, clearNorm.r, 0.02f, $"_NormalMap clear R must be 0.5, got {clearNorm}");
            Assert.AreEqual(0.5f, clearNorm.g, 0.02f, $"_NormalMap clear G must be 0.5, got {clearNorm}");
            Assert.AreEqual(0.5f, clearNorm.b, 0.02f, $"_NormalMap clear B must be 0.5 (zero normal, not 1.0), got {clearNorm}");

            var shapeLight0 = Shader.GetGlobalTexture("_ShapeLightTexture0") as RenderTexture;
            Assert.IsNotNull(shapeLight0, "_ShapeLightTexture0 must be populated when blendStyle 0 Light2D is active");
            Color shapeAtSpotAxis = SampleUV(Track(ReadBack(shapeLight0)), 0.5f, 0.6f);
            Assert.Less(shapeAtSpotAxis.r, 0.02f,
                $"Normal-mapped Light2D must produce zero illumination over neutral (0.5, 0.5, 0.5) _NormalMap (no camera-facing fallback), got {shapeAtSpotAxis}");
        }
    }
}
