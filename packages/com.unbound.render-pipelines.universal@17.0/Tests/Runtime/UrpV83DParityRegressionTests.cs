using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.Universal.Internal;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    /// <summary>
    /// Permanent V8 3D visual & behavioral parity regression tests for
    /// com.unbound.render-pipelines.universal@17.0 (Deferred fallback, linear GBuffer1,
    /// 4096px dynamic punctual shadow atlas >24 slices, Forward per-object light indexing,
    /// _ALPHAPREMULTIPLY_ON, 4-pass separable Gaussian Bloom, AMPAS ACES 1.0.3 + Von Kries LMS,
    /// McGuire SAO + bilateral blur, TerrainLitBasemapGen tags, APV init/binding, Forward+ ReflectionProbeManager).
    /// </summary>
    public class UrpV83DParityRegressionTests
    {
        private readonly List<Object> m_CreatedObjects = new List<Object>();
        private RenderPipelineAsset m_PrevRP;
        private RenderPipelineAsset m_PrevQualityRP;
        private AmbientMode m_PrevAmbientMode;
        private Color m_PrevAmbientLight;
        private bool m_PrevFog;

        [SetUp]
        public void SetUp()
        {
            m_PrevRP = GraphicsSettings.defaultRenderPipeline;
            m_PrevQualityRP = QualitySettings.renderPipeline;
            m_PrevAmbientMode = RenderSettings.ambientMode;
            m_PrevAmbientLight = RenderSettings.ambientLight;
            m_PrevFog = RenderSettings.fog;
            RenderSettings.fog = false;
        }

        [TearDown]
        public void TearDown()
        {
            GraphicsSettings.defaultRenderPipeline = m_PrevRP;
            QualitySettings.renderPipeline = m_PrevQualityRP;
            RenderSettings.ambientMode = m_PrevAmbientMode;
            RenderSettings.ambientLight = m_PrevAmbientLight;
            RenderSettings.fog = m_PrevFog;

            for (int i = m_CreatedObjects.Count - 1; i >= 0; i--)
            {
                if (m_CreatedObjects[i] != null)
                    Object.DestroyImmediate(m_CreatedObjects[i]);
            }
            m_CreatedObjects.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) m_CreatedObjects.Add(obj);
            return obj;
        }

        private static Texture2D ReadBack(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, linear: false);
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

        private UniversalRenderPipelineAsset CreatePipeline(UniversalRendererData rendererData, bool hdr = true, bool mainShadows = false, bool addShadows = false)
        {
            var asset = Track(UniversalRenderPipelineAsset.Create(rendererData));
            asset.supportsHDR = hdr;
            asset.colorGradingMode = hdr ? ColorGradingMode.HighDynamicRange : ColorGradingMode.LowDynamicRange;
            asset.shadowDistance = (mainShadows || addShadows) ? 80f : 0f;
            asset.mainLightShadowmapResolution = 1024;
            asset.shadowCascadeCount = 1;
            typeof(UniversalRenderPipelineAsset)
                .GetField("m_MainLightShadowsSupported", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(asset, mainShadows);
            typeof(UniversalRenderPipelineAsset)
                .GetField("m_AdditionalLightShadowsSupported", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(asset, addShadows);
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;
            return asset;
        }

        private static Camera CreateCamera(List<Object> tracker, Vector3 pos, Vector3 lookAt, RenderTexture target, bool postProcess = false)
        {
            var go = new GameObject("V8TestCam");
            tracker.Add(go);
            go.transform.position = pos;
            go.transform.LookAt(lookAt);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 60f;
            cam.allowHDR = true;
            cam.targetTexture = target;
            var ucd = go.AddComponent<UniversalAdditionalCameraData>();
            ucd.renderPostProcessing = postProcess;
            ucd.renderShadows = true;
            return cam;
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_DeferredFallbackRules_AndLinearGBuffer1Format()
        {
            // 1. Hardware / MRT fallback matrix (SPEC_V8_3D §1.1)
            Assert.IsFalse(DeferredLights.IsRuntimeSupported(4, 8, GraphicsDeviceType.OpenGLCore, 50),
                "OpenGLCore must fall back from Deferred to Forward");
            Assert.IsFalse(DeferredLights.IsRuntimeSupported(4, 8, GraphicsDeviceType.OpenGLES3, 50),
                "OpenGLES3 must fall back from Deferred to Forward");
            Assert.IsFalse(DeferredLights.IsRuntimeSupported(4, 8, GraphicsDeviceType.Direct3D11, 40),
                "Direct3D11 SM<=40 must fall back from Deferred to Forward");
            Assert.IsFalse(DeferredLights.IsRuntimeSupported(5, 4, GraphicsDeviceType.Vulkan, 50),
                "GBufferSliceCount > supportedRenderTargetCount must fall back to Forward");
            Assert.IsTrue(DeferredLights.IsRuntimeSupported(4, 8, GraphicsDeviceType.Vulkan, 50),
                "Vulkan with >=4 MRTs must support Deferred");

            // 2. GBuffer1 format must be strictly linear R8G8B8A8_UNorm (NEVER sRGB!)
            Assert.AreEqual(GraphicsFormat.R8G8B8A8_UNorm, DeferredLights.GetGBufferFormat(1, true, false),
                "GBuffer1 must be linear R8G8B8A8_UNorm");

            // 3. Render one Deferred frame on Vulkan and inspect live renderer state + GBuffer1 format
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            var asset = CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -5f), Vector3.zero, rt);

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.5f, 1f));
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            cam.Render();
            yield return null;

            var ur = asset.GetRenderer(0) as UniversalRenderer;
            Assert.IsNotNull(ur);
            Assert.AreEqual(RenderingMode.Deferred, ur.renderingModeRequested);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Vulkan || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal)
            {
                Assert.AreEqual(RenderingMode.Deferred, ur.renderingModeActual);
                var gbufs = ur.GBufferTexturesForDiagnostics;
                Assert.IsNotNull(gbufs[1]);
                Assert.AreEqual(GraphicsFormat.R8G8B8A8_UNorm, gbufs[1].graphicsFormat,
                    $"Live GBuffer1 RT must be linear R8G8B8A8_UNorm, got {gbufs[1].graphicsFormat}");
            }
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_PunctualShadowAtlas_4096_Over24Slices_PacksAndCastsAllPointShadows()
        {
            // 1. Unit verification of dynamic power-of-two packer for 80 slices (13 point lights + 2 spots) in 4096px
            var packer = new DynamicPunctualShadowAtlasPacker();
            const int testSlices = 80;
            for (int i = 0; i < testSlices; i++)
                packer.SetSliceRequest(i, 512);
            int placed = packer.Pack(testSlices, 4096);
            Assert.AreEqual(testSlices, placed, "All 80 slices must pack into 4096x4096 via resolution halving");
            Assert.IsTrue(packer.WasDownscaled, "80x512px exceeds 4096x4096 and must trigger resolution halving");
            var rects = packer.PlacedRects;
            for (int i = 0; i < testSlices; i++)
            {
                Assert.GreaterOrEqual(rects[i].size, 16);
                Assert.LessOrEqual(rects[i].x + rects[i].size, 4096);
                Assert.LessOrEqual(rects[i].y + rects[i].size, 4096);
                for (int j = i + 1; j < testSlices; j++)
                {
                    bool overlap = rects[i].x < rects[j].x + rects[j].size && rects[i].x + rects[i].size > rects[j].x
                        && rects[i].y < rects[j].y + rects[j].size && rects[i].y + rects[i].size > rects[j].y;
                    Assert.IsFalse(overlap, $"Shadow atlas slices {i} and {j} must not overlap");
                }
            }

            // 2. Vulkan GPU pixel-readback test: 6 shadow-casting Point lights = 36 slices (> old 24 cap!) in 4096px atlas
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            var asset = CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: true);
            asset.additionalLightsShadowmapResolution = 4096;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var rt = Track(new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 3.5f, -5.5f), new Vector3(0f, 0f, 0f), rt);

            var floorMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            floorMat.SetColor("_BaseColor", Color.white);
            floorMat.SetFloat("_Smoothness", 0.0f);

            var floor = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(12f, 1f, 12f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // 5 filler shadow-casting point lights (occupying slices 0..29 -> exhausts old 24-slice cap!)
            for (int i = 0; i < 5; i++)
            {
                var lgo = Track(new GameObject("FillerPt_" + i));
                lgo.transform.position = new Vector3(-3.5f + i * 1.75f, 1.5f, 4.5f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 1.6f;
                l.intensity = 2f;
                l.color = Color.blue;
                l.shadows = LightShadows.Hard;
                l.shadowStrength = 1f;
            }

            // 6th shadow-casting point light (slices 30..35) directly above origin
            var pt6Go = Track(new GameObject("TargetPt6"));
            pt6Go.transform.position = new Vector3(0f, 3.0f, 0f);
            var pt6 = pt6Go.AddComponent<Light>();
            pt6.type = LightType.Point;
            pt6.range = 10f;
            pt6.intensity = 25f;
            pt6.color = Color.white;
            pt6.shadows = LightShadows.Hard;
            pt6.shadowStrength = 1f;

            // Unshadowed control render
            cam.Render();
            yield return null;
            var texUnshadowed = Track(ReadBack(rt));
            Color centerLit = SampleUV(texUnshadowed, 0.5f, 0.5f);

            // Place solid occluder cube between TargetPt6 and floor center
            var blocker = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            blocker.transform.position = new Vector3(0f, 1.4f, 0f);
            blocker.transform.localScale = new Vector3(1.5f, 0.25f, 1.5f);
            blocker.GetComponent<Renderer>().sharedMaterial = floorMat;

            cam.Render();
            yield return null;
            var texShadowed = Track(ReadBack(rt));
            Color centerShadowed = SampleUV(texShadowed, 0.5f, 0.5f);

            var ur = asset.GetRenderer(0) as UniversalRenderer;
            Assert.IsNotNull(ur);
            Assert.AreEqual(4096, ur.LastAdditionalShadowAtlasResolution, "Atlas must honor 4096px (not capped at 2048px)");
            Assert.GreaterOrEqual(ur.LastAdditionalShadowSliceCount, 36, "All 6 point lights (36 slices > 24 cap) must render into shadow atlas");
            Assert.Greater(centerLit.r, 0.35f, $"Floor under 6th point light should be brightly lit, got {centerLit}");
            Assert.Less(centerShadowed.r, centerLit.r * 0.35f,
                $"6th point light (slices 30..35) must cast shadow behind occluder ({centerLit} -> {centerShadowed})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_ForwardPerObjectLightIndexing_CullsDistantLights()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            var asset = CreatePipeline(rd, hdr: false, mainShadows: false, addShadows: false);
            asset.maxAdditionalLightsCount = 4;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.ambientSkyColor = Color.black;
            RenderSettings.ambientEquatorColor = Color.black;
            RenderSettings.ambientGroundColor = Color.black;
            float prevAmbIntensity = RenderSettings.ambientIntensity;
            float prevReflIntensity = RenderSettings.reflectionIntensity;
            RenderSettings.ambientIntensity = 0f;
            RenderSettings.reflectionIntensity = 0f;
            DynamicGI.UpdateEnvironment();

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt);

            // 8 distant RED point lights (well outside receiver bounds, must NOT consume per-object slots!)
            for (int i = 0; i < 8; i++)
            {
                var farGo = Track(new GameObject("FarRed_" + i));
                farGo.transform.position = new Vector3(30f + i * 3f, 0f, -1f);
                var fl = farGo.AddComponent<Light>();
                fl.type = LightType.Point;
                fl.range = 4f;
                fl.intensity = 100f;
                fl.color = Color.red;
            }

            // 9th light (packed index 8 > old maxAdd=4!) is a local GREEN point light right next to receiver!
            var localGo = Track(new GameObject("LocalGreen"));
            localGo.transform.position = new Vector3(0f, 0f, -1.2f);
            var localLight = localGo.AddComponent<Light>();
            localLight.type = LightType.Point;
            localLight.range = 5f;
            localLight.intensity = 12f;
            localLight.color = Color.green;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(3f, 3f, 1f);
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0f);
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            cam.Render();
            yield return null;
            RenderSettings.ambientIntensity = prevAmbIntensity;
            RenderSettings.reflectionIntensity = prevReflIntensity;

            var tex = Track(ReadBack(rt));
            Color c = SampleUV(tex, 0.5f, 0.5f);
            Assert.Greater(c.g, 0.4f, $"Local green light at packed index >= 4 must illuminate receiver via unity_LightIndices, got {c}");
            Assert.Less(c.r, 0.05f, $"Distant red lights must NOT bleed onto receiver, got {c}");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_PremultiplyAlpha_ScalesDiffuseByAlphaWithoutWhiteClipping()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            CreatePipeline(rd, hdr: false, mainShadows: false, addShadows: false);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -5f), Vector3.zero, rt);

            // Bright pure RED background quad
            var bgQuad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            bgQuad.transform.position = new Vector3(0f, 0f, 1f);
            bgQuad.transform.localScale = new Vector3(8f, 8f, 1f);
            var bgMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            bgMat.SetColor("_BaseColor", new Color(0.9f, 0.0f, 0.0f, 1f));
            bgQuad.GetComponent<Renderer>().sharedMaterial = bgMat;

            // Strong BLUE directional light lighting the transparent glass quad in front
            var lightGo = Track(new GameObject("BlueDir"));
            lightGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = Color.blue;
            dirLight.intensity = 2.0f;

            // Transparent Premultiplied glass quad (Blend One OneMinusSrcAlpha, alpha = 0.15)
            var glass = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            glass.transform.position = Vector3.zero;
            glass.transform.localScale = new Vector3(4f, 4f, 1f);
            var glassMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            glassMat.renderQueue = (int)RenderQueue.Transparent;
            glassMat.SetFloat("_Surface", 1f);
            glassMat.SetFloat("_SrcBlend", (float)BlendMode.One);
            glassMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glassMat.SetFloat("_ZWrite", 0f);
            glassMat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.15f));
            glassMat.SetFloat("_Smoothness", 0.0f);
            glassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glassMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            glass.GetComponent<Renderer>().sharedMaterial = glassMat;

            cam.Render();
            yield return null;
            var texPremult = Track(ReadBack(rt));
            Color cPremult = SampleUV(texPremult, 0.5f, 0.5f);

            // Control: disable _ALPHAPREMULTIPLY_ON with same Blend One OneMinusSrcAlpha -> unpremultiplied blue diffuse floods to ~1.0!
            glassMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            cam.Render();
            yield return null;
            var texNoPremult = Track(ReadBack(rt));
            Color cNoPremult = SampleUV(texNoPremult, 0.5f, 0.5f);

            Assert.Less(cPremult.b, cNoPremult.b - 0.30f,
                $"_ALPHAPREMULTIPLY_ON must premultiply diffuse by alpha=0.15 (premult={cPremult}, control={cNoPremult})");
            Assert.Greater(cPremult.r, 0.55f, $"Background red must transmit cleanly through alpha=0.15 glass ({cPremult})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_Bloom_4PassSeparableGaussian_DownscaleAndSkipIterations()
        {
            var bloomShader = Shader.Find("Hidden/Universal Render Pipeline/Bloom");
            Assert.IsNotNull(bloomShader);
            var tmpMat = Track(new Material(bloomShader));
            Assert.GreaterOrEqual(tmpMat.passCount, 4, "Bloom shader must have 4 passes (Prefilter, BlurH, BlurV, Upsample)");
            Assert.GreaterOrEqual(tmpMat.FindPass("Bloom Blur Horizontal"), 0);
            Assert.GreaterOrEqual(tmpMat.FindPass("Bloom Blur Vertical"), 0);

            Assert.AreEqual(6, UniversalPostProcessExecutor.ComputeBloomMipCount(1280, 720, BloomDownscaleMode.Half, 6, 1, false));
            Assert.AreEqual(4, UniversalPostProcessExecutor.ComputeBloomMipCount(1280, 720, BloomDownscaleMode.Half, 6, 4, true),
                "Explicit skipIterations override must reduce mipCount");
            Assert.Less(
                UniversalPostProcessExecutor.ComputeBloomMipCount(256, 256, BloomDownscaleMode.Quarter, 8, 0, false),
                UniversalPostProcessExecutor.ComputeBloomMipCount(256, 256, BloomDownscaleMode.Half, 8, 0, false),
                "Quarter downscale must produce 1 fewer mip than Half at 256x256");

            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);

            var rt = Track(new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -5f), Vector3.zero, rt, postProcess: true);

            var volGo = Track(new GameObject("BloomVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(1.0f);
            bloom.scatter.Override(0.75f);
            bloom.highQualityFiltering.Override(true);
            bloom.downscale.Override(BloomDownscaleMode.Half);
            vol.sharedProfile = profile;

            // Small bright HDR cyan orb at center
            var orb = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            orb.transform.position = Vector3.zero;
            orb.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            var orbMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            orbMat.SetColor("_BaseColor", new Color(0.5f, 8.0f, 12.0f, 1f));
            orb.GetComponent<Renderer>().sharedMaterial = orbMat;

            cam.Render();
            yield return null;
            var texHalf = Track(ReadBack(rt));
            Color haloNear = SampleUV(texHalf, 0.58f, 0.5f);
            Color haloFar = SampleUV(texHalf, 0.72f, 0.5f);

            Assert.Greater(haloNear.b, 0.08f, $"4-pass separable Gaussian bloom must spread visible halo around HDR orb, got near={haloNear}");
            Assert.Greater(haloNear.b, haloFar.b, $"Gaussian bloom halo must decay radially (near={haloNear}, far={haloFar})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_LutBuilderHdr_Aces103Midgray_And_VonKriesLMSWhiteBalance()
        {
            // 1. Unit check CIE D-illuminant + CAT02 Von Kries LMS balance
            Vector3 neutralLms = UniversalPostProcessExecutor.ComputeColorBalanceLMSCoeffs(0f, 0f);
            Assert.That(neutralLms.x, Is.EqualTo(1f).Within(0.005f));
            Assert.That(neutralLms.y, Is.EqualTo(1f).Within(0.005f));
            Assert.That(neutralLms.z, Is.EqualTo(1f).Within(0.005f));

            Vector3 warmLms = UniversalPostProcessExecutor.ComputeColorBalanceLMSCoeffs(25f, 0f);
            Assert.Greater(warmLms.x, warmLms.z, $"Positive temperature must warm LMS ratio (L>S), got {warmLms}");

            // 2. Vulkan GPU pixel-readback test: linear 0.18 midgray under ACES must land in ~[0.085, 0.125] linear
            //    (roughly sRGB 85..98 — NEVER ~112 sRGB from the old erroneous * 1.35 pre-scale!)
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -5f), Vector3.zero, rt, postProcess: true);

            var volGo = Track(new GameObject("AcesVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(0f);
            wb.tint.Override(0f);
            vol.sharedProfile = profile;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(8f, 8f, 1f);
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            // 0.18 linear midgray: pass .gamma (0.461 sRGB) in both Linear (uploaded as 0.18 linear)
            // and Gamma (converted via SRGBToLinear in UberPost per SPEC_PROTOCOLS_ADDENDUM.md §3.2).
            Color midgray = new Color(0.18f, 0.18f, 0.18f, 1f).gamma;
            mat.SetColor("_BaseColor", midgray);
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            cam.Render();
            yield return null;
            var texAces = Track(ReadBack(rt));
            Color cAces = SampleUV(texAces, 0.5f, 0.5f);
            // In Linear color space rt (ARGBHalf Linear) holds linear ACES output directly (~0.104);
            // in Gamma color space UberPost outputs sRGB-encoded ACES so convert back to linear.
            float linR = QualitySettings.activeColorSpace == ColorSpace.Gamma ? cAces.linear.r : cAces.r;
            Assert.That(linR, Is.InRange(0.085f, 0.125f),
                $"AMPAS ACES 1.0.3 midgray (0.18 linear) must map to ~0.104 linear without 1.35x lift (got raw={cAces}, lin={linR:F4})");

            // 3. Control: WhiteBalance temperature = +40 must visibly warm output (R > B)
            wb.temperature.Override(40f);
            cam.Render();
            yield return null;
            var texWarm = Track(ReadBack(rt));
            Color cWarm = SampleUV(texWarm, 0.5f, 0.5f);
            Assert.Greater(cWarm.r, cWarm.b + 0.04f,
                $"Positive Von Kries LMS WhiteBalance (+40) must warm midgray (R > B), got {cWarm}");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_SSAO_McGuireSAO_AndBilateralBlur_DarkensCornerCrease()
        {
            var ssaoShader = Shader.Find("Hidden/Universal Render Pipeline/ScreenSpaceAmbientOcclusion");
            Assert.IsNotNull(ssaoShader);
            var ssaoMat = Track(new Material(ssaoShader));
            Assert.GreaterOrEqual(ssaoMat.passCount, 8, "SSAO shader must define all 8 passes (Occlusion + Bilateral/Gaussian/Kawase + AfterOpaque)");
            Assert.GreaterOrEqual(ssaoMat.FindPass("SSAO_Bilateral_HorizontalBlur"), 0);
            Assert.GreaterOrEqual(ssaoMat.FindPass("SSAO_Bilateral_VerticalBlur"), 0);
            Assert.GreaterOrEqual(ssaoMat.FindPass("SSAO_Bilateral_FinalBlur"), 0);

            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            var ssaoFeature = Track(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
            ssaoFeature.settings.AOMethod = ScreenSpaceAmbientOcclusionSettings.AOMethodOptions.InterleavedGradient;
            ssaoFeature.settings.BlurQuality = ScreenSpaceAmbientOcclusionSettings.BlurQualityOptions.High;
            ssaoFeature.settings.Source = ScreenSpaceAmbientOcclusionSettings.DepthSource.DepthNormals;
            ssaoFeature.settings.Samples = ScreenSpaceAmbientOcclusionSettings.AOSampleOption.Medium;
            ssaoFeature.settings.Radius = 0.5f;
            ssaoFeature.settings.Intensity = 2.5f;
            ssaoFeature.settings.DirectLightingStrength = 0.887f;
            ssaoFeature.settings.AfterOpaque = false;
            rd.rendererFeatures.Add(ssaoFeature);

            CreatePipeline(rd, hdr: false, mainShadows: false, addShadows: false);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f, 1f);

            var rt = Track(new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 1.5f, -3.0f), new Vector3(0f, 0.25f, 0f), rt);

            var wallMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            wallMat.SetColor("_BaseColor", Color.white);
            wallMat.SetFloat("_Smoothness", 0f);

            // Floor + perpendicular back wall creating an L-crease at (y=0, z=0)
            var floor = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            floor.transform.position = new Vector3(0f, -0.5f, -1.5f);
            floor.transform.localScale = new Vector3(8f, 1f, 6f);
            floor.GetComponent<Renderer>().sharedMaterial = wallMat;

            var backWall = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            backWall.transform.position = new Vector3(0f, 2.0f, 0.5f);
            backWall.transform.localScale = new Vector3(8f, 5f, 1f);
            backWall.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Control without SSAO
            ssaoFeature.SetActive(false);
            cam.Render();
            yield return null;
            var texOff = Track(ReadBack(rt));
            Color creaseOff = SampleUV(texOff, 0.5f, 0.44f);

            // With McGuire SAO + Bilateral Blur enabled
            ssaoFeature.SetActive(true);
            cam.Render();
            yield return null;
            var texOn = Track(ReadBack(rt));
            Color creaseOn = SampleUV(texOn, 0.5f, 0.44f);

            Assert.Less(creaseOn.r, creaseOff.r - 0.04f,
                $"McGuire SAO + Bilateral Blur must darken L-corner crease vs SSAO-off control (off={creaseOff}, on={creaseOn})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_TerrainBasemapGenTags_APVInit_AndForwardPlusReflectionProbeAtlas()
        {
            // 1. Terrain/Lit (Basemap Gen) Pass Tags (SPEC_V8_3D §2.4.2)
            var basemapShader = Shader.Find("Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)");
            Assert.IsNotNull(basemapShader, "Terrain/Lit (Basemap Gen) shader must exist");
            Assert.AreEqual("_MainTex", basemapShader.FindPassTagValue(0, new ShaderTagId("Name")).name);
            Assert.AreEqual("ARGB32", basemapShader.FindPassTagValue(0, new ShaderTagId("Format")).name);
            Assert.AreEqual("1", basemapShader.FindPassTagValue(0, new ShaderTagId("Size")).name);
            Assert.AreEqual("_MetallicTex", basemapShader.FindPassTagValue(1, new ShaderTagId("Name")).name);
            Assert.AreEqual("R8", basemapShader.FindPassTagValue(1, new ShaderTagId("Format")).name);
            Assert.AreEqual("1/4", basemapShader.FindPassTagValue(1, new ShaderTagId("Size")).name);
            Assert.AreEqual("FF000000", basemapShader.FindPassTagValue(1, new ShaderTagId("EmptyColor")).name);

            // 2. APV initialization & safe fallback + Forward+ ReflectionProbeManager atlas build
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.ForwardPlus;
            var asset = CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);
            typeof(UniversalRenderPipelineAsset)
                .GetField("m_LightProbeSystem", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(asset, LightProbeSystem.ProbeVolumes);
            typeof(UniversalRenderPipelineAsset)
                .GetField("m_ProbeVolumeSHBands", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(asset, ProbeVolumeSHBands.SphericalHarmonicsL1);
            // Force fresh pipeline instantiation so UniversalRenderPipeline constructor initializes ProbeReferenceVolume
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.25f, 0.35f, 0.55f, 1f);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -5f), Vector3.zero, rt);

            // Create a visible ReflectionProbe with custom HDR cubemap so Forward+ ReflectionProbeManager invokes CoreBlit (BLIT_DECODE_HDR)
            var cube = Track(new Cubemap(16, TextureFormat.RGBA32, true));
            Color[] facePixels = new Color[16 * 16];
            for (int p = 0; p < facePixels.Length; p++)
                facePixels[p] = new Color(0.9f, 0.7f, 0.2f, 1f);
            for (int f = 0; f < 6; f++)
                cube.SetPixels(facePixels, (CubemapFace)f);
            cube.Apply(true, false);

            var probeGo = Track(new GameObject("FpReflProbe"));
            probeGo.transform.position = Vector3.zero;
            var reflProbe = probeGo.AddComponent<ReflectionProbe>();
            reflProbe.mode = ReflectionProbeMode.Custom;
            reflProbe.customBakedTexture = cube;
            reflProbe.size = new Vector3(20f, 20f, 20f);
            reflProbe.boxProjection = true;
            reflProbe.intensity = 1.5f;

            var sphere = Track(GameObject.CreatePrimitive(PrimitiveType.Sphere));
            sphere.transform.position = Vector3.zero;
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0.9f);
            mat.SetFloat("_Smoothness", 0.85f);
            sphere.GetComponent<Renderer>().sharedMaterial = mat;

            cam.Render();
            yield return null;

            if (GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>() != null)
            {
                Assert.IsTrue(ProbeReferenceVolume.instance.isInitialized,
                    "UniversalRenderPipeline must initialize ProbeReferenceVolume when lightProbeSystem == ProbeVolumes and global settings exist");
            }

            var ur = asset.GetRenderer(0) as UniversalRenderer;
            Assert.IsNotNull(ur);
            Assert.AreEqual(RenderingMode.ForwardPlus, ur.renderingModeActual);
            if (ur.reflectionProbeManager.LastProbeCount > 0)
            {
                Assert.IsNotNull(ur.reflectionProbeManager.AtlasTexture, "Forward+ ReflectionProbeManager must allocate urp_ReflProbes_Atlas");
                Assert.GreaterOrEqual(ur.reflectionProbeManager.TotalBlitCount, 1, "ReflectionProbeManager must populate atlas via CoreBlit");
            }

            var tex = Track(ReadBack(rt));
            Color center = SampleUV(tex, 0.5f, 0.5f);
            Assert.Greater(center.r + center.g + center.b, 0.1f,
                $"Forward+ APV fallback + reflection probe sphere must render non-black, got {center}");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_ShaderGraphCustomInterpolators_AndUnityInputTimeParameters()
        {
            // Verify Editor ShaderGraph CustomInterpolator wiring against the ShaderGraph 17.0 contract
            // (must work identically against both com.unity.shadergraph and com.unbound.shadergraph).
            Type targetType = null;
            Type subTargetType = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.GetName().Name == "Unity.RenderPipelines.Universal.Editor")
                {
                    targetType = asm.GetType("UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget");
                    subTargetType = asm.GetType("UnityEditor.Rendering.Universal.ShaderGraph.UniversalSubTarget");
                    break;
                }
            }

            if (targetType != null && subTargetType != null)
            {
                var targetInst = Activator.CreateInstance(targetType);
                var ignoreProp = targetType.GetProperty("ignoreCustomInterpolators",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.IsNotNull(ignoreProp, "UniversalTarget must override ignoreCustomInterpolators");
                Assert.IsFalse((bool)ignoreProp.GetValue(targetInst),
                    "UniversalTarget.ignoreCustomInterpolators must be false so ShaderGraph CustomInterpolators emit");

                var kCommonField = subTargetType.GetField("kCommonCustomInterpolators",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.IsNotNull(kCommonField, "UniversalSubTarget must define kCommonCustomInterpolators");
                var collection = kCommonField.GetValue(null) as IEnumerable;
                Assert.IsNotNull(collection);

                bool hasCopyToSdi = false;
                bool hasPreSurfacePassThrough = false;
                foreach (var item in collection)
                {
                    var descProp = item.GetType().GetProperty("descriptor",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    object desc = descProp != null ? descProp.GetValue(item) : null;
                    Assert.IsNotNull(desc);
                    var dt = desc.GetType();
                    string splice = dt.GetField("splice", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(desc) as string;
                    string dst = dt.GetField("dst", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(desc) as string;
                    string src = dt.GetField("src", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(desc) as string;
                    string name = dt.GetField("name", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(desc) as string;
                    string dstType = dt.GetField("dstType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(desc) as string;
                    string srcType = dt.GetField("srcType", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(desc) as string;
                    string define = dt.GetField("define", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(desc) as string;

                    if (splice == "CustomInterpolatorCopyToSDI" && dst == "output" && src == "input")
                        hasCopyToSdi = true;
                    if (splice == "CustomInterpolatorPreSurface"
                        && name == "CustomInterpolatorPassThroughFunc"
                        && dstType == "Varyings"
                        && srcType == "VertexDescription"
                        && define == "CUSTOMINTERPOLATOR_VARYPASSTHROUGH_FUNC")
                        hasPreSurfacePassThrough = true;
                }

                Assert.IsTrue(hasCopyToSdi, "kCommonCustomInterpolators must wire CustomInterpolatorCopyToSDI block");
                Assert.IsTrue(hasPreSurfacePassThrough, "kCommonCustomInterpolators must wire CustomInterpolatorPassThroughFunc on CustomInterpolatorPreSurface");

                // Also verify ShaderPass.template & SharedCode.template.hlsl splice both custom interpolator hooks
                string pkgRoot = System.IO.Path.GetFullPath("Packages/com.unbound.render-pipelines.universal");
                if (!System.IO.Directory.Exists(pkgRoot))
                    pkgRoot = System.IO.Path.GetFullPath("Packages/com.unity.render-pipelines.universal");
                if (System.IO.Directory.Exists(pkgRoot))
                {
                    string passTpl = System.IO.File.ReadAllText(System.IO.Path.Combine(pkgRoot, "Editor/ShaderGraph/Templates/ShaderPass.template"));
                    string sharedTpl = System.IO.File.ReadAllText(System.IO.Path.Combine(pkgRoot, "Editor/ShaderGraph/Templates/SharedCode.template.hlsl"));
                    string varyingsHlsl = System.IO.File.ReadAllText(System.IO.Path.Combine(pkgRoot, "Editor/ShaderGraph/Includes/Varyings.hlsl"));
                    Assert.IsTrue(passTpl.Contains("$splice(CustomInterpolatorPreSurface)"),
                        "ShaderPass.template must contain $splice(CustomInterpolatorPreSurface)");
                    Assert.IsTrue(sharedTpl.Contains("$splice(CustomInterpolatorCopyToSDI)"),
                        "SharedCode.template.hlsl must contain $splice(CustomInterpolatorCopyToSDI)");
                    Assert.IsTrue(varyingsHlsl.Contains("PopulateCustomInterpolatorsToSDI(input, output)"),
                        "Varyings.hlsl BuildSurfaceDescriptionInputs must invoke PopulateCustomInterpolatorsToSDI");
                }
            }

            // Verify URP runtime shader library compiles with _TimeParameters and Lit shader stays valid
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Assert.IsNotNull(lit, "Universal Render Pipeline/Lit must be available");
            Assert.IsTrue(lit.isSupported, "Universal Render Pipeline/Lit must be supported");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_DeferredAccurateGBufferNormalsOct_MatchesStandardNormals()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            rd.accurateGbufferNormals = false;
            CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt);

            // Light shining along +Z onto a quad/sphere whose front normal is -Z (exact worst-case for oct-normal flip)
            var lightGo = Track(new GameObject("OctTestDirLight"));
            lightGo.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 1.5f;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(4f, 4f, 1f);
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f, 1f));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.2f);
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            // Control: standard linear GBuffer normals
            cam.Render();
            yield return null;
            var texLin = Track(ReadBack(rt));
            Color cLin = SampleUV(texLin, 0.5f, 0.5f);
            Assert.Greater(cLin.r, 0.35f, $"Deferred control quad must be lit by front light, got {cLin}");

            // Test: octahedral GBuffer normals (_GBUFFER_NORMALS_OCT)
            rd.accurateGbufferNormals = true;
            cam.Render();
            yield return null;
            var texOct = Track(ReadBack(rt));
            Color cOct = SampleUV(texOct, 0.5f, 0.5f);
            Assert.Greater(cOct.r, 0.35f, $"Deferred accurateGbufferNormals (_GBUFFER_NORMALS_OCT) must NOT flip -Z normal to pitch black, got {cOct}");
            Assert.Less(Mathf.Abs(cOct.r - cLin.r), 0.08f,
                $"Deferred octahedral normals must match linear normals (lin={cLin}, oct={cOct})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8_CopyDepthPass_Float32Precision_AndRenderGraphCopy()
        {
            var copyShader = Shader.Find("Hidden/Universal Render Pipeline/CopyDepth");
            Assert.IsNotNull(copyShader, "Hidden/Universal Render Pipeline/CopyDepth shader must exist");

            var src = Track(new RenderTexture(16, 16, 0, RenderTextureFormat.RFloat));
            var dst = Track(new RenderTexture(16, 16, 0, RenderTextureFormat.RFloat));
            src.Create();
            dst.Create();

            // 0.731842f distinguishes fp32 from fp16 truncation (fp16 rounds to 0.7319336 or 0.7314453 -> >9e-5 error)
            const float targetDepth = 0.731842f;
            var initCmd = new CommandBuffer { name = "InitDepthSrc" };
            initCmd.SetRenderTarget(src);
            initCmd.ClearRenderTarget(false, true, new Color(targetDepth, 0f, 0f, 1f));
            initCmd.SetRenderTarget(dst);
            initCmd.ClearRenderTarget(false, true, Color.black);
            Graphics.ExecuteCommandBuffer(initCmd);
            initCmd.Dispose();

            Shader.SetGlobalTexture("_CameraDepthTexture", Texture2D.blackTexture);

            var rg = new UnityEngine.Rendering.RenderGraphModule.RenderGraph("CopyDepthV8TestRG");
            var frameData = new ContextContainer();
            var rgCmd = new CommandBuffer { name = "CopyDepthV8RG" };
            var srcHandle = RTHandles.Alloc(src);
            var dstHandle = RTHandles.Alloc(dst);
            var pass = new CopyDepthPass(RenderPassEvent.AfterRenderingOpaques, copyShader, shouldClear: false, copyToDepth: false);
            try
            {
                var rgParams = new UnityEngine.Rendering.RenderGraphModule.RenderGraphParameters
                {
                    executionName = "CopyDepthV8Test",
                    commandBuffer = rgCmd,
                    currentFrameIndex = Time.frameCount,
                };
                rg.BeginRecording(in rgParams);
                var rgSrc = rg.ImportTexture(srcHandle);
                var rgDst = rg.ImportTexture(dstHandle);
                // Exercise public RenderGraph Render(RenderGraph, ContextContainer, ...) overload directly
                // (also verifies ContextContainer without UniversalResourceData/UniversalCameraData does not throw)
                pass.Render(rg, frameData, rgDst, rgSrc, bindAsCameraDepth: true, passName: "CopyDepthV8RGPass");
                rg.EndRecordingAndExecute();
                Graphics.ExecuteCommandBuffer(rgCmd);
                rg.EndFrame();
            }
            finally
            {
                pass.Dispose();
                RTHandles.Release(srcHandle);
                RTHandles.Release(dstHandle);
                rgCmd.Dispose();
                frameData.Dispose();
                rg.Cleanup();
            }

            yield return null;
            Assert.AreEqual(dst, Shader.GetGlobalTexture("_CameraDepthTexture"),
                "CopyDepthPass.Render(bindAsCameraDepth: true) must bind destination to _CameraDepthTexture");

            var readTex = Track(new Texture2D(16, 16, TextureFormat.RFloat, false, true));
            var prev = RenderTexture.active;
            RenderTexture.active = dst;
            readTex.ReadPixels(new Rect(0, 0, 16, 16), 0, 0);
            readTex.Apply(false, false);
            RenderTexture.active = prev;

            float copied = readTex.GetPixel(8, 8).r;
            Assert.That(copied, Is.EqualTo(targetDepth).Within(1e-4f),
                $"CopyDepthPass.Render !_OUTPUT_DEPTH must copy depth via RenderGraph with float32 precision (expected {targetDepth}, got {copied})");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R2_MainLightShadowCascades_MutuallyExclusive_EmptyShadowFallback_AndZeroSteadyGC()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            var asset = CreatePipeline(rd, hdr: true, mainShadows: true, addShadows: false);
            asset.shadowCascadeCount = 2;
            asset.shadowDistance = 60f;
            asset.cascade2Split = 0.25f;
            var boxProjField = typeof(UniversalRenderPipelineAsset)
                .GetField("m_ReflectionProbeBoxProjection", BindingFlags.Instance | BindingFlags.NonPublic);
            boxProjField?.SetValue(asset, true);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 3f, -25f), new Vector3(0f, 0f, 0f), rt);

            var sunGo = Track(new GameObject("V8R2CascadeSun"));
            sunGo.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Color.white;
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Hard;
            sun.shadowStrength = 1.0f;

            // Ground receiver at z=0 (25m from camera -> inside cascade 1 when cascade2Split=0.25 of 60m = 15m!)
            var floor = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            floor.transform.position = Vector3.zero;
            floor.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            floor.transform.localScale = new Vector3(40f, 40f, 1f);
            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", Color.white);
            litMat.SetFloat("_Smoothness", 0.0f);
            floor.GetComponent<Renderer>().sharedMaterial = litMat;

            // Caster casting shadow onto the center of the floor in cascade 1
            var caster = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            caster.transform.position = new Vector3(0f, 3f, -1.73f);
            caster.transform.localScale = new Vector3(4f, 4f, 4f);
            caster.GetComponent<Renderer>().sharedMaterial = litMat;

            // 1. Perspective + 2 cascades: _MAIN_LIGHT_SHADOWS_CASCADE must be ON and _MAIN_LIGHT_SHADOWS must be OFF (mutually exclusive)
            cam.Render();
            yield return null;
            Assert.IsTrue(Shader.IsKeywordEnabled("_MAIN_LIGHT_SHADOWS_CASCADE"),
                "Perspective camera with shadowCascadeCount > 1 must enable _MAIN_LIGHT_SHADOWS_CASCADE");
            Assert.IsFalse(Shader.IsKeywordEnabled("_MAIN_LIGHT_SHADOWS"),
                "_MAIN_LIGHT_SHADOWS must be disabled when _MAIN_LIGHT_SHADOWS_CASCADE is active (mutually exclusive multi_compile)");
            Assert.IsTrue(Shader.IsKeywordEnabled("_REFLECTION_PROBE_BOX_PROJECTION"),
                "_REFLECTION_PROBE_BOX_PROJECTION must be enabled when asset.reflectionProbeBoxProjection is true");

            var texShadowed = Track(ReadBack(rt));
            Color cShadow = SampleUV(texShadowed, 0.5f, 0.5f);
            Color cSunlit = SampleUV(texShadowed, 0.78f, 0.5f);
            Assert.Greater(cSunlit.r, 0.45f, $"Cascade-1 sunlit control pixel must be bright, got {cSunlit}");
            Assert.Less(cShadow.r, cSunlit.r * 0.45f,
                $"Cascade-1 shadowed pixel must receive real cascade-1 shadow (shadow={cShadow}, sunlit={cSunlit})");

            // Steady-state GC sanity check: cascading shadows must not allocate per-frame arrays/strings beyond base Camera.Render
            for (int w = 0; w < 3; w++) cam.Render();
            long gcBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int f = 0; f < 4; f++) cam.Render();
            long gcCascade = GC.GetAllocatedBytesForCurrentThread() - gcBefore;

            asset.shadowCascadeCount = 1;
            for (int w = 0; w < 2; w++) cam.Render();
            long gcSingleBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int f = 0; f < 4; f++) cam.Render();
            long gcSingle = GC.GetAllocatedBytesForCurrentThread() - gcSingleBefore;
            Assert.LessOrEqual(gcCascade - gcSingle, 1024L,
                $"Cascaded shadow path must add ~0 B steady-state GC over single-cascade path (cascade={gcCascade} B, single={gcSingle} B)");
            asset.shadowCascadeCount = 2;

            // 2. Empty main-light shadowmap fallback (no realtime directional caster, supportsMainLightShadows == true)
            sun.enabled = false;
            boxProjField?.SetValue(asset, false);
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f, 1f);
            cam.Render();
            yield return null;
            Assert.IsTrue(Shader.IsKeywordEnabled("_MAIN_LIGHT_SHADOWS"),
                "Empty main-light shadowmap mode must keep _MAIN_LIGHT_SHADOWS active when supportsMainLightShadows is true");
            Assert.IsFalse(Shader.IsKeywordEnabled("_MAIN_LIGHT_SHADOWS_CASCADE"),
                "Empty main-light shadowmap mode must disable _MAIN_LIGHT_SHADOWS_CASCADE");
            Assert.IsFalse(Shader.IsKeywordEnabled("_REFLECTION_PROBE_BOX_PROJECTION"),
                "_REFLECTION_PROBE_BOX_PROJECTION must disable when asset.reflectionProbeBoxProjection is false");
            Assert.AreEqual(0f, Shader.GetGlobalVector("_MainLightShadowParams").x, 1e-5f,
                "Empty main-light shadowmap mode must set _MainLightShadowParams.x = 0 so surfaces are never falsely shadowed");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R2_ParticlesShaders_EmissionCameraFadeControl_AndAlphaTestShadowDepthPasses()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            CreatePipeline(rd, hdr: true, mainShadows: true, addShadows: false);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.4f, 0.4f, 1f);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.DefaultHDR));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt);
            var ucd = cam.GetComponent<UniversalAdditionalCameraData>();
            ucd.requiresDepthTexture = true;

            var sunGo = Track(new GameObject("V8R2ParticleSun"));
            sunGo.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Hard;

            // 1. Particles/Unlit with _EMISSION + _FADING_ON + _SOFTPARTICLES_ON + _SURFACE_TYPE_TRANSPARENT
            //    and disabled camera fading (_CameraFadingEnabled=0) with _CameraFadeParams=(0, +Inf, 0, 0) control:
            //    must render bright HDR emission (never NaN/black and never flat unemissive!).
            var unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Assert.IsNotNull(unlitShader);
            var flameMat = Track(new Material(unlitShader));
            flameMat.EnableKeyword("_EMISSION");
            flameMat.EnableKeyword("_FADING_ON");
            flameMat.EnableKeyword("_SOFTPARTICLES_ON");
            flameMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            flameMat.SetFloat("_Surface", 1f);
            flameMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            flameMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            flameMat.SetFloat("_ZWrite", 0f);
            flameMat.SetColor("_BaseColor", new Color(0.1f, 0.05f, 0.0f, 1.0f));
            flameMat.SetColor("_EmissionColor", new Color(2.5f, 1.5f, 0.3f, 1.0f));
            flameMat.SetFloat("_CameraFadingEnabled", 0f);
            flameMat.SetVector("_CameraFadeParams", new Vector4(0f, float.PositiveInfinity, 0f, 0f));
            flameMat.SetFloat("_SoftParticlesEnabled", 1f);
            flameMat.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1f, 0f, 0f));
            flameMat.renderQueue = 3000;

            var flameQuad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            flameQuad.transform.position = Vector3.zero;
            flameQuad.transform.localScale = new Vector3(4f, 4f, 1f);
            flameQuad.GetComponent<Renderer>().sharedMaterial = flameMat;

            cam.Render();
            yield return null;
            var texFlame = Track(ReadBack(rt));
            Color cFlame = SampleUV(texFlame, 0.5f, 0.5f);
            Assert.Greater(cFlame.r, 0.9f, $"Particles/Unlit with _EMISSION + _FADING_ON (+Inf control) must emit bright red/orange, got {cFlame}");
            Assert.Greater(cFlame.g, 0.8f, $"Particles/Unlit with _EMISSION must emit bright green channel, got {cFlame}");

            // 2. Particles/Lit & Particles/Simple Lit with _ALPHATEST_ON (exercises Forward, ShadowCaster, and DepthOnly passes!)
            flameQuad.SetActive(false);
            foreach (string shaderName in new[] { "Universal Render Pipeline/Particles/Lit", "Universal Render Pipeline/Particles/Simple Lit" })
            {
                var sh = Shader.Find(shaderName);
                Assert.IsNotNull(sh, $"{shaderName} must exist");
                var pMat = Track(new Material(sh));
                pMat.EnableKeyword("_ALPHATEST_ON");
                pMat.SetFloat("_AlphaClip", 1f);
                pMat.SetFloat("_Cutoff", 0.25f);
                pMat.SetColor("_BaseColor", new Color(0.2f, 0.85f, 0.3f, 1.0f));

                var q = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
                q.transform.position = Vector3.zero;
                q.transform.localScale = new Vector3(4f, 4f, 1f);
                q.GetComponent<Renderer>().sharedMaterial = pMat;

                cam.Render();
                yield return null;
                var texP = Track(ReadBack(rt));
                Color cP = SampleUV(texP, 0.5f, 0.5f);
                // Must NOT fall back to magenta InternalErrorShader (R high, G low, B high)!
                Assert.Greater(cP.g, cP.r, $"{shaderName} (_ALPHATEST_ON) ShadowCaster/DepthOnly/Forward must compile cleanly without magenta error fallback, got {cP}");
                Assert.Greater(cP.g, 0.2f, $"{shaderName} (_ALPHATEST_ON) must render green surface, got {cP}");
                q.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R2_UberPost_BloomDirtNullTexture_13TapHQBloom_AndReflectionProbeDecodeHdr()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);

            // 1. UberPost must enable _BLOOM_HQ_DIRT when dirtIntensity > 0 even if dirtTexture == null (SPEC_PROTOCOLS_ADDENDUM.md §3.1)
            var exec = new UniversalPostProcessExecutor();
            var srcRT = Track(new RenderTexture(64, 64, 0, RenderTextureFormat.DefaultHDR));
            var dstRT = Track(new RenderTexture(64, 64, 0, RenderTextureFormat.DefaultHDR));
            var dstNoBloomRT = Track(new RenderTexture(64, 64, 0, RenderTextureFormat.DefaultHDR));
            srcRT.Create();
            dstRT.Create();
            dstNoBloomRT.Create();

            var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
            var bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            // Threshold 3.5 -> GammaToLinearSpace(3.5)=15.74, knee=7.87, threshold-knee=7.87.
            // On a 2x2 HDR impulse of 12.0 surrounded by black, 13-tap dual-box averages to ~9.0 (> 7.87 -> bright bloom),
            // whereas the old 5-tap Karis prefilter crushes it to ~5.12 (< 7.87 -> 0.0 bloom).
            bloom.threshold.Override(3.5f);
            bloom.clamp.Override(12.0f);
            bloom.intensity.Override(40.0f);
            bloom.scatter.Override(1.0f);
            bloom.highQualityFiltering.Override(true);
            bloom.dirtIntensity.Override(1.0f);
            bloom.dirtTexture.Override(null);

            var volGo = Track(new GameObject("V8R2BloomDirtVol"));
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 100f;
            vol.sharedProfile = profile;
            yield return null;
            VolumeManager.instance.Update(volGo.transform, ~0);

            // Fill source RT with black background + compact 2x2 HDR impulse of 12.0 centered on half-res texel (15,15) -> (30..31, 30..31)
            var brightTex = Track(new Texture2D(64, 64, TextureFormat.RGBAHalf, false, true));
            var pixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    bool inImpulse = x >= 30 && x <= 31 && y >= 30 && y <= 31;
                    pixels[y * 64 + x] = inImpulse ? new Color(12.0f, 12.0f, 12.0f, 1.0f) : Color.black;
                }
            }
            brightTex.SetPixels(pixels);
            brightTex.Apply(false, false);

            var cmd = new CommandBuffer { name = "V8R2BloomTest" };
            cmd.Blit(brightTex, srcRT);
            exec.Execute(cmd, srcRT, dstRT, VolumeManager.instance.stack, 64, 64, 64, 64, useHdr: true, gradingMode: ColorGradingMode.LowDynamicRange);
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Dispose();
            yield return null;

            var uberMatField = typeof(UniversalPostProcessExecutor).GetField("m_UberPostMat", BindingFlags.Instance | BindingFlags.NonPublic);
            var uberMat = uberMatField?.GetValue(exec) as Material;
            Assert.IsNotNull(uberMat);
            Assert.IsTrue(uberMat.IsKeywordEnabled("_BLOOM_HQ_DIRT"),
                "UberPost must enable _BLOOM_HQ_DIRT when dirtIntensity > 0 even when dirtTexture is null");

            // Control 1: dirtIntensity == 0 disables _BLOOM_HQ_DIRT and uses _BLOOM_HQ
            bloom.dirtIntensity.Override(0.0f);
            VolumeManager.instance.Update(volGo.transform, ~0);
            var cmd2 = new CommandBuffer { name = "V8R2BloomControl" };
            exec.Execute(cmd2, srcRT, dstRT, VolumeManager.instance.stack, 64, 64, 64, 64, useHdr: true, gradingMode: ColorGradingMode.LowDynamicRange);
            Graphics.ExecuteCommandBuffer(cmd2);
            cmd2.Dispose();
            yield return null;
            Assert.IsTrue(uberMat.IsKeywordEnabled("_BLOOM_HQ"),
                "UberPost must enable _BLOOM_HQ when dirtIntensity == 0");
            Assert.IsFalse(uberMat.IsKeywordEnabled("_BLOOM_HQ_DIRT"),
                "UberPost must disable _BLOOM_HQ_DIRT when dirtIntensity == 0");

            // Control 2: intensity == 0 baseline so comparison is invariant to Linear vs Gamma output encoding
            bloom.intensity.Override(0.0f);
            VolumeManager.instance.Update(volGo.transform, ~0);
            var cmd3 = new CommandBuffer { name = "V8R2NoBloomControl" };
            exec.Execute(cmd3, srcRT, dstNoBloomRT, VolumeManager.instance.stack, 64, 64, 64, 64, useHdr: true, gradingMode: ColorGradingMode.LowDynamicRange);
            Graphics.ExecuteCommandBuffer(cmd3);
            cmd3.Dispose();
            yield return null;

            var prev = RenderTexture.active;
            RenderTexture.active = dstRT;
            var hdrBloom = Track(new Texture2D(64, 64, TextureFormat.RGBAHalf, false, true));
            hdrBloom.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
            hdrBloom.Apply(false, false);
            RenderTexture.active = dstNoBloomRT;
            var hdrBase = Track(new Texture2D(64, 64, TextureFormat.RGBAHalf, false, true));
            hdrBase.ReadPixels(new Rect(0, 0, 64, 64), 0, 0);
            hdrBase.Apply(false, false);
            RenderTexture.active = prev;

            Color cBloom = hdrBloom.GetPixel(29, 31);
            Color cBase = hdrBase.GetPixel(29, 31);
            Assert.Less(cBase.r, 0.001f, $"No-bloom control outside 2x2 impulse must be black, got {cBase}");
            Assert.Greater(cBloom.r, cBase.r + 0.02f,
                $"13-tap _BLOOM_HQ prefilter on 2x2 impulse (threshold=3.5/clamp=12/intensity=40) must preserve bloom energy (bloom={cBloom}, base={cBase})");

            exec.Dispose();

            // 2. Forward+ ReflectionProbeManager must unconditionally use CoreBlit (BLIT_DECODE_HDR)
            //    even for default intensity=1.0 (hdrData == (1,1,0,0)), as well as intensity > 1.0 control.
            var fpRd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            fpRd.renderingMode = RenderingMode.ForwardPlus;
            var fpAsset = CreatePipeline(fpRd, hdr: true, mainShadows: false, addShadows: false);
            var fpRt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            fpRt.Create();
            var fpCam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, fpRt);

            var cube = Track(new Cubemap(16, TextureFormat.RGBA32, true));
            var faceCols = new Color[16 * 16];
            for (int i = 0; i < faceCols.Length; i++) faceCols[i] = new Color(0.9f, 0.7f, 0.4f, 1f);
            for (int f = 0; f < 6; f++) cube.SetPixels(faceCols, (CubemapFace)f);
            cube.Apply(true);

            var probeGo = Track(new GameObject("V8R2DecodeHdrProbe"));
            probeGo.transform.position = Vector3.zero;
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = cube;
            probe.size = new Vector3(20f, 20f, 20f);
            probe.intensity = 1.0f; // identity hdrData == (1, 1, 0, 0)

            var sphere = Track(GameObject.CreatePrimitive(PrimitiveType.Sphere));
            sphere.transform.position = Vector3.zero;
            var specMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            specMat.SetColor("_BaseColor", Color.white);
            specMat.SetFloat("_Metallic", 1.0f);
            specMat.SetFloat("_Smoothness", 0.9f);
            sphere.GetComponent<Renderer>().sharedMaterial = specMat;

            fpCam.Render();
            var ur = fpAsset.GetRenderer(0) as UniversalRenderer;
            Assert.IsNotNull(ur);
            Assert.GreaterOrEqual(ur.reflectionProbeManager.LastProbeCount, 1,
                "Forward+ camera must cull at least one visible ReflectionProbe");
            Assert.GreaterOrEqual(ur.reflectionProbeManager.LastBlitCount, 1,
                "First Forward+ ReflectionProbe render must blit into octahedral atlas");
            Assert.IsTrue(ur.reflectionProbeManager.LastUsedDecodeHdr,
                "ReflectionProbeManager must use CoreBlit (BLIT_DECODE_HDR) unconditionally even when intensity == 1.0");
            yield return null;
            var fpTex1 = Track(ReadBack(fpRt));
            Color cRefl1 = SampleUV(fpTex1, 0.5f, 0.5f);
            Assert.Greater(cRefl1.r, 0.2f, $"Forward+ reflection probe with intensity=1.0 must produce non-black reflection, got {cRefl1}");

            // Control: intensity = 2.0 invalidates cached hdrData, re-blits with BLIT_DECODE_HDR, and remains non-black
            probe.intensity = 2.0f;
            fpCam.Render();
            Assert.GreaterOrEqual(ur.reflectionProbeManager.LastBlitCount, 1,
                "Changing ReflectionProbe intensity must invalidate cached hdrData and re-blit");
            Assert.IsTrue(ur.reflectionProbeManager.LastUsedDecodeHdr,
                "ReflectionProbeManager must use CoreBlit (BLIT_DECODE_HDR) when intensity == 2.0");
            yield return null;
            var fpTex2 = Track(ReadBack(fpRt));
            Color cRefl2 = SampleUV(fpTex2, 0.5f, 0.5f);
            Assert.Greater(cRefl2.r, 0.2f, $"Forward+ reflection probe with intensity=2.0 must render cleanly, got {cRefl2}");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R2_Deferred_RenderPassEnabledScopedAndCleanedUp()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            CreatePipeline(rd, hdr: true, mainShadows: true, addShadows: false);

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt);

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(4f, 4f, 1f);
            var litMat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            litMat.SetColor("_BaseColor", new Color(0.2f, 0.7f, 0.9f, 1f));
            quad.GetComponent<Renderer>().sharedMaterial = litMat;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;

            cam.Render();
            yield return null;

            Assert.IsFalse(Shader.IsKeywordEnabled("_RENDER_PASS_ENABLED"),
                "_RENDER_PASS_ENABLED must be disabled after Deferred pass completes so it never leaks to Forward passes");

            var tex = Track(ReadBack(rt));
            Color c = SampleUV(tex, 0.5f, 0.5f);
            Assert.Greater(c.b, 0.35f, $"Deferred quad with _RENDER_PASS_ENABLED must render cleanly, got {c}");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R3_GlossyEnvironmentColor_L0HemisphericalSH_AndReflectionIntensity()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);

            var prevMode = RenderSettings.ambientMode;
            var prevProbe = RenderSettings.ambientProbe;
            var prevReflInt = RenderSettings.reflectionIntensity;
            var rt = Track(new RenderTexture(32, 32, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -3f), Vector3.zero, rt);
            try
            {
                RenderSettings.ambientMode = AmbientMode.Custom;
                var sh = new SphericalHarmonicsL2();
                sh.Clear();
                // Add directional + ambient terms so L1/L2 are non-zero while L0 DC average is exact
                sh.AddAmbientLight(new Color(0.4f, 0.6f, 0.8f, 1.0f));
                sh.AddDirectionalLight(Vector3.up, new Color(1.2f, 0.4f, 0.2f, 1.0f), 1.0f);
                RenderSettings.ambientProbe = sh;
                RenderSettings.reflectionIntensity = 1.5f;

                Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                Color[] eval = new Color[6];
                sh.Evaluate(dirs, eval);
                Color expectedDc = Color.black;
                for (int i = 0; i < 6; i++) expectedDc += eval[i];
                expectedDc = (expectedDc / 6.0f) * 1.5f;

                cam.Render();
                yield return null;

                Vector4 glossy = Shader.GetGlobalVector("_GlossyEnvironmentColor");
                Assert.AreEqual(expectedDc.r, glossy.x, 1e-3f, $"_GlossyEnvironmentColor.r mismatch: {glossy} vs {expectedDc}");
                Assert.AreEqual(expectedDc.g, glossy.y, 1e-3f, $"_GlossyEnvironmentColor.g mismatch: {glossy} vs {expectedDc}");
                Assert.AreEqual(expectedDc.b, glossy.z, 1e-3f, $"_GlossyEnvironmentColor.b mismatch: {glossy} vs {expectedDc}");

                // Control: changing reflectionIntensity to 0.5 scales _GlossyEnvironmentColor by 1/3
                RenderSettings.reflectionIntensity = 0.5f;
                cam.Render();
                yield return null;
                Vector4 glossyHalf = Shader.GetGlobalVector("_GlossyEnvironmentColor");
                Assert.AreEqual(glossy.x / 3.0f, glossyHalf.x, 1e-3f, $"_GlossyEnvironmentColor must scale with reflectionIntensity ({glossy} -> {glossyHalf})");
            }
            finally
            {
                RenderSettings.ambientMode = prevMode;
                RenderSettings.ambientProbe = prevProbe;
                RenderSettings.reflectionIntensity = prevReflInt;
            }
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R3_DeferredCameraPos_SpecularAndShadowBiasScale_GPUReadback()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Deferred;
            var asset = CreatePipeline(rd, hdr: true, mainShadows: true, addShadows: false);
            var softField = typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(softField, "UniversalRenderPipelineAsset must declare m_SoftShadowQuality.");
            softField.SetValue(asset, SoftShadowQuality.High);
            asset.shadowDepthBias = 1.0f;
            asset.shadowNormalBias = 0.0f;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            // Camera at (0, 0, -4) looking at quad at origin facing -Z; light shining along +Z gives strong specular at center
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt);
            var lightGo = Track(new GameObject("V8R3DefSpecLight"));
            lightGo.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.color = Color.white;
            light.intensity = 1.5f;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(6f, 6f, 1f);
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.SetColor("_BaseColor", new Color(0.9f, 0.9f, 0.9f, 1f));
            mat.SetFloat("_Metallic", 1.0f);
            mat.SetFloat("_Smoothness", 0.9f);
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            cam.Render();
            yield return null;

            Vector4 defCamPos = Shader.GetGlobalVector("_DeferredCameraPos");
            Assert.AreEqual(0f, defCamPos.x, 1e-3f);
            Assert.AreEqual(0f, defCamPos.y, 1e-3f);
            Assert.AreEqual(-4f, defCamPos.z, 1e-3f, $"_DeferredCameraPos must match world camera position, got {defCamPos}");

            var texHeadOn = Track(ReadBack(rt));
            Color cHeadOn = SampleUV(texHeadOn, 0.5f, 0.5f);
            Assert.Greater(cHeadOn.r, 0.45f, $"Deferred glossy metallic quad viewed head-on must show strong specular highlight, got {cHeadOn}");

            // Control: move camera off-axis to (6, 0, -2) looking at origin; specular lobe must drop sharply
            cam.transform.position = new Vector3(6f, 0f, -2f);
            cam.transform.LookAt(Vector3.zero);
            cam.Render();
            yield return null;

            Vector4 defCamPosMoved = Shader.GetGlobalVector("_DeferredCameraPos");
            Assert.AreEqual(6f, defCamPosMoved.x, 1e-3f, $"_DeferredCameraPos must track updated camera position, got {defCamPosMoved}");
            var texOffAxis = Track(ReadBack(rt));
            Color cOffAxis = SampleUV(texOffAxis, 0.5f, 0.5f);
            Assert.Less(cOffAxis.r, cHeadOn.r - 0.15f,
                $"Moving camera off-axis must drop Deferred specular highlight (headOn={cHeadOn}, offAxis={cOffAxis})");

            // Control: verify SoftShadowQuality bias scaling (Hard=1.0x, Low=1.5x, Medium=2.5x, High=3.5x)
            asset.shadowDepthBias = 1.0f;
            asset.shadowNormalBias = 1.0f;
            light.shadows = LightShadows.Hard;
            cam.Render();
            Vector4 biasHard = Shader.GetGlobalVector("_ShadowBias");

            light.shadows = LightShadows.Soft;
            softField.SetValue(asset, SoftShadowQuality.Low);
            cam.Render();
            Vector4 biasLow = Shader.GetGlobalVector("_ShadowBias");

            softField.SetValue(asset, SoftShadowQuality.Medium);
            cam.Render();
            Vector4 biasMed = Shader.GetGlobalVector("_ShadowBias");

            softField.SetValue(asset, SoftShadowQuality.High);
            cam.Render();
            Vector4 biasHigh = Shader.GetGlobalVector("_ShadowBias");

            Assert.Greater(Mathf.Abs(biasHard.x), 1e-6f, $"Hard shadow depth bias must be non-zero, got {biasHard}");
            Assert.AreEqual(biasHard.x * 1.5f, biasLow.x, Mathf.Abs(biasHard.x) * 0.05f, $"Low soft shadow bias must scale 1.5x Hard ({biasHard} -> {biasLow})");
            Assert.AreEqual(biasHard.x * 2.5f, biasMed.x, Mathf.Abs(biasHard.x) * 0.05f, $"Medium soft shadow bias must scale 2.5x Hard ({biasHard} -> {biasMed})");
            Assert.AreEqual(biasHard.x * 3.5f, biasHigh.x, Mathf.Abs(biasHard.x) * 0.05f, $"High soft shadow bias must scale 3.5x Hard ({biasHard} -> {biasHigh})");
        }

        private sealed class StpOrderProbePass : ScriptableRenderPass
        {
            public bool Executed;
            public Vector4 CapturedMipBias;
            public Vector4 CapturedScaledParams;
            public StpOrderProbePass() { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; }
            public override void RecordRenderGraph(UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, ContextContainer frameData)
            {
                Executed = true;
                CapturedMipBias = Shader.GetGlobalVector("_GlobalMipBias");
                CapturedScaledParams = Shader.GetGlobalVector("_ScaledScreenParams");
            }
            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                Executed = true;
                CapturedMipBias = Shader.GetGlobalVector("_GlobalMipBias");
                CapturedScaledParams = Shader.GetGlobalVector("_ScaledScreenParams");
            }
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R3_StpUpscaling_GlobalMipBias_AndBeforePostProcessOrder_GPUReadback()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            var asset = CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);
            asset.renderScale = 0.8f;
            asset.upscalingFilter = UpscalingFilterSelection.STP;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.6f, 0.3f, 1.0f);

            var rt = Track(new RenderTexture(100, 100, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt);
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(8f, 8f, 1f);
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            mat.SetColor("_BaseColor", new Color(0.2f, 0.9f, 0.4f, 1f));
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            var probePass = new StpOrderProbePass();
            var renderer = asset.GetRenderer(0);
            Assert.IsNotNull(renderer);

            for (int f = 0; f < 3; f++)
            {
                probePass.Executed = false;
                renderer.EnqueuePass(probePass);
                cam.Render();
            }
            yield return null;

            Assert.IsTrue(probePass.Executed, "BeforeRenderingPostProcessing pass must execute (not be cleared prematurely)");
            Assert.AreEqual(Mathf.Log(0.8f, 2f), probePass.CapturedMipBias.x, 1e-3f,
                $"_GlobalMipBias.x during BeforeRenderingPostProcessing must be log2(0.8), got {probePass.CapturedMipBias}");
            Assert.AreEqual(80f, probePass.CapturedScaledParams.x, 1.5f,
                $"BeforeRenderingPostProcessing must run at scaled STP input resolution (80px), got {probePass.CapturedScaledParams}");

            // After STP upscaling completes, _GlobalMipBias resets to (0, 1) for full-res post-processing
            Vector4 postMipBias = Shader.GetGlobalVector("_GlobalMipBias");
            Assert.AreEqual(0f, postMipBias.x, 1e-3f, $"_GlobalMipBias.x must reset to 0 after STP upscale, got {postMipBias}");

            var tex = Track(ReadBack(rt));
            Color c = SampleUV(tex, 0.5f, 0.5f);
            Assert.Greater(c.g, 0.25f, $"STP upscaled green quad must render cleanly without black/magenta, got {c}");
            Assert.Less(c.r, c.g, $"STP upscaled output must preserve green dominance, got {c}");
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R3_SpeedTree9ExtraTexDefault_AndParticlesSimpleLitNoReflProbeKeywords()
        {
            // 1. Particles/Simple Lit must compile cleanly without _REFLECTION_PROBE_BLENDING/_BOX_PROJECTION
            var psl = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");
            Assert.IsNotNull(psl, "Universal Render Pipeline/Particles/Simple Lit must exist");
            Assert.IsTrue(psl.isSupported);
            Assert.IsFalse(psl.keywordSpace.FindKeyword("_REFLECTION_PROBE_BLENDING").isValid,
                "Particles/Simple Lit must not declare _REFLECTION_PROBE_BLENDING");
            Assert.IsFalse(psl.keywordSpace.FindKeyword("_REFLECTION_PROBE_BOX_PROJECTION").isValid,
                "Particles/Simple Lit must not declare _REFLECTION_PROBE_BOX_PROJECTION");

            // 2. SpeedTree9_URP: default EFFECT_EXTRA_TEX = 1.0 reads _ExtraTex (g = metallic = 0) so
            //    a material with _Metallic = 1.0 and black _ExtraTex stays diffuse (NOT chrome metallic!).
            var st9 = Shader.Find("Universal Render Pipeline/Nature/SpeedTree9_URP");
            Assert.IsNotNull(st9, "Universal Render Pipeline/Nature/SpeedTree9_URP must exist");

            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt);
            var lightGo = Track(new GameObject("V8R3ST9Sun"));
            lightGo.transform.rotation = Quaternion.Euler(35f, 25f, 0f);
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Color.white;
            sun.intensity = 2.0f;

            var extraTex = Track(new Texture2D(4, 4, TextureFormat.RGBA32, false, true));
            var extraCols = new Color[16];
            for (int i = 0; i < 16; i++) extraCols[i] = new Color(0.1f, 0.0f, 1.0f, 1.0f); // smooth=0.1, metallic=0, ao=1
            extraTex.SetPixels(extraCols);
            extraTex.Apply(false, false);

            var mat = Track(new Material(st9));
            mat.SetColor("_Color", new Color(0.2f, 0.85f, 0.25f, 1.0f));
            mat.SetFloat("_Metallic", 1.0f);
            mat.SetFloat("_Glossiness", 1.0f);
            mat.SetFloat("_NormalMapKwToggle", 0.0f);
            mat.SetFloat("_HueVariationKwToggle", 0.0f);
            mat.SetTexture("_ExtraTex", extraTex);
            // Deliberately do NOT set EFFECT_EXTRA_TEX — relies on shader default = 1.0!

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(6f, 6f, 1f);
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            cam.Render();
            yield return null;
            var texDefault = Track(ReadBack(rt));
            Color cDefault = SampleUV(texDefault, 0.5f, 0.5f);
            Assert.Greater(cDefault.g, 0.35f,
                $"SpeedTree9_URP default EFFECT_EXTRA_TEX=1.0 must use _ExtraTex.g (metallic=0) for diffuse green needles, got {cDefault}");

            // Control: explicitly disabling EFFECT_EXTRA_TEX=0.0 applies _Metallic=1.0 directly (killing diffuse)
            mat.SetFloat("EFFECT_EXTRA_TEX", 0.0f);
            cam.Render();
            yield return null;
            var texDisabled = Track(ReadBack(rt));
            Color cDisabled = SampleUV(texDisabled, 0.5f, 0.5f);
            Assert.Less(cDisabled.g, cDefault.g - 0.15f,
                $"Control EFFECT_EXTRA_TEX=0.0 must fall back to _Metallic=1.0 and darken off-axis diffuse (default={cDefault}, disabled={cDisabled})");
        }

        [Test]
        public void V8R4_ShadowUtils_BiasFormulas_SliceTransform_AndMaxTileResolution()
        {
            var shadowData = new UniversalShadowData
            {
                supportsSoftShadows = false,
                bias = new List<Vector4> { new Vector4(1.0f, 1.0f, 0f, 0f) },
            };

            // 1. Directional: frustumSize = 2 / |m00|, no artificial 0.002f floor
            var dirLight = new VisibleLight { lightType = LightType.Directional };
            Matrix4x4 ortho = Matrix4x4.Ortho(-50f, 50f, -50f, 50f, 0.1f, 200f); // m00 = 0.02 -> frustumSize = 100
            Vector4 dirBias = ShadowUtils.GetShadowBias(ref dirLight, 0, shadowData, ortho, 2048f);
            float expectedDirTexel = 100f / 2048f;
            Assert.AreEqual(-expectedDirTexel, dirBias.x, 1e-5f, "Directional depthBias must be -userBias * (2/|m00|) / res");
            Assert.AreEqual(-expectedDirTexel, dirBias.y, 1e-5f, "Directional normalBias must be -userNormalBias * (2/|m00|) / res");
            // Tight frustum (m00 = 2.0 -> frustumSize = 1.0, texel = 1/2048 = 0.000488 < 0.002) must NOT clamp to 0.002
            Matrix4x4 tightOrtho = Matrix4x4.Ortho(-0.5f, 0.5f, -0.5f, 0.5f, 0.1f, 10f);
            Vector4 tightDirBias = ShadowUtils.GetShadowBias(ref dirLight, 0, shadowData, tightOrtho, 2048f);
            Assert.AreEqual(-(1.0f / 2048f), tightDirBias.x, 1e-6f, "Directional bias must not clamp to artificial 0.002 floor");

            // 2. Spot: URP 17.0 returns -0.0225527436 at 60°, range 20, resolution 512.
            var spotLight = new VisibleLight { lightType = LightType.Spot, spotAngle = 60f, range = 20f };
            Matrix4x4 spotProj = Matrix4x4.Perspective(60f, 1f, 0.1f, 20f);
            Vector4 spotBias = ShadowUtils.GetShadowBias(ref spotLight, 0, shadowData, spotProj, 512f);
            float expectedSpotTexel = (spotLight.range * Mathf.Tan(30f * Mathf.Deg2Rad)) / 512f;
            Assert.AreEqual(-expectedSpotTexel, spotBias.x, 1e-5f, "Spot depthBias must use range*tan(spotAngle/2)/res");
            Assert.AreEqual(-expectedSpotTexel, spotBias.y, 1e-5f, "Spot normalBias must use range*tan(spotAngle/2)/res");

            // 3. Point: normalBias MUST be 0, depthBias uses the guarded face at half range
            var pointLight = new VisibleLight { lightType = LightType.Point, range = 12f };
            Vector4 pointBias = ShadowUtils.GetShadowBias(ref pointLight, 0, shadowData, Matrix4x4.identity, 256f);
            const float fovBias = 2.03f; // 256px hard-shadow face
            float expectedPointTexel = (pointLight.range * Mathf.Tan((90f + fovBias) * 0.5f * Mathf.Deg2Rad)) / 256f;
            Assert.AreEqual(-expectedPointTexel, pointBias.x, 1e-5f, "Point depthBias must use range*tan((90+fovBias)/2)/res");
            Assert.AreEqual(0f, pointBias.y, 1e-6f, "Point light shadow normalBias MUST be forced to 0");

            // 4. GetMaxTileResolutionInAtlas & ApplySliceTransform
            Assert.AreEqual(512, ShadowUtils.GetMaxTileResolutionInAtlas(2048, 2048, 16));
            Assert.AreEqual(256, ShadowUtils.GetMaxTileResolutionInAtlas(2048, 2048, 17));
            var slice = new ShadowSliceData
            {
                offsetX = 512,
                offsetY = 1024,
                resolution = 512,
                shadowTransform = Matrix4x4.identity,
            };
            ShadowUtils.ApplySliceTransform(ref slice, 2048, 2048);
            Assert.AreEqual(0.25f, slice.shadowTransform.m00, 1e-5f);
            Assert.AreEqual(0.25f, slice.shadowTransform.m11, 1e-5f);
            Assert.AreEqual(0.25f, slice.shadowTransform.m03, 1e-5f);
            Assert.AreEqual(0.50f, slice.shadowTransform.m13, 1e-5f);
        }

        private sealed class R4DescriptorProbePass : ScriptableRenderPass
        {
            public GraphicsFormat CapturedColorFormat;
            public Matrix4x4 CapturedProj;
            public Matrix4x4 CapturedNonJitteredProj;
            public Matrix4x4 CapturedGpuProj;
            public Matrix4x4 CapturedGpuProjNoJitter;
            public bool Executed;

            public R4DescriptorProbePass()
            {
                // Run inside the active jittered camera scope (before finally { ResetProjectionMatrix(); })
                // so CapturedProj/CapturedGpuProj observe active STP Halton jitter while the NoJitter
                // counterparts observe the unjittered base projection.
                renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
            }

            public override void RecordRenderGraph(UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, ContextContainer frameData)
            {
                Executed = true;
                var camData = frameData.Get<UniversalCameraData>();
                CapturedColorFormat = camData.cameraTargetDescriptor.graphicsFormat;
                CapturedProj = camData.camera.projectionMatrix;
                CapturedNonJitteredProj = camData.camera.nonJitteredProjectionMatrix;
                CapturedGpuProj = camData.GetGPUProjectionMatrix();
                CapturedGpuProjNoJitter = camData.GetGPUProjectionMatrixNoJitter();
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                Executed = true;
                CapturedColorFormat = renderingData.cameraData.cameraTargetDescriptor.graphicsFormat;
                CapturedProj = renderingData.cameraData.camera.projectionMatrix;
                CapturedNonJitteredProj = renderingData.cameraData.camera.nonJitteredProjectionMatrix;
                CapturedGpuProj = renderingData.cameraData.GetGPUProjectionMatrix();
                CapturedGpuProjNoJitter = renderingData.cameraData.GetGPUProjectionMatrixNoJitter();
            }
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R4_PostProcess_LutGammaDirection_SplitToning_SMH_HueShift()
        {
            // Tests BOTH HDR (LutBuilderHdr) and LDR (LutBuilderLdr) paths:
            //   1. LiftGammaGain gamma.w > 0 MUST brighten midtones (reciprocal exponent < 1); gamma.w < 0 darkens!
            //   2. SplitToning SoftLight + balance shifts midtones toward highlights (+80) vs shadows (-80).
            //   3. ShadowsMidtonesHighlights green midtones boost green over red/blue.
            //   4. ColorAdjustments.hueShift = +120 rotates pure red toward green via HSV.
            bool[] hdrModes = { true, false };
            foreach (bool isHdr in hdrModes)
            {
                var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
                rd.renderingMode = RenderingMode.Forward;
                CreatePipeline(rd, hdr: isHdr, mainShadows: false, addShadows: false);

                var rt = Track(new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32));
                rt.Create();
                var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt, postProcess: true);
                cam.allowHDR = isHdr;

                var unlitMat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
                unlitMat.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.5f, 1f));
                var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
                quad.transform.position = Vector3.zero;
                quad.transform.localScale = new Vector3(6f, 6f, 1f);
                quad.GetComponent<Renderer>().sharedMaterial = unlitMat;

                var volGo = Track(new GameObject("V8R4PostVol_" + (isHdr ? "HDR" : "LDR")));
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 100f;
                var profile = Track(ScriptableObject.CreateInstance<VolumeProfile>());
                vol.sharedProfile = profile;

                var lgg = profile.Add<LiftGammaGain>(true);
                lgg.active = false;
                var st = profile.Add<SplitToning>(true);
                st.active = false;
                var smh = profile.Add<ShadowsMidtonesHighlights>(true);
                smh.active = false;
                var ca = profile.Add<ColorAdjustments>(true);
                ca.active = false;

                // Baseline neutral mid-gray
                cam.Render();
                yield return null;
                Color cBase = SampleUV(Track(ReadBack(rt)), 0.5f, 0.5f);

                // 1. LiftGammaGain: gamma.w = +0.5 MUST brighten mid-gray; gamma.w = -0.5 MUST darken!
                lgg.active = true;
                lgg.gamma.overrideState = true;
                lgg.gamma.value = new Vector4(1f, 1f, 1f, 0.5f);
                cam.Render();
                yield return null;
                Color cGammaPos = SampleUV(Track(ReadBack(rt)), 0.5f, 0.5f);

                lgg.gamma.value = new Vector4(1f, 1f, 1f, -0.5f);
                cam.Render();
                yield return null;
                Color cGammaNeg = SampleUV(Track(ReadBack(rt)), 0.5f, 0.5f);

                Assert.Greater(cGammaPos.r, cBase.r + 0.06f,
                    $"[HDR={isHdr}] Positive LiftGammaGain.gamma.w (+0.5) must BRIGHTEN midtones (base={cBase}, pos={cGammaPos})");
                Assert.Less(cGammaNeg.r, cBase.r - 0.06f,
                    $"[HDR={isHdr}] Negative LiftGammaGain.gamma.w (-0.5) must DARKEN midtones (base={cBase}, neg={cGammaNeg})");
                lgg.active = false;

                // 2. SplitToning SoftLight + balance
                st.active = true;
                st.shadows.overrideState = true;
                st.shadows.value = new Color(1f, 0.1f, 0.1f, 1f);
                st.highlights.overrideState = true;
                st.highlights.value = new Color(0.1f, 0.1f, 1f, 1f);
                st.balance.overrideState = true;

                st.balance.value = 80f;
                cam.Render();
                yield return null;
                Color cSplitHi = SampleUV(Track(ReadBack(rt)), 0.5f, 0.5f);

                st.balance.value = -80f;
                cam.Render();
                yield return null;
                Color cSplitLo = SampleUV(Track(ReadBack(rt)), 0.5f, 0.5f);

                Assert.Greater(cSplitHi.b, cSplitHi.r + 0.05f,
                    $"[HDR={isHdr}] SplitToning balance=+80 must bias mid-gray toward blue highlights ({cSplitHi})");
                Assert.Greater(cSplitLo.r, cSplitLo.b + 0.05f,
                    $"[HDR={isHdr}] SplitToning balance=-80 must bias mid-gray toward red shadows ({cSplitLo})");
                st.active = false;

                // 3. ShadowsMidtonesHighlights midtone tint
                smh.active = true;
                smh.midtones.overrideState = true;
                smh.midtones.value = new Vector4(0.5f, 1.5f, 0.5f, 0f);
                cam.Render();
                yield return null;
                Color cSmh = SampleUV(Track(ReadBack(rt)), 0.5f, 0.5f);
                Assert.Greater(cSmh.g, cSmh.r + 0.10f,
                    $"[HDR={isHdr}] ShadowsMidtonesHighlights green midtones must boost green over red ({cSmh})");
                smh.active = false;

                // 4. HSV HueShift (+120 deg rotates red -> green)
                unlitMat.SetColor("_BaseColor", new Color(0.85f, 0.1f, 0.1f, 1f));
                ca.active = true;
                ca.hueShift.overrideState = true;
                ca.hueShift.value = 120f;
                cam.Render();
                yield return null;
                Color cHue = SampleUV(Track(ReadBack(rt)), 0.5f, 0.5f);
                Assert.Greater(cHue.g, cHue.r + 0.25f,
                    $"[HDR={isHdr}] HueShift=+120deg must rotate red quad to green via HSV ({cHue})");

                volGo.SetActive(false);
                quad.SetActive(false);
            }
        }

        [UnityTest]
        public IEnumerator Gpu3D_V8R4_STP_PreservesNonJitteredProjection_AndHdrCameraTargetDescriptorFormat()
        {
            var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
            rd.renderingMode = RenderingMode.Forward;
            var asset = CreatePipeline(rd, hdr: true, mainShadows: false, addShadows: false);
            asset.renderScale = 0.8f;
            asset.upscalingFilter = UpscalingFilterSelection.STP;

            var rt = Track(new RenderTexture(100, 100, 24, RenderTextureFormat.ARGB32));
            rt.Create();
            var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -4f), Vector3.zero, rt, postProcess: false);
            cam.allowHDR = true;

            var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
            quad.transform.position = Vector3.zero;
            quad.transform.localScale = new Vector3(4f, 4f, 1f);
            var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            mat.SetColor("_BaseColor", new Color(0.2f, 0.7f, 0.3f, 1f));
            quad.GetComponent<Renderer>().sharedMaterial = mat;

            var probePass = new R4DescriptorProbePass();
            var renderer = asset.GetRenderer(0);
            for (int f = 0; f < 3; f++)
            {
                probePass.Executed = false;
                renderer.EnqueuePass(probePass);
                cam.Render();
                yield return null;
            }

            Assert.IsTrue(probePass.Executed, "R4DescriptorProbePass must execute");
            Assert.IsTrue(
                probePass.CapturedColorFormat == GraphicsFormat.B10G11R11_UFloatPack32
                || probePass.CapturedColorFormat == GraphicsFormat.R16G16B16A16_SFloat,
                $"HDR cameraTargetDescriptor must report HDR graphicsFormat (not R8G8B8A8_UNorm), got {probePass.CapturedColorFormat}");

            // Positive control: inside AfterRenderingOpaques, STP MUST apply non-zero Halton jitter to projectionMatrix
            // and GetGPUProjectionMatrix() (Halton base-3 never equals 0.5, so m12 jitter is strictly non-zero).
            float jitterMag = Mathf.Max(Mathf.Abs(probePass.CapturedProj.m02), Mathf.Abs(probePass.CapturedProj.m12));
            float gpuJitterMag = Mathf.Max(Mathf.Abs(probePass.CapturedGpuProj.m02), Mathf.Abs(probePass.CapturedGpuProj.m12));
            Assert.Greater(jitterMag, 1e-5f,
                $"Control failed: STP must apply non-zero jitter during active camera pass (m02={probePass.CapturedProj.m02}, m12={probePass.CapturedProj.m12})");
            Assert.Greater(gpuJitterMag, 1e-5f,
                $"Control failed: GetGPUProjectionMatrix must include STP jitter during active camera pass (m02={probePass.CapturedGpuProj.m02}, m12={probePass.CapturedGpuProj.m12})");

            // While jitter is active, camera.nonJitteredProjectionMatrix MUST remain unjittered (m02 == 0, m12 == 0)
            Assert.AreEqual(0f, probePass.CapturedNonJitteredProj.m02, 1e-5f,
                $"STP jitter must not pollute camera.nonJitteredProjectionMatrix.m02 during pass (got {probePass.CapturedNonJitteredProj.m02})");
            Assert.AreEqual(0f, probePass.CapturedNonJitteredProj.m12, 1e-5f,
                $"STP jitter must not pollute camera.nonJitteredProjectionMatrix.m12 during pass (got {probePass.CapturedNonJitteredProj.m12})");

            // And GetGPUProjectionMatrixNoJitter must match unjittered GPU projection (not the jittered projection)
            Matrix4x4 expectedNoJitGpu = GL.GetGPUProjectionMatrix(probePass.CapturedNonJitteredProj, true);
            Assert.AreEqual(0f, probePass.CapturedGpuProjNoJitter.m02, 1e-5f,
                $"UniversalCameraData.GetGPUProjectionMatrixNoJitter.m02 must be 0 during jittered pass (got {probePass.CapturedGpuProjNoJitter.m02})");
            Assert.AreEqual(0f, probePass.CapturedGpuProjNoJitter.m12, 1e-5f,
                $"UniversalCameraData.GetGPUProjectionMatrixNoJitter.m12 must be 0 during jittered pass (got {probePass.CapturedGpuProjNoJitter.m12})");
            Assert.AreEqual(expectedNoJitGpu.m02, probePass.CapturedGpuProjNoJitter.m02, 1e-4f,
                "UniversalCameraData.GetGPUProjectionMatrixNoJitter must match unjittered GPU projection");
            Assert.AreEqual(expectedNoJitGpu.m12, probePass.CapturedGpuProjNoJitter.m12, 1e-4f,
                "UniversalCameraData.GetGPUProjectionMatrixNoJitter must match unjittered GPU projection");
        }

        [UnityTest]
        public IEnumerator Gpu3D_Gles30_NoCompute_Renders3DSceneWithoutArgumentException()
        {
            const uint kGles30NoComputeCaps = 0x80000000u | (4u << 16) | (1u << 20);
            var nativeType = Type.GetType("Unbound.Runtime.Native, UnityEngine.CoreModule", throwOnError: false);
            var capsField = nativeType?.GetField("GpuShaderCapsOverride", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (capsField == null)
                Assert.Ignore("Requires Unbound GpuShaderCapsOverride to emulate GLES 3.0 without compute shaders.");

            uint? prevCaps = (uint?)capsField.GetValue(null);
            capsField.SetValue(null, (uint?)kGles30NoComputeCaps);
            try
            {
                Assert.IsFalse(SystemInfo.supportsComputeShaders, "GLES 3.0 override must disable compute shaders");
                ProbeReferenceVolume.instance.Cleanup();

                var rd = Track(ScriptableObject.CreateInstance<UniversalRendererData>());
                rd.renderingMode = RenderingMode.Forward;
                var asset = CreatePipeline(rd, hdr: false, mainShadows: false, addShadows: false);
                typeof(UniversalRenderPipelineAsset)
                    .GetField("m_LightProbeSystem", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(asset, LightProbeSystem.ProbeVolumes);
                typeof(UniversalRenderPipelineAsset)
                    .GetField("m_ProbeVolumeSHBands", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(asset, ProbeVolumeSHBands.SphericalHarmonicsL1);
                // Re-create the active pipeline instance after enabling ProbeVolumes so UniversalRenderPipeline..ctor runs with ProbeVolumes + no compute.
                GraphicsSettings.defaultRenderPipeline = null;
                QualitySettings.renderPipeline = null;
                GraphicsSettings.defaultRenderPipeline = asset;
                QualitySettings.renderPipeline = asset;

                var rt = Track(new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32));
                rt.Create();
                var cam = CreateCamera(m_CreatedObjects, new Vector3(0f, 0f, -5f), Vector3.zero, rt, postProcess: false);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.05f, 0.15f, 1f);

                var quad = Track(GameObject.CreatePrimitive(PrimitiveType.Quad));
                quad.transform.position = Vector3.zero;
                quad.transform.localScale = new Vector3(2f, 2f, 1f);
                var mat = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
                mat.SetColor("_BaseColor", new Color(0.1f, 0.85f, 0.2f, 1f));
                quad.GetComponent<Renderer>().sharedMaterial = mat;

                Assert.DoesNotThrow(() => cam.Render());
                yield return null;

                var tex = Track(ReadBack(rt));
                Color center = SampleUV(tex, 0.5f, 0.5f);
                Color corner = SampleUV(tex, 0.05f, 0.05f);
                Assert.Greater(center.g, 0.55f, $"URP 3D quad must render on GLES 3.0 without compute shaders (got center={center})");
                Assert.Less(center.r, 0.25f, $"URP 3D quad red channel must match green quad (got center={center})");
                Assert.Less(corner.g, 0.2f, $"Background corner must remain clear color, not smeared quad (got corner={corner})");
                Assert.Greater(corner.b, corner.r + 0.03f, $"Background corner must preserve blue clear color (got corner={corner})");
            }
            finally
            {
                ProbeReferenceVolume.instance.Cleanup();
                capsField.SetValue(null, prevCaps);
            }
        }
    }
}
