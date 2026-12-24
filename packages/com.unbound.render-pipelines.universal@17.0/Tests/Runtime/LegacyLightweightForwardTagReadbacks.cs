using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace UnityEngine.Rendering.Universal.Tests
{
    [TestFixture]
    public sealed class LegacyLightweightForwardTagReadbacks
    {
        private const int TargetSize = 128;

        private static readonly Color ClearColor = new Color(0.05f, 0.05f, 0.15f, 1f);
        private static readonly Color LwfTransparentQuadColor = new Color(0f, 1f, 0f, 1f);
        private static readonly Color LwfOpaqueQuadColor = new Color(0f, 1f, 1f, 1f);
        private static readonly Color UniversalTransparentControlColor = new Color(1f, 0f, 0f, 1f);
        private static readonly Color UniversalOpaqueControlColor = new Color(1f, 1f, 0f, 1f);

        private readonly List<Object> m_Owned = new List<Object>();
        private RenderPipelineAsset m_OldPipeline;
        private RenderPipelineAsset m_OldQuality;
        private Color m_OldAmbient;
        private AmbientMode m_OldAmbientMode;
        private bool m_OldFog;

        [SetUp]
        public void SetUp()
        {
            m_OldPipeline = GraphicsSettings.defaultRenderPipeline;
            m_OldQuality = QualitySettings.renderPipeline;
            m_OldAmbient = RenderSettings.ambientLight;
            m_OldAmbientMode = RenderSettings.ambientMode;
            m_OldFog = RenderSettings.fog;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
        }

        [TearDown]
        public void TearDown()
        {
            GraphicsSettings.defaultRenderPipeline = m_OldPipeline;
            QualitySettings.renderPipeline = m_OldQuality;
            RenderSettings.ambientMode = m_OldAmbientMode;
            RenderSettings.ambientLight = m_OldAmbient;
            RenderSettings.fog = m_OldFog;
            for (int i = m_Owned.Count - 1; i >= 0; --i)
            {
                if (m_Owned[i] != null)
                    Object.DestroyImmediate(m_Owned[i]);
            }
            m_Owned.Clear();
        }

        private T Own<T>(T obj) where T : Object
        {
            m_Owned.Add(obj);
            return obj;
        }

        private Material CreateMaterial(string shaderName, Color baseColor)
        {
            var shader = Shader.Find(shaderName);
            Assert.IsNotNull(shader, $"Expected shader '{shaderName}' to be found.");
            var mat = Own(new Material(shader));
            mat.SetColor("_BaseColor", baseColor);
            return mat;
        }

        private RenderTexture CreateTarget(int width, int height)
        {
            var rt = Own(new RenderTexture(width, height, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            rt.Create();
            return rt;
        }

        private Color[] ReadPixels(RenderTexture rt)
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
            finally
            {
                RenderTexture.active = previous;
            }
        }

        private Renderer CreateQuadrantQuad(string name, Material mat, float x, float y)
        {
            var go = Own(GameObject.CreatePrimitive(PrimitiveType.Quad));
            go.name = name;
            go.transform.position = new Vector3(x, y, 5f);
            go.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            return renderer;
        }

        private static string EvaluateRegionMatchesColor(
            string label,
            Color[] pixels,
            int width,
            int xMin,
            int xMax,
            int yMin,
            int yMax,
            Color expected,
            float maxChannelTol = 0.03f,
            float meanRgbLimit = 1.5f)
        {
            double sumRgb = 0;
            float maxChannelDiff = 0f;
            float worstTile = 0f;
            int totalPixels = 0;

            for (int ty = yMin; ty < yMax; ty += 8)
            for (int tx = xMin; tx < xMax; tx += 8)
            {
                float tileSum = 0f;
                int tileCount = 0;
                int ey = Math.Min(ty + 8, yMax);
                int ex = Math.Min(tx + 8, xMax);
                for (int y = ty; y < ey; y++)
                for (int x = tx; x < ex; x++)
                {
                    Color c = pixels[y * width + x];
                    float dr = Mathf.Abs(c.r - expected.r);
                    float dg = Mathf.Abs(c.g - expected.g);
                    float db = Mathf.Abs(c.b - expected.b);
                    float chMax = Mathf.Max(dr, Mathf.Max(dg, db));
                    if (chMax > maxChannelDiff) maxChannelDiff = chMax;
                    float rgbErr = (dr + dg + db) * 85f;
                    tileSum += rgbErr;
                    sumRgb += rgbErr;
                    tileCount++;
                    totalPixels++;
                }
                if (tileCount > 0)
                    worstTile = Mathf.Max(worstTile, tileSum / tileCount);
            }

            double meanRgb = totalPixels > 0 ? sumRgb / totalPixels : 0;
            Color sample = pixels[((yMin + yMax) / 2) * width + ((xMin + xMax) / 2)];
            Debug.Log($"{label}: center=({sample.r:F3},{sample.g:F3},{sample.b:F3}) expected=({expected.r:F3},{expected.g:F3},{expected.b:F3}) meanRgb={meanRgb:F4} worst8x8={worstTile:F4} maxCh={maxChannelDiff:F4}");

            if (maxChannelDiff > maxChannelTol)
                return $"{label}: max channel error {maxChannelDiff:F4} exceeded {maxChannelTol:F4} (center=({sample.r:F3},{sample.g:F3},{sample.b:F3}), expected=({expected.r:F3},{expected.g:F3},{expected.b:F3})).";
            if (meanRgb > meanRgbLimit)
                return $"{label}: mean RGB error {meanRgb:F4} exceeded {meanRgbLimit:F4}.";
            if (worstTile > meanRgbLimit)
                return $"{label}: worst 8x8 tile RGB error {worstTile:F4} exceeded {meanRgbLimit:F4}.";
            return null;
        }

        private static void AssertRegionMatchesColor(
            string label,
            Color[] pixels,
            int width,
            int xMin,
            int xMax,
            int yMin,
            int yMax,
            Color expected,
            float maxChannelTol = 0.03f,
            float meanRgbLimit = 1.5f)
        {
            string failure = EvaluateRegionMatchesColor(label, pixels, width, xMin, xMax, yMin, yMax, expected, maxChannelTol, meanRgbLimit);
            if (failure != null)
                Assert.Fail(failure);
        }

        private IEnumerator RunLegacyLightweightForwardTagMatrix(RenderingMode mode, bool overrideStencilState)
        {
            var data = Own(ScriptableObject.CreateInstance<UniversalRendererData>());
            data.renderingMode = mode;
            if (overrideStencilState)
            {
                data.defaultStencilState = new StencilStateData
                {
                    overrideStencilState = true,
                    stencilReference = 0,
                    stencilCompareFunction = CompareFunction.Equal,
                };
            }

            var asset = Own(UniversalRenderPipelineAsset.Create(data));
            asset.supportsHDR = false;
            GraphicsSettings.defaultRenderPipeline = asset;
            QualitySettings.renderPipeline = asset;

            var cam = Own(new GameObject("LegacyLwfReadbackCamera")).AddComponent<Camera>();
            cam.enabled = false;
            cam.targetTexture = CreateTarget(TargetSize, TargetSize);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ClearColor;
            cam.allowMSAA = false;
            cam.allowHDR = false;
            cam.orthographic = true;
            cam.orthographicSize = 2f;
            cam.aspect = 1f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>();

            var lwfTransMat = CreateMaterial("Hidden/Universal Tests/LegacyLightweightForwardTransparent", LwfTransparentQuadColor);
            var uFwdTransMat = CreateMaterial("Hidden/Universal Tests/UniversalForwardTransparentControl", UniversalTransparentControlColor);
            var lwfOpaqueMat = CreateMaterial("Hidden/Universal Tests/LegacyLightweightForwardOpaque", LwfOpaqueQuadColor);
            var uFwdOpaqueMat = CreateMaterial("Hidden/Universal Tests/UniversalForwardOpaqueControl", UniversalOpaqueControlColor);

            // Top-Left: LightweightForward Transparent (must NOT render in URP 17)
            CreateQuadrantQuad("TL_LwfTransparent", lwfTransMat, -1f, 1f);
            // Top-Right: UniversalForward Transparent control (MUST render red)
            CreateQuadrantQuad("TR_UFwdTransparent", uFwdTransMat, 1f, 1f);
            // Bottom-Left: LightweightForward Opaque (must NOT render in URP 17)
            CreateQuadrantQuad("BL_LwfOpaque", lwfOpaqueMat, -1f, -1f);
            // Bottom-Right: UniversalForward Opaque control (MUST render yellow)
            CreateQuadrantQuad("BR_UFwdOpaque", uFwdOpaqueMat, 1f, -1f);

            yield return null;
            cam.Render();
            var pixels = ReadPixels(cam.targetTexture);

            Color expectedBg = QualitySettings.activeColorSpace == ColorSpace.Linear
                ? ClearColor.linear
                : ClearColor;

            string tag = $"LwfTag[{mode},stencil={(overrideStencilState ? 1 : 0)}]";

            // Verify both UniversalForward control quads render solid expected RGB first.
            AssertRegionMatchesColor($"{tag}/TR_UFwdTransparent_Control", pixels, TargetSize, 80, 112, 80, 112, UniversalTransparentControlColor);
            AssertRegionMatchesColor($"{tag}/BR_UFwdOpaque_Control", pixels, TargetSize, 80, 112, 16, 48, UniversalOpaqueControlColor);

            // Verify both LightweightForward quadrants (Transparent & Opaque) and the entire
            // left half stay equal to the camera clear color with zero stray drawn pixels.
            string tlErr = EvaluateRegionMatchesColor($"{tag}/TL_LwfTransparent_NotDrawn", pixels, TargetSize, 16, 48, 80, 112, expectedBg);
            string blErr = EvaluateRegionMatchesColor($"{tag}/BL_LwfOpaque_NotDrawn", pixels, TargetSize, 16, 48, 16, 48, expectedBg);
            string leftErr = EvaluateRegionMatchesColor($"{tag}/LeftHalf_BothLwfNotDrawn", pixels, TargetSize, 0, 60, 0, TargetSize, expectedBg);
            if (tlErr != null || blErr != null || leftErr != null)
                Assert.Fail(string.Join("\n", Array.FindAll(new[] { tlErr, blErr, leftErr }, s => s != null)));
        }

        [UnityTest]
        public IEnumerator LegacyLightweightForwardTag_Forward_SkipsLegacyPassAndRendersControls()
        {
            return RunLegacyLightweightForwardTagMatrix(RenderingMode.Forward, overrideStencilState: false);
        }

        [UnityTest]
        public IEnumerator LegacyLightweightForwardTag_ForwardPlus_SkipsLegacyPassAndRendersControls()
        {
            return RunLegacyLightweightForwardTagMatrix(RenderingMode.ForwardPlus, overrideStencilState: false);
        }

        [UnityTest]
        public IEnumerator LegacyLightweightForwardTag_ForwardPlusStencilOverride_SkipsLegacyPassAndRendersControls()
        {
            return RunLegacyLightweightForwardTagMatrix(RenderingMode.ForwardPlus, overrideStencilState: true);
        }
    }
}
