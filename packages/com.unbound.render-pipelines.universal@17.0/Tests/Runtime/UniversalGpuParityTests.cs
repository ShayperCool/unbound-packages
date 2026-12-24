using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    public partial class UniversalGpuParityTests
    {
        readonly List<Object> owned = new List<Object>();
        RenderPipelineAsset oldPipeline, oldQuality;
        Color oldAmbient;
        AmbientMode oldMode;
        bool fog;

        [SetUp]
        public void SetUp()
        {
            oldPipeline = GraphicsSettings.defaultRenderPipeline;
            oldQuality = QualitySettings.renderPipeline;
            oldAmbient = RenderSettings.ambientLight;
            oldMode = RenderSettings.ambientMode;
            fog = RenderSettings.fog;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
        }

        [TearDown]
        public void TearDown()
        {
            GraphicsSettings.defaultRenderPipeline = oldPipeline;
            QualitySettings.renderPipeline = oldQuality;
            RenderSettings.ambientMode = oldMode;
            RenderSettings.ambientLight = oldAmbient;
            RenderSettings.fog = fog;
            for (int i = owned.Count - 1; i >= 0; --i)
                if (owned[i] != null) Object.DestroyImmediate(owned[i]);
            owned.Clear();
        }

        T Own<T>(T obj) where T : Object
        {
            owned.Add(obj);
            return obj;
        }

        Material Mat(string name)
        {
            var shader = Shader.Find(name);
            Assert.IsNotNull(shader, name);
            return Own(new Material(shader));
        }

        RenderTexture Target(int w, int h, int depth = 0, RenderTextureFormat format = RenderTextureFormat.ARGBHalf)
        {
            var rt = Own(new RenderTexture(w, h, depth, format, RenderTextureReadWrite.Linear));
            rt.Create();
            return rt;
        }

        Camera SetCamera(ScriptableRendererData data, int size, out UniversalRenderPipelineAsset asset)
        {
            asset = Own(UniversalRenderPipelineAsset.Create(data));
            asset.supportsHDR = true;
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;
            var cam = Own(new GameObject("Readback camera")).AddComponent<Camera>();
            cam.enabled = false;
            cam.targetTexture = Target(size, size, 24);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.allowHDR = true;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.fieldOfView = 60;
            cam.aspect = 1;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            return cam;
        }

        Renderer Quad(Material mat, float z)
        {
            var go = Own(GameObject.CreatePrimitive(PrimitiveType.Quad));
            go.transform.position = Vector3.forward * z;
            go.transform.localScale = Vector3.one * 40;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            return renderer;
        }

        Color[] Read(RenderTexture rt)
        {
            Assert.IsNotNull(rt);
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = rt;
                var tex = Own(new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true));
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                return tex.GetPixels();
            }
            finally { RenderTexture.active = previous; }
        }

        // Compare every pixel and every tile, including partial tiles at the edge.
        static void Check(string label, int width, int height, Func<int, float> error, float meanLimit, float tileLimit)
        {
            double total = 0;
            float peak = 0;
            for (int y = 0; y < height; y += 8)
            for (int x = 0; x < width; x += 8)
            {
                float sum = 0;
                int count = 0;
                for (int j = y; j < Math.Min(y + 8, height); j++)
                for (int i = x; i < Math.Min(x + 8, width); i++)
                {
                    sum += error(j * width + i);
                    count++;
                }
                total += sum;
                peak = Mathf.Max(peak, sum / count);
            }
            double mean = total / (width * height);
            float peak32 = 0;
            for (int y = 0; y < height; y += 32)
            for (int x = 0; x < width; x += 32)
            {
                float sum = 0;
                int count = 0;
                for (int j = y; j < Math.Min(y + 32, height); j++)
                for (int i = x; i < Math.Min(x + 32, width); i++)
                {
                    sum += error(j * width + i);
                    count++;
                }
                peak32 = Mathf.Max(peak32, sum / count);
            }
            Debug.Log($"{label} MAE {mean:F5}, worst 8x8 {peak:F5}, worst 32x32 {peak32:F5}");
            Assert.IsTrue(mean <= meanLimit && peak <= tileLimit && peak32 <= tileLimit,
                $"{label} MAE {mean} (limit {meanLimit}), worst 8x8 {peak}, worst 32x32 {peak32} (limit {tileLimit})");
        }

        static float Rgb(Color a, Color b) =>
            (Mathf.Abs(a.r-b.r) + Mathf.Abs(a.g-b.g) + Mathf.Abs(a.b-b.b)) * 85f;

        [UnityTest]
        public IEnumerator StpPanReprojectsStaticSurfaceAndResolvesNativeSize()
        {
            const int size = 96;
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            var cam = SetCamera(data, size, out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            var mat = Mat("Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor", Color.green);
            Quad(mat, 10f);
            var extra = cam.GetUniversalAdditionalCameraData();
            var step = new Vector3(1.8f, 0.85f, 0);
            foreach (float scale in new[] { 0.8f, 1f })
            {
                mat.SetColor("_BaseColor", Color.green);
                asset.renderScale = scale;
                cam.transform.position = Vector3.zero;
                cam.Render();
                yield return null;
                cam.transform.position = step;
                cam.Render();
                yield return null;
                var motion = Shader.GetGlobalTexture("_MotionVectorTexture") as RenderTexture;
                Assert.IsNotNull(motion);
                Assert.AreEqual(Mathf.RoundToInt(size * scale), motion.width, "Native STP must render a fresh velocity field");
                var v = Read(motion);
                float factor = -size * 0.5f * cam.nonJitteredProjectionMatrix.m11 / 10f;
                float dx = factor * step.x, dy = factor * step.y;
                Debug.Log($"Motion {scale} got {v[v.Length/2].r*size}, {v[v.Length/2].g*size} expected {dx}, {dy}");
                Check($"Pan {scale}", motion.width, motion.height,
                    i => Mathf.Max(Mathf.Abs(v[i].r * size - dx), Mathf.Abs(v[i].g * size - dy)), 0.15f, 0.49f);
                foreach (var pixel in v)
                    if (Mathf.Abs(pixel.r * size - dx) >= 0.5f || Mathf.Abs(pixel.g * size - dy) >= 0.5f)
                        Assert.Fail("Static point misses history by half a pixel");
                mat.SetColor("_BaseColor", Color.blue);
                extra.resetHistory = true;
                cam.Render();
                yield return null;
                var result = Read(cam.targetTexture);
                Check($"STP {scale}", size, size, i => Rgb(result[i], Color.blue), 1f, 3f);
                Assert.IsFalse(extra.resetHistory, "Consume the camera cut once");
            }
        }

        sealed class CameraProbe : ScriptableRenderPass
        {
            public Matrix4x4 projection;
            public GraphicsFormat format;
            public AntialiasingMode aa;
            public bool alpha;
            public Vector4 legacyBias, frameBias;
            public CameraProbe() { renderPassEvent = RenderPassEvent.AfterRenderingOpaques; }
            public override void RecordRenderGraph(RenderGraphModule.RenderGraph graph, ContextContainer frameData)
            {
                var view = frameData.Get<UniversalCameraData>();
                projection = view.camera.projectionMatrix;
                format = view.cameraTargetDescriptor.graphicsFormat;
                aa = view.antialiasing;
                alpha = view.isAlphaOutputEnabled;
                var lights = frameData.Get<UniversalRenderingData>().cullResults.visibleLights;
                var shadows = frameData.Get<UniversalShadowData>();
                var legacy = new RenderingData(frameData).shadowData;
                for (int i = 0; i < lights.Length; ++i)
                {
                    var light = lights[i];
                    if (light.lightType != LightType.Directional) continue;
                    legacyBias = ShadowUtils.GetShadowBias(ref light,i,ref legacy,Matrix4x4.identity,256);
                    frameBias = ShadowUtils.GetShadowBias(ref light,i,shadows,Matrix4x4.identity,256);
                    break;
                }
            }
        }

        [UnityTest]
        public IEnumerator NativeStpRespectsCameraProjectionVolumeAndLifetime()
        {
            const int n = 64;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            asset.renderScale = 1;
            cam.orthographic = true;
            cam.orthographicSize = 4;
            var custom = cam.projectionMatrix;
            custom.m03 += 0.125f;
            cam.projectionMatrix = custom;
            var extra = cam.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = false;
            var vol = Own(new GameObject("Exposure")).AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 100;
            var profile = Own(ScriptableObject.CreateInstance<VolumeProfile>());
            vol.sharedProfile = profile;
            profile.Add<ColorAdjustments>(true).postExposure.Override(-4);
            var mat = Mat("Universal Render Pipeline/Unlit");
            mat.SetColor("_BaseColor",Color.green);
            Quad(mat,10);
            var renderer = asset.GetRenderer(0);
            var probe = new CameraProbe();
            renderer.EnqueuePass(probe);
            cam.Render();
            yield return null;
            var plain = Read(cam.targetTexture);
            Check("Native STP without grading",n,n,i => Rgb(plain[i],Color.green),1,3);
            Assert.AreEqual(AntialiasingMode.TemporalAntiAliasing, probe.aa);
            Assert.AreEqual(GraphicsFormat.R16G16B16A16_SFloat, probe.format);
            Assert.AreEqual(custom,cam.projectionMatrix,"Restore custom projection");
            Assert.AreEqual(custom.m02,probe.projection.m02);
            Assert.AreEqual(custom.m12,probe.projection.m12);
            float dy = Mathf.Abs(probe.projection.m13-custom.m13)*n*0.5f;
            Assert.IsTrue(dy>0 && dy<=0.5f,"Orthographic jitter translates clip coordinates independent of depth");

            extra.renderPostProcessing = true;
            cam.Render();
            yield return null;
            var dark = Read(cam.targetTexture);
            Assert.Less(dark[n*n/2].g,0.5f,"Exposure takes effect when enabled");
            cam.ResetProjectionMatrix();
            cam.orthographicSize = 8;
            Assert.AreEqual(0.125f,cam.projectionMatrix.m11,0.0001f,"Automatic camera projection remains responsive");
            var histories = (IDictionary)typeof(UniversalRenderer).GetField("m_StpHistories",
                BindingFlags.NonPublic | BindingFlags.Instance).GetValue(renderer);
            int id = cam.GetInstanceID();
            Assert.IsTrue(histories.Contains(id));
            Object.DestroyImmediate(cam.gameObject);
            var next = Own(new GameObject("Next camera")).AddComponent<Camera>();
            next.enabled = false;
            next.targetTexture = Target(n,n,24);
            next.gameObject.AddComponent<UniversalAdditionalCameraData>();
            next.Render();
            yield return null;
            Assert.IsFalse(histories.Contains(id),"Destroy the camera's previous view and history together");

            asset.upscalingFilter = UpscalingFilterSelection.Linear;
            asset.renderScale = 0.5f;
            typeof(UniversalRenderPipelineAsset).GetField("m_AllowPostProcessAlphaOutput",
                BindingFlags.NonPublic | BindingFlags.Instance).SetValue(asset,true);
            next.clearFlags = CameraClearFlags.SolidColor;
            next.backgroundColor = new Color(0,0,0,0.25f);
            next.cullingMask = 0;
            renderer.EnqueuePass(probe);
            next.Render();
            yield return null;
            var alpha = Read(next.targetTexture);
            Assert.IsTrue(probe.alpha);
            Check("HDR intermediate alpha",n,n,i => Mathf.Abs(alpha[i].a-0.25f),0.001f,0.001f);
            const GraphicsFormat packed = GraphicsFormat.B10G11R11_UFloatPack32;
            if (SystemInfo.IsFormatSupported(packed,GraphicsFormatUsage.Render) &&
                SystemInfo.IsFormatSupported(packed,GraphicsFormatUsage.Blend))
            {
                next.targetTexture = Own(new RenderTexture(new RenderTextureDescriptor(n,n,packed,24)));
                next.targetTexture.Create();
                renderer.EnqueuePass(probe);
                next.Render();
                yield return null;
                Assert.IsFalse(probe.alpha,"An RGB-only target cannot preserve output alpha");
            }
        }

        [UnityTest]
        public IEnumerator StpCutoutDepthMatchesBiasedMaterialCoverage()
        {
            const int n = 96;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()),n,out var asset);
            asset.upscalingFilter = UpscalingFilterSelection.STP;
            asset.renderScale = 0.5f;
            var back = Mat("Universal Render Pipeline/Unlit");
            back.SetColor("_BaseColor",Color.red);
            Quad(back,10);
            var cutout = Mat("Universal Render Pipeline/Unlit");
            cutout.SetFloat("_Cutoff",0.5f);
            cutout.SetFloat("_AlphaClip",1);
            cutout.EnableKeyword("_ALPHATEST_ON");
            var surface = Quad(cutout,5);
            // Exactly one texel per output pixel. Mip 0 is a hole, mip 1 is opaque.
            surface.transform.localScale = Vector3.one*(256f*10/(cam.projectionMatrix.m11*n));
            var map = Own(new Texture2D(256,256,TextureFormat.RGBA32,true,true));
            map.filterMode = FilterMode.Point;
            for (int l = 0; l < map.mipmapCount; ++l)
            {
                int side = 256 >> l;
                var px = new Color[side*side];
                for (int j = 0; j < px.Length; j++) px[j] = l==0 ? Color.clear : Color.green;
                map.SetPixels(px,l);
            }
            map.Apply(false);
            cutout.SetTexture("_BaseMap",map);
            cam.Render();
            yield return null;
            cam.transform.position = Vector3.right;
            cam.Render();
            yield return null;
            var color = Read(cam.targetTexture);
            Check("Cutout color",n,n,i => Rgb(color[i],Color.red),1,3);
            var motion = Read(Shader.GetGlobalTexture("_MotionVectorTexture") as RenderTexture);
            float dx = -n*cam.projectionMatrix.m11/20f;
            Check("Cutout depth",n/2,n/2,i => Mathf.Abs(motion[i].r*n-dx),0.15f,0.49f);
        }

        [UnityTest]
        public IEnumerator StpUsesOutputResolutionForMaterialMipSelection()
        {
            const int n = 96;
            var cam = SetCamera(Own(ScriptableObject.CreateInstance<UniversalRendererData>()), n, out var asset);
            cam.orthographic = true;
            // A 40-unit quad spans 256 output pixels and 128 input pixels.
            cam.orthographicSize = 7.5f;
            var mat = Mat("Universal Render Pipeline/Unlit");
            var tex = Own(new Texture2D(256, 256, TextureFormat.RGBA32, true, true));
            tex.filterMode = FilterMode.Point;
            for (int l = 0; l < tex.mipmapCount; l++)
            {
                int side = Mathf.Max(1, 256 >> l);
                var pixels = new Color[side*side];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = l == 0 ? Color.green : Color.red;
                tex.SetPixels(pixels,l);
            }
            tex.Apply(false);
            mat.SetTexture("_BaseMap",tex);
            mat.SetColor("_BaseColor",Color.white);
            Quad(mat,10);
            asset.renderScale = 0.5f;
            foreach (var filter in new[] { UpscalingFilterSelection.STP, UpscalingFilterSelection.Linear })
            {
                asset.upscalingFilter = filter;
                cam.Render();
                yield return null;
                var result = Read(cam.targetTexture);
                // Both filters shade the same reduced-resolution input.
                Color expected = Color.green;
                Debug.Log($"Mip {filter} {result[0]} bias {Shader.GetGlobalVector("_GlobalMipBias").x}");
                Check($"Material mip {filter}",n,n,i => Rgb(result[i],expected),1,3);
                Assert.AreEqual(0, Shader.GetGlobalVector("_GlobalMipBias").x, 0.0001f);
            }
        }

        Texture2D Pattern(int w, int h, Func<int,Color> value)
        {
            var t = Own(new Texture2D(w, h, TextureFormat.RGBAFloat, false, true));
            var pixels = new Color[w*h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = value(i);
            t.SetPixels(pixels);
            t.Apply();
            return t;
        }

        RenderTexture Bake(bool hdr, float gain)
        {
            var lut = Target(1024, 32, 0, hdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32);
            var builder = Mat("Hidden/Universal Render Pipeline/LutBuilder" + (hdr ? "Hdr" : "Ldr"));
            builder.SetVector("_Lut_Params", new Vector4(32, 0.5f/1024, 0.5f/32, 32f/31));
            builder.SetVector("_ColorAdjustmentsParams", new Vector4(0,1,0,1));
            foreach (string property in new[] {"_ColorBalance", "_Gamma", "_Shadows", "_Midtones", "_Highlights", "_ColorFilter"})
                builder.SetVector(property, Vector4.one);
            builder.SetVector("_Gain", Vector4.one * gain);
            builder.SetVector("_Lift", Vector4.zero);
            builder.SetVector("_SplitToningShadows", new Vector4(0.5f,0.5f,0.5f,0));
            builder.SetVector("_SplitToningHighlights", new Vector4(0.5f,0.5f,0.5f,0));
            builder.SetVector("_ChannelMixerRed", new Vector4(1,0,0,0));
            builder.SetVector("_ChannelMixerGreen", new Vector4(0,1,0,0));
            builder.SetVector("_ChannelMixerBlue", new Vector4(0,0,1,0));
            if (hdr) builder.EnableKeyword("_TONEMAP_NEUTRAL");
            Graphics.Blit(Texture2D.blackTexture, lut, builder, 0);
            return lut;
        }

        static float Neutral(float x)
        {
            float Curve(float v) => (0.2f*v*v + 0.0696f*v + 0.00544f) /
                (0.2f*v*v + 0.29f*v + 0.0816f) - 1f/15f;
            float scale = 1f / Curve(5.3f);
            return Curve(x*scale) * scale;
        }

        [UnityTest]
        public IEnumerator NeutralShoulderHdrBloomAndExposure()
        {
            var hdr = Bake(true, 1);
            bool gamma = QualitySettings.activeColorSpace == ColorSpace.Gamma;
            var pp = Mat("Hidden/Universal Render Pipeline/UberPost");
            pp.EnableKeyword("_TONEMAP_NEUTRAL");
            pp.SetVector("_InternalLut_Params", new Vector4(0,0,0,1));
            var output = Target(32,16);
            var white = Pattern(32,16, i => Color.white * (gamma ? 1.055f*Mathf.Pow(5.3f,1/2.4f)-0.055f : 5.3f));
            Graphics.Blit(white, output, pp, 0);

            float threshold = Mathf.GammaToLinearSpace(4f);
            var bloom = Mat("Hidden/Universal Render Pipeline/Bloom");
            bloom.SetVector("_Bloom_Params", new Vector4(threshold, threshold * 0.5f, 12f, 0.95f));
            var bright = Pattern(32,16, i => Color.white * (i%32 < 16 ? 12f : 64f));
            var filtered = Target(32,16);
            Graphics.Blit(bright, filtered, bloom, 0);
            yield return null;

            var pixels = Read(output);
            Check("Neutral white", 32,16,i => Mathf.Abs(pixels[i].r-1), 0.001f,0.001f);
            var pre = Read(filtered);
            float knee = threshold * 0.5f;
            float soft = Mathf.Clamp(12-threshold+knee, 0, 2*knee);
            float contribution = Mathf.Max(12-threshold, soft*soft/(4*knee+0.0001f));
            Check("Bloom clamp and knee", 32,16,i => Mathf.Abs((gamma ? pre[i].r*pre[i].r : pre[i].r)-contribution),0.005f,0.01f);

            var strip = Read(hdr);
            Check("HDR neutral strip", 1024,32,i =>
            {
                float t = (i%32)/31f;
                float x = Mathf.Max(0, (Mathf.Pow(10,(t-0.386036f)/0.244161f)-0.047996f)/5.555556f);
                return Mathf.Abs(strip[i].r-Neutral(x))*255;
            },0.1f,0.2f);

            pp.EnableKeyword("_BLOOM_LQ");
            pp.SetTexture("_Bloom_Texture",filtered);
            pp.SetVector("_Bloom_Params",new Vector4(40,0.95f,threshold,1));
            pp.SetVector("_Bloom_Tint",Vector4.one);
            float exposure = Mathf.Pow(2,-1.8f);
            pp.SetVector("_InternalLut_Params",new Vector4(0,0,0,exposure));
            Graphics.Blit(Texture2D.blackTexture, output, pp, 0);
            yield return null;
            var final = Read(output);
            float expected = Mathf.Clamp01(Neutral(contribution*40*exposure));
            if (gamma) expected = Mathf.LinearToGammaSpace(expected);
            Check("Exposed bloom",32,16,i => Mathf.Abs(final[i].r-expected)*255,0.3f,0.5f);
        }

        [UnityTest]
        public IEnumerator BakedFloorWithInterleavedOcclusionMatchesForward()
        {
            const int n = 96;
            var oldMaps = LightmapSettings.lightmaps;
            try
            {
                var baked = Pattern(8, 8, i => new Color(0.8f,0.72f,0.64f,1));
                LightmapSettings.lightmaps = new[] { new LightmapData { lightmapColor = baked } };
                var mat = Mat("Universal Render Pipeline/Lit");
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Smoothness",0);
                mat.SetTexture("_BumpMap", Pattern(8,8,i => new Color(0.65f,0.5f,1,1)));
                mat.EnableKeyword("_NORMALMAP");
                var floor = Quad(mat, 11);
                floor.lightmapIndex = 0;
                floor.lightmapScaleOffset = new Vector4(1,1,0,0);
                Color[] reference = null;
                foreach (var mode in new[] { RenderingMode.Forward, RenderingMode.Deferred })
                {
                    var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
                    data.renderingMode = mode;
                    var ao = Own(ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>());
                    ao.settings.AOMethod = ScreenSpaceAmbientOcclusionSettings.AOMethodOptions.InterleavedGradient;
                    ao.settings.Samples = ScreenSpaceAmbientOcclusionSettings.AOSampleOption.Low;
                    ao.settings.BlurQuality = ScreenSpaceAmbientOcclusionSettings.BlurQualityOptions.High;
                    ao.settings.Source = ScreenSpaceAmbientOcclusionSettings.DepthSource.DepthNormals;
                    ao.settings.Radius = 0.2f;
                    ao.settings.Intensity = 1;
                    ao.settings.DirectLightingStrength = 0.887f;
                    data.rendererFeatures.Add(ao);
                    var cam = SetCamera(data, n, out var asset);
                    cam.Render();
                    yield return null;
                    var pixels = Read(cam.targetTexture);
                    Debug.Log($"Sunlit {mode} {pixels[n*n/2+n/2]}");
                    Assert.Greater(pixels[n*n/2+n/2].r,0.5f);
                    Assert.IsNotNull(ao.ssaoPass.CurrentAOTexture);
                    if (reference == null) reference = pixels;
                    else
                    {
                        Check("Baked floor", n,n,i => Rgb(pixels[i], reference[i]),2,5);
                        mat.DisableKeyword("_NORMALMAP");
                        cam.Render();
                        yield return null;
                        var visibility = Read(ao.ssaoPass.CurrentAOTexture);
                        Check("Flat surface visibility",n,n,i => Mathf.Abs(1-visibility[i].r)*255,2,5);
                        floor.transform.rotation = Quaternion.Euler(30,0,0);
                        cam.Render();
                        yield return null;
                        var sloped = Read(ao.ssaoPass.CurrentAOTexture);
                        Check("Sloped surface visibility",n,n,i => Mathf.Abs(1-sloped[i].r)*255,2,5);
                    }
                }
            }
            finally { LightmapSettings.lightmaps = oldMaps; }
        }

        [UnityTest]
        public IEnumerator OcclusionBlurPreservesNormalEdgesAndResolvesVisibilityOnce()
        {
            const int n = 32;
            var ao = Mat("Hidden/Universal Render Pipeline/ScreenSpaceAmbientOcclusion");
            ao.SetVector("_SSAOTexelSize", new Vector4(1f/n,1f/n,n,n));
            var edge = Pattern(n,n,i => i%n<n/2 ? new Color(0,0,0.5f,0.5f) : new Color(0.5f,1,0.5f,0.5f));
            edge.filterMode = FilterMode.Bilinear;
            edge.wrapMode = TextureWrapMode.Clamp;
            var a = Target(n,n);
            var b = Target(n,n);
            var output = Target(n,n);
            a.wrapMode = b.wrapMode = TextureWrapMode.Clamp;
            a.filterMode = b.filterMode = FilterMode.Bilinear;
            Graphics.Blit(edge,a,ao,1);
            Graphics.Blit(a,b,ao,2);
            Graphics.Blit(b,output,ao,3);
            yield return null;
            var high = Read(output);
            Check("Bilateral normal edge", n,n,i => Mathf.Abs(high[i].r-(i%n<n/2 ? 1f : 0.5f))*255,0.2f,0.5f);

            var uniform = Pattern(n,n,i => Color.white*0.2f);
            Graphics.Blit(uniform,a,ao,4);
            Graphics.Blit(a,b,ao,5);
            Graphics.Blit(uniform,output,ao,6);
            yield return null;
            var medium = Read(b);
            var low = Read(output);
            Check("Gaussian visibility",n,n,i => Mathf.Abs(medium[i].r-0.8f)*255,0.2f,0.5f);
            Check("Kawase visibility",n,n,i => Mathf.Abs(low[i].r-0.8f)*255,0.2f,0.5f);
        }

        [UnityTest]
        public IEnumerator PunctualShadowFootprintAndAttenuationInBothPaths()
        {
            const int n = 96;
            var mat = Mat("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0);
            var wall = Quad(mat, 4);
            wall.shadowCastingMode = ShadowCastingMode.Off;
            var blocker = Own(GameObject.CreatePrimitive(PrimitiveType.Cube));
            blocker.transform.position = new Vector3(-0.5f,0,2.5f);
            blocker.transform.localScale = new Vector3(0.5f,1f,0.2f);
            var caster = blocker.GetComponent<Renderer>();
            caster.sharedMaterial = mat;
            caster.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            var lamp = Own(new GameObject("Wall light")).AddComponent<Light>();
            lamp.transform.position = new Vector3(-1,0,1);
            lamp.intensity = 6;
            lamp.color = new Color(0.2f,0.85f,1);
            lamp.spotAngle = 115;
            lamp.innerSpotAngle = 75;
            lamp.shadows = LightShadows.Soft;
            var settings = lamp.GetUniversalAdditionalLightData();
            settings.usePipelineSettings = false;
            settings.softShadowQuality = SoftShadowQuality.Medium;

            var sun = Own(new GameObject("Directional control")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.enabled = false;
            foreach (var mode in new[] { RenderingMode.Forward, RenderingMode.Deferred })
            {
                var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
                data.renderingMode = mode;
                var cam = SetCamera(data, n, out var asset);
                asset.shadowDistance = 64;
                asset.additionalLightsShadowmapResolution = 2048;
                typeof(UniversalRenderPipelineAsset).GetField("m_AdditionalLightShadowsSupported",
                    BindingFlags.Instance | BindingFlags.NonPublic).SetValue(asset,true);

                lamp.enabled = true;
                foreach (var type in new[] { LightType.Spot, LightType.Point })
                {
                    lamp.type = type;
                    lamp.range = 24;
                    lamp.shadowBias = lamp.shadowNormalBias = 1;
                    cam.Render();
                    yield return null;
                    var a = Read(cam.targetTexture);
                    var bias = Shader.GetGlobalVector("_ShadowBias");
                    // At twice the range each shadow texel spans twice the world
                    // distance. Halving bias preserves the same caster footprint.
                    lamp.range = 48;
                    lamp.shadowBias = lamp.shadowNormalBias = 0.5f;
                    cam.Render();
                    yield return null;
                    var b = Read(cam.targetTexture);
                    var otherBias = Shader.GetGlobalVector("_ShadowBias");
                    int center = n*n/2 + n/2;
                    Debug.Log($"{mode} {type} bias {bias.x}, {otherBias.x}, center {a[center]}, lit {a[center-32]}");
                    Check($"{mode} {type} wall",n,n,i => Rgb(a[i],b[i]),0.5f,1.5f);
                    Assert.Greater(a[center-32].b,0.1f);
                    Assert.Less(a[center].b,0.25f*a[center-32].b);
                    Assert.Less(bias.x,0);
                    Assert.AreEqual(bias.x,otherBias.x,0.0001f);
                    if (type == LightType.Point) Assert.AreEqual(0,bias.y);
                }

                lamp.enabled = false;
                sun.enabled = true;
                asset.shadowDepthBias = 1;
                asset.shadowNormalBias = 2;
                asset.shadowCascadeCount = 1;
                float lowBias = 0;
                foreach (var quality in new[] { SoftShadowQuality.Low, SoftShadowQuality.High })
                {
                    typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality",
                        BindingFlags.Instance | BindingFlags.NonPublic).SetValue(asset,quality);
                    var probe = new CameraProbe();
                    asset.GetRenderer(0).EnqueuePass(probe);
                    cam.Render();
                    yield return null;
                    float radius = quality == SoftShadowQuality.Low ? 1.5f : 3.5f;
                    Assert.AreEqual(-radius*2/256, probe.frameBias.x, 0.00001f);
                    Assert.AreEqual(-radius*4/256, probe.frameBias.y, 0.00001f);
                    Assert.AreEqual(probe.frameBias,probe.legacyBias);
                    float casterBias = Shader.GetGlobalVector("_ShadowBias").x;
                    Assert.Less(casterBias,0);
                    if (quality == SoftShadowQuality.Low) lowBias = casterBias;
                    else Assert.AreEqual(3.5f/1.5f, casterBias/lowBias, 0.0001f);
                }
                sun.enabled = false;
            }
        }

        [UnityTest]
        public IEnumerator LdrDarkRampWithLinearGrading()
        {
            const float gain = 0.18f;
            var lut = Bake(false, gain);
            var pp = Mat("Hidden/Universal Render Pipeline/UberPost");
            pp.SetTexture("_InternalLut", lut);
            pp.SetVector("_InternalLut_Params", new Vector4(1f/1024, 1f/32, 31, 1));
            bool gamma = QualitySettings.activeColorSpace == ColorSpace.Gamma;
            float Ramp(int i) => (i%128)/512f;
            var input = Pattern(128,16,i => Color.white*(gamma ? Ramp(i) : Mathf.GammaToLinearSpace(Ramp(i))));
            var target = Target(128,16);
            Graphics.Blit(input, target, pp, 0);
            yield return null;
            var actual = Read(target);
            if (gamma)
            {
                // In gamma projects the UNorm strip retains its linear coordinates.
                var strip = Read(lut);
                Check("Gamma strip",1024,32,i => Mathf.Abs(strip[i].r - (i%32)/31f*gain)*255,0.35f,0.55f);
            }
            else
            {
                float peak = 0;
                Check("Linear dark ramp",128,16,i =>
                {
                    // The grading transform is linear but its two bracketing
                    // samples are independently quantized to UNorm8.
                    float x = Mathf.GammaToLinearSpace(Ramp(i))*31;
                    float Knot(float j) => Mathf.Round(j*gain/31*255)/255;
                    float expected = Mathf.LinearToGammaSpace(Mathf.Lerp(Knot(Mathf.Floor(x)),
                        Knot(Mathf.Ceil(x)), x-Mathf.Floor(x)));
                    float error = 255*Mathf.Abs(Mathf.LinearToGammaSpace(actual[i].r)-expected);
                    peak = Mathf.Max(peak,error);
                    return error;
                },0.5f,1f);
                Assert.LessOrEqual(peak,1f);
            }
        }

        [UnityTest]
        public IEnumerator NormalLitSpriteUsesBlendableHdrAndMaskedLight()
        {
            const int n = 96;
            var data = Own(ScriptableObject.CreateInstance<Renderer2DData>());
            data.lightBlendStyles[0] = new Light2DBlendStyle { blendMode = Light2DBlendStyle.BlendMode.Multiply };
            data.lightBlendStyles[1] = new Light2DBlendStyle
            {
                blendMode = Light2DBlendStyle.BlendMode.Additive,
                maskTextureChannel = Light2DBlendStyle.TextureChannel.R
            };
            var cam = SetCamera(data, n, out var asset);
            cam.transform.position = Vector3.back * 10;
            cam.orthographic = true;
            cam.orthographicSize = 2;
            var sr = Own(new GameObject("Receiver")).AddComponent<SpriteRenderer>();
            sr.transform.localScale = Vector3.one * 6;
            sr.sprite = Own(Sprite.Create(Pattern(8,8,i => Color.white),new Rect(0,0,8,8),new Vector2(0.5f,0.5f),8));
            var mat = Mat("Universal Render Pipeline/2D/Sprite-Lit-Default");
            mat.SetTexture("_NormalMap", Pattern(8,8,i => new Color(0.5f,0.5f,1,1)));
            mat.SetTexture("_MaskTex", Pattern(8,8,i => new Color(0.5f,0,0,1)));
            sr.sharedMaterial = mat;
            var fill = Own(new GameObject("Fill")).AddComponent<Light2D>();
            fill.lightType = Light2D.LightType.Global;
            fill.color = new Color(0.23f,0.31f,0.47f,1);
            fill.intensity = 1;
            var spot = Own(new GameObject("Normal light")).AddComponent<Light2D>();
            spot.lightType = Light2D.LightType.Point;
            spot.blendStyleIndex = 1;
            spot.falloffIntensity = 0.5f;
            spot.color = new Color(0.625f,0.375f,0.75f,1);
            spot.intensity = 1;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(Light2D).GetField("m_NormalMapQuality",flags).SetValue(spot,Light2D.NormalMapQuality.Accurate);
            typeof(Light2D).GetField("m_PointLightOuterRadius",flags).SetValue(spot,8f);
            typeof(Light2D).GetField("m_PointLightInnerRadius",flags).SetValue(spot,7f);
            cam.Render();
            yield return null;

            var image = Read(cam.targetTexture);
            var lights = Shader.GetGlobalTexture("_ShapeLightTexture1") as RenderTexture;
            var normals = Shader.GetGlobalTexture("_NormalMap") as RenderTexture;
            Assert.IsNotNull(lights);
            Assert.IsNotNull(normals);
            Debug.Log($"Point sprite {image[n*n/2+n/2]}, edge {image[0]}, formats {lights.graphicsFormat}, {normals.graphicsFormat}");
            Check("Normal-lit sprite",n,n,i =>
            {
                float x = (i%n+0.5f)*4/n-2;
                float y = (i/n+0.5f)*4/n-2;
                float d = spot.normalMapDistance;
                float cosine = d/Mathf.Sqrt(x*x+y*y+d*d);
                return Rgb(image[i],fill.color + spot.color*(0.5f*cosine));
            },2f,3f);
            // Isolate signed composition drift from the platform's rounding
            // when accumulating the light buffers. Both sources are bilinear.
            var baseLight = Read(Shader.GetGlobalTexture("_ShapeLightTexture0") as RenderTexture);
            var rim = Read(lights);
            var bias = Vector3.zero;
            int w = lights.width, h = lights.height;
            Color Sample(Color[] pixels, int i)
            {
                float u = Mathf.Clamp((i%n+0.5f)*w/n - 0.5f,0,w-1);
                float v = Mathf.Clamp((i/n+0.5f)*h/n - 0.5f,0,h-1);
                int x = (int)u, y = (int)v, x1 = Math.Min(x+1,w-1), y1 = Math.Min(y+1,h-1);
                return Color.Lerp(Color.Lerp(pixels[y*w+x],pixels[y*w+x1],u-x),
                    Color.Lerp(pixels[y1*w+x],pixels[y1*w+x1],u-x),v-y);
            }
            Check("Masked light composition",n,n,i =>
            {
                var expected = Sample(baseLight,i) + Sample(rim,i)*0.5f;
                var diff = image[i] - expected;
                bias += new Vector3(diff.r,diff.g,diff.b);
                return Rgb(image[i],expected);
            },0.5f,3f);
            bias *= 255f/(n*n);
            Debug.Log($"Sprite signed RGB {bias}");
            Assert.LessOrEqual(Mathf.Abs(bias.x),0.5f);
            Assert.LessOrEqual(Mathf.Abs(bias.y),0.5f);
            Assert.LessOrEqual(Mathf.Abs(bias.z),0.5f);
            const GraphicsFormat packed = GraphicsFormat.B10G11R11_UFloatPack32;
            if (SystemInfo.IsFormatSupported(packed, GraphicsFormatUsage.Render) &&
                SystemInfo.IsFormatSupported(packed, GraphicsFormatUsage.Blend))
            {
                // Check the global light's actual stored values against an
                // independent GPU clear, including platform-specific rounding.
                var baseline = Own(new RenderTexture(new RenderTextureDescriptor(
                    lights.width, lights.height, packed, 0)));
                baseline.Create();
                var previous = RenderTexture.active;
                try
                {
                    RenderTexture.active = baseline;
                    GL.Clear(false, true, fill.color);
                }
                finally { RenderTexture.active = previous; }
                var actual = Read(Shader.GetGlobalTexture("_ShapeLightTexture0") as RenderTexture);
                var expected = Read(baseline);
                Check("Packed global light",lights.width,lights.height,i => Rgb(expected[i],actual[i]),0.05f,0.1f);
                Assert.AreEqual(packed, lights.graphicsFormat);
                Assert.AreEqual(packed, normals.graphicsFormat);
            }

            // Unity 6000.0.71f1, both backends. Transparent black decodes
            // to (-1,-1,0), with a lit corner of (.525,.488,.828). Also
            // check the shorter unit diagonal with the same direction.
            foreach (float component in new[] { 1f, 1f / Mathf.Sqrt(2) })
            {
                float encoded = (1 - component) * .5f;
                var sample = component == 1 ? Color.clear : new Color(encoded, encoded, 1, 1);
                mat.SetTexture("_NormalMap", Pattern(8,8,i => sample));
                cam.Render();
                yield return null;
                var tilted = Read(cam.targetTexture);
                Check("Grazing normal component " + component,n,n,i =>
                {
                    float x = (i%n+0.5f)*4/n-2;
                    float y = (i/n+0.5f)*4/n-2;
                    float d = spot.normalMapDistance;
                    float cosine = Mathf.Clamp01(component*(x+y)/Mathf.Sqrt(x*x+y*y+d*d));
                    return Rgb(tilted[i],fill.color + spot.color*(0.5f*cosine));
                },2f,3f);
            }
        }
    }
}
