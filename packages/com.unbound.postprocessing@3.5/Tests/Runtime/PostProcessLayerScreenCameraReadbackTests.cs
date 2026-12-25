using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.PostProcessing.Tests
{
    [TestFixture]
    public sealed class PostProcessLayerScreenCameraReadbackTests
    {
        private readonly List<Object> m_Owned = new List<Object>();
        private RenderPipelineAsset m_OldDefaultPipeline;
        private RenderPipelineAsset m_OldQualityPipeline;
        private bool m_OldFog;

        [SetUp]
        public void SetUp()
        {
            m_OldDefaultPipeline = GraphicsSettings.defaultRenderPipeline;
            m_OldQualityPipeline = QualitySettings.renderPipeline;
            m_OldFog = RenderSettings.fog;

            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            RenderSettings.fog = false;
        }

        [TearDown]
        public void TearDown()
        {
            GraphicsSettings.defaultRenderPipeline = m_OldDefaultPipeline;
            QualitySettings.renderPipeline = m_OldQualityPipeline;
            RenderSettings.fog = m_OldFog;

            for (int i = m_Owned.Count - 1; i >= 0; i--)
            {
                if (m_Owned[i] != null)
                    Object.DestroyImmediate(m_Owned[i]);
            }
            m_Owned.Clear();
        }

        private T Own<T>(T obj) where T : Object
        {
            if (obj != null)
                m_Owned.Add(obj);
            return obj;
        }

        private PostProcessResources CreateResources()
        {
            var res = Own(ScriptableObject.CreateInstance<PostProcessResources>());
            res.shaders = new PostProcessResources.Shaders
            {
                copy = Shader.Find("Hidden/PostProcessing/Copy"),
                copyStd = Shader.Find("Hidden/PostProcessing/CopyStd"),
                copyStdFromDoubleWide = Shader.Find("Hidden/PostProcessing/CopyStdFromDoubleWide"),
                copyStdFromTexArray = Shader.Find("Hidden/PostProcessing/CopyStdFromTexArray"),
                finalPass = Shader.Find("Hidden/PostProcessing/FinalPass"),
                uber = Shader.Find("Hidden/PostProcessing/Uber"),
                deferredFog = Shader.Find("Hidden/PostProcessing/DeferredFog"),
                bloom = Shader.Find("Hidden/PostProcessing/Bloom"),
            };
            res.blueNoise64 = new[] { RuntimeUtilities.blackTexture };
            res.blueNoise256 = new[] { RuntimeUtilities.blackTexture };
            Assert.IsNotNull(res.shaders.copyStd, "Hidden/PostProcessing/CopyStd shader must exist.");
            Assert.IsNotNull(res.shaders.finalPass, "Hidden/PostProcessing/FinalPass shader must exist.");
            return res;
        }

        private GameObject CreateColoredQuad(string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = Own(GameObject.CreatePrimitive(PrimitiveType.Quad));
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            var shader = Shader.Find("Unlit/Color");
            Assert.IsNotNull(shader, "Unlit/Color shader must exist.");
            var mat = Own(new Material(shader));
            mat.color = color;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private Camera CreateScreenCameraWithPostProcess(bool stopNaN, PostProcessLayer.Antialiasing aaMode)
        {
            var camGo = Own(new GameObject("ScreenCamera"));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.transform.rotation = Quaternion.identity;

            var cam = camGo.AddComponent<Camera>();
            cam.targetTexture = null;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.15f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.allowHDR = false;
            cam.allowMSAA = false;

            var layer = camGo.AddComponent<PostProcessLayer>();
            layer.Init(CreateResources());
            layer.volumeTrigger = camGo.transform;
            layer.volumeLayer = 0;
            layer.antialiasingMode = aaMode;
            layer.stopNaNPropagation = stopNaN;
            layer.finalBlitToCameraTarget = false;
            return cam;
        }

        private Texture2D CaptureScreen()
        {
            int w = Screen.width;
            int h = Screen.height;
            Assert.Greater(w, 0, "Expected non-zero screen width (run with --graphics).");
            Assert.Greater(h, 0, "Expected non-zero screen height (run with --graphics).");
            var tex = Own(new Texture2D(w, h, TextureFormat.RGBA32, false));
            var prev = RenderTexture.active;
            RenderTexture.active = null;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        private static Color SamplePatchAverage(Texture2D tex, float normX, float normY)
        {
            int cx = Mathf.Clamp(Mathf.RoundToInt(normX * (tex.width - 1)), 2, tex.width - 3);
            int cy = Mathf.Clamp(Mathf.RoundToInt(normY * (tex.height - 1)), 2, tex.height - 3);
            Color sum = Color.clear;
            int count = 0;
            for (int dy = -2; dy <= 2; dy++)
            {
                for (int dx = -2; dx <= 2; dx++)
                {
                    sum += tex.GetPixel(cx + dx, cy + dy);
                    count++;
                }
            }
            return sum / count;
        }

        [UnityTest]
        public IEnumerator ScreenCamera_FxaaAndStopNaN_PreservesSceneColorsAndOrientation()
        {
            CreateColoredQuad("TopRedQuad", new Vector3(0f, 2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(1f, 0f, 0f, 1f));
            CreateColoredQuad("BottomGreenQuad", new Vector3(0f, -2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(0f, 1f, 0f, 1f));
            CreateScreenCameraWithPostProcess(stopNaN: true, aaMode: PostProcessLayer.Antialiasing.FastApproximateAntialiasing);

            yield return null;
            yield return new WaitForEndOfFrame();

            var shot = CaptureScreen();
            // Texture2D y=0 is bottom, y=height-1 is top
            Color topSample = SamplePatchAverage(shot, 0.5f, 0.75f);
            Color bottomSample = SamplePatchAverage(shot, 0.5f, 0.25f);

            Assert.Greater(topSample.r, 0.85f, $"Top screen region should preserve red scene pixels (not 50% grey); got {topSample}");
            Assert.Less(topSample.g, 0.15f, $"Top screen region should not be grey or flipped green; got {topSample}");
            Assert.Less(topSample.b, 0.15f, $"Top screen region blue channel should remain low; got {topSample}");

            Assert.Greater(bottomSample.g, 0.85f, $"Bottom screen region should preserve green scene pixels (not 50% grey); got {bottomSample}");
            Assert.Less(bottomSample.r, 0.15f, $"Bottom screen region should not be grey or flipped red; got {bottomSample}");
            Assert.Less(bottomSample.b, 0.15f, $"Bottom screen region blue channel should remain low; got {bottomSample}");
        }

        [UnityTest]
        public IEnumerator ScreenCamera_FxaaWithoutStopNaN_PreservesSceneColorsAndOrientation()
        {
            CreateColoredQuad("TopBlueQuad", new Vector3(0f, 2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(0f, 0f, 1f, 1f));
            CreateColoredQuad("BottomYellowQuad", new Vector3(0f, -2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(1f, 1f, 0f, 1f));
            CreateScreenCameraWithPostProcess(stopNaN: false, aaMode: PostProcessLayer.Antialiasing.FastApproximateAntialiasing);

            yield return null;
            yield return new WaitForEndOfFrame();

            var shot = CaptureScreen();
            Color topSample = SamplePatchAverage(shot, 0.5f, 0.75f);
            Color bottomSample = SamplePatchAverage(shot, 0.5f, 0.25f);

            Assert.Greater(topSample.b, 0.85f, $"Top screen region should preserve blue scene pixels (pass 0); got {topSample}");
            Assert.Less(topSample.r, 0.15f, $"Top screen region red should stay low; got {topSample}");
            Assert.Less(topSample.g, 0.15f, $"Top screen region green should stay low; got {topSample}");

            Assert.Greater(bottomSample.r, 0.85f, $"Bottom screen region should preserve yellow R (pass 0); got {bottomSample}");
            Assert.Greater(bottomSample.g, 0.85f, $"Bottom screen region should preserve yellow G (pass 0); got {bottomSample}");
            Assert.Less(bottomSample.b, 0.15f, $"Bottom screen region yellow B should stay low; got {bottomSample}");
        }

        [UnityTest]
        public IEnumerator CopyStdShader_HasTwoPasses_Pass1SanitizesNaNAndPreservesValidColors()
        {
            yield return null;

            var copyMat = RuntimeUtilities.copyStdMaterial;
            Assert.IsNotNull(copyMat, "RuntimeUtilities.copyStdMaterial must resolve Hidden/PostProcessing/CopyStd.");
            Assert.GreaterOrEqual(copyMat.passCount, 2, "Hidden/PostProcessing/CopyStd must expose pass 0 (copy) and pass 1 (NaN kill).");

            var srcTex = Own(new Texture2D(4, 4, TextureFormat.RGBAFloat, false, true));
            var pixels = new Color[16];
            for (int i = 0; i < 16; i++)
                pixels[i] = (i % 2 == 0) ? new Color(float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.NaN) : new Color(0.25f, 0.75f, 0.5f, 1f);
            srcTex.SetPixels(pixels);
            srcTex.Apply(false, false);

            var dstRt = Own(new RenderTexture(4, 4, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            dstRt.filterMode = FilterMode.Point;
            dstRt.Create();
            srcTex.filterMode = FilterMode.Point;

            var cmd = new CommandBuffer { name = "CopyStdNaNTest" };
            cmd.BuiltinBlit(srcTex, dstRt, copyMat, 1);
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Release();

            var readTex = Own(new Texture2D(4, 4, TextureFormat.RGBAFloat, false, true));
            var prev = RenderTexture.active;
            RenderTexture.active = dstRt;
            readTex.ReadPixels(new Rect(0, 0, 4, 4), 0, 0);
            readTex.Apply();
            RenderTexture.active = prev;

            var outPixels = readTex.GetPixels();
            int validCount = 0;
            int killedCount = 0;
            for (int i = 0; i < outPixels.Length; i++)
            {
                Color c = outPixels[i];
                Assert.IsFalse(float.IsNaN(c.r) || float.IsInfinity(c.r), $"Pixel {i} R remained NaN/Inf: {c}");
                Assert.IsFalse(float.IsNaN(c.g) || float.IsInfinity(c.g), $"Pixel {i} G remained NaN/Inf: {c}");
                Assert.IsFalse(float.IsNaN(c.b) || float.IsInfinity(c.b), $"Pixel {i} B remained NaN/Inf: {c}");
                Assert.IsFalse(float.IsNaN(c.a) || float.IsInfinity(c.a), $"Pixel {i} A remained NaN/Inf: {c}");

                if (c.r < 0.05f && c.g < 0.05f && c.b < 0.05f)
                    killedCount++;
                else if (Mathf.Abs(c.r - 0.25f) < 0.05f && Mathf.Abs(c.g - 0.75f) < 0.05f && Mathf.Abs(c.b - 0.5f) < 0.05f)
                    validCount++;
            }

            Assert.Greater(killedCount, 0, "Expected NaN/Inf pixels to be sanitized to black by CopyStd pass 1.");
            Assert.Greater(validCount, 0, "Expected finite pixels to be preserved by CopyStd pass 1.");
        }

        [UnityTest]
        public IEnumerator ScreenCamera_FinalBlitToCameraTarget_PreservesSceneColorsAndOrientation()
        {
            CreateColoredQuad("TopMagentaQuad", new Vector3(0f, 2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(1f, 0f, 1f, 1f));
            CreateColoredQuad("BottomCyanQuad", new Vector3(0f, -2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(0f, 1f, 1f, 1f));
            var cam = CreateScreenCameraWithPostProcess(stopNaN: true, aaMode: PostProcessLayer.Antialiasing.FastApproximateAntialiasing);
            cam.GetComponent<PostProcessLayer>().finalBlitToCameraTarget = true;

            yield return null;
            yield return new WaitForEndOfFrame();

            var shot = CaptureScreen();
            Color topSample = SamplePatchAverage(shot, 0.5f, 0.75f);
            Color bottomSample = SamplePatchAverage(shot, 0.5f, 0.25f);

            Assert.Greater(topSample.r, 0.85f, $"Top screen region should preserve magenta R; got {topSample}");
            Assert.Less(topSample.g, 0.15f, $"Top screen region should keep magenta G low; got {topSample}");
            Assert.Greater(topSample.b, 0.85f, $"Top screen region should preserve magenta B; got {topSample}");

            Assert.Less(bottomSample.r, 0.15f, $"Bottom screen region should keep cyan R low; got {bottomSample}");
            Assert.Greater(bottomSample.g, 0.85f, $"Bottom screen region should preserve cyan G; got {bottomSample}");
            Assert.Greater(bottomSample.b, 0.85f, $"Bottom screen region should preserve cyan B; got {bottomSample}");
        }

        [UnityTest]
        public IEnumerator OffscreenRenderTextureCamera_FxaaAndStopNaN_PreservesSceneColorsAndOrientation()
        {
            CreateColoredQuad("TopRedRtQuad", new Vector3(0f, 2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(1f, 0f, 0f, 1f));
            CreateColoredQuad("BottomGreenRtQuad", new Vector3(0f, -2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(0f, 1f, 0f, 1f));
            var rt = Own(new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32));
            rt.Create();

            var cam = CreateScreenCameraWithPostProcess(stopNaN: true, aaMode: PostProcessLayer.Antialiasing.FastApproximateAntialiasing);
            cam.targetTexture = rt;

            yield return null;
            yield return new WaitForEndOfFrame();

            var readTex = Own(new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false));
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            readTex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            readTex.Apply();
            RenderTexture.active = prev;

            Color topSample = SamplePatchAverage(readTex, 0.5f, 0.75f);
            Color bottomSample = SamplePatchAverage(readTex, 0.5f, 0.25f);

            Assert.Greater(topSample.r, 0.85f, $"Top RT region should preserve red; got {topSample}");
            Assert.Less(topSample.g, 0.15f, $"Top RT region should not be grey or flipped; got {topSample}");
            Assert.Greater(bottomSample.g, 0.85f, $"Bottom RT region should preserve green; got {bottomSample}");
            Assert.Less(bottomSample.r, 0.15f, $"Bottom RT region should not be grey or flipped; got {bottomSample}");
        }

        [UnityTest]
        public IEnumerator ScreenCamera_RenderOpaqueOnlyBeforeTransparent_PreservesSceneColorsAndOrientation()
        {
            CreateColoredQuad("TopRedOpaqueQuad", new Vector3(0f, 2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(1f, 0f, 0f, 1f));
            CreateColoredQuad("BottomBlueOpaqueQuad", new Vector3(0f, -2.5f, 0f), new Vector3(24f, 4.8f, 1f), new Color(0f, 0f, 1f, 1f));

            var profile = Own(ScriptableObject.CreateInstance<PostProcessProfile>());
            var effect = profile.AddSettings<PassThroughBeforeTransparent>();
            effect.enabled.Override(true);

            var volGo = Own(new GameObject("GlobalVolume"));
            volGo.layer = 0;
            var vol = volGo.AddComponent<PostProcessVolume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            var cam = CreateScreenCameraWithPostProcess(stopNaN: false, aaMode: PostProcessLayer.Antialiasing.None);
            var layer = cam.GetComponent<PostProcessLayer>();
            layer.volumeLayer = ~0;

            yield return null;
            yield return new WaitForEndOfFrame();

            var shot = CaptureScreen();
            Color topSample = SamplePatchAverage(shot, 0.5f, 0.75f);
            Color bottomSample = SamplePatchAverage(shot, 0.5f, 0.25f);

            Assert.Greater(topSample.r, 0.85f, $"Top screen region after BeforeTransparent should preserve red (not 50% grey); got {topSample}");
            Assert.Less(topSample.b, 0.15f, $"Top screen region should not be grey or flipped; got {topSample}");
            Assert.Greater(bottomSample.b, 0.85f, $"Bottom screen region after BeforeTransparent should preserve blue (not 50% grey); got {bottomSample}");
            Assert.Less(bottomSample.r, 0.15f, $"Bottom screen region should not be grey or flipped; got {bottomSample}");
        }

        [System.Serializable]
        [PostProcess(typeof(PassThroughBeforeTransparentRenderer), PostProcessEvent.BeforeTransparent, "Tests/PassThroughBeforeTransparent")]
        public sealed class PassThroughBeforeTransparent : PostProcessEffectSettings
        {
        }

        public sealed class PassThroughBeforeTransparentRenderer : PostProcessEffectRenderer<PassThroughBeforeTransparent>
        {
            public override void Render(PostProcessRenderContext context)
            {
                context.command.BlitFullscreenTriangle(context.source, context.destination);
            }
        }
    }
}
