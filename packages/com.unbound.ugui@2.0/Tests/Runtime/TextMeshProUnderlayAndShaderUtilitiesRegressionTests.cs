// Clean-room Unbound UGUI/TMP regression tests for ShaderUtilities.UpdateShaderRatios (_ScaleRatioA/B/C),
// ShaderUtilities.GetPadding (UNDERLAY_ON, UNDERLAY_INNER, OUTLINE_ON, GLOW_ON, RATIOS_OFF, extraPadding),
// TextMeshProUGUI underlay/bold quad padding, and GPU pixel readback (MIT License)
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class TextMeshProUnderlayAndShaderUtilitiesRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();
        private Shader m_MobileSdfShader;
        private Shader m_DesktopSdfShader;

        [SetUp]
        public void SetUp()
        {
            ShaderUtilities.GetShaderPropertyIDs();
            m_MobileSdfShader = Shader.Find("TextMeshPro/Mobile/Distance Field");
            m_DesktopSdfShader = Shader.Find("TextMeshPro/Distance Field");
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = m_Created.Count - 1; i >= 0; i--)
            {
                if (m_Created[i] != null)
                    UnityEngine.Object.DestroyImmediate(m_Created[i]);
            }
            m_Created.Clear();
        }

        private Material CreateSdfMaterial(Shader shader, float gradScale = 9f, float weightNormal = 0f, float weightBold = 0.75f)
        {
            Assert.IsNotNull(shader, "Required TMP SDF shader not found in test project.");
            var mat = new Material(shader);
            m_Created.Add(mat);
            mat.SetFloat(ShaderUtilities.ID_GradientScale, gradScale);
            mat.SetFloat(ShaderUtilities.ID_WeightNormal, weightNormal);
            mat.SetFloat(ShaderUtilities.ID_WeightBold, weightBold);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            if (mat.HasProperty(ShaderUtilities.ID_GlowOffset)) mat.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
            if (mat.HasProperty(ShaderUtilities.ID_GlowOuter)) mat.SetFloat(ShaderUtilities.ID_GlowOuter, 0f);
            mat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 1f);
            mat.SetFloat(ShaderUtilities.ID_ScaleRatio_B, 1f);
            mat.SetFloat(ShaderUtilities.ID_ScaleRatio_C, 1f);
            mat.DisableKeyword(ShaderUtilities.Keyword_Outline);
            mat.DisableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.DisableKeyword("UNDERLAY_INNER");
            mat.DisableKeyword(ShaderUtilities.Keyword_Glow);
            mat.DisableKeyword(ShaderUtilities.Keyword_Bevel);
            mat.DisableKeyword(ShaderUtilities.Keyword_Ratios);
            return mat;
        }

        [Test]
        public void UpdateShaderRatios_AndGetPadding_MatchUnity6000_0_71f1_MobileSdfCases()
        {
            if (m_MobileSdfShader == null)
                Assert.Ignore("TextMeshPro/Mobile/Distance Field shader not present.");

            // Case 1: Default material, no keywords
            var m = CreateSdfMaterial(m_MobileSdfShader);
            ShaderUtilities.UpdateShaderRatios(m);
            Assert.AreEqual(8f / 9f, m.GetFloat(ShaderUtilities.ID_ScaleRatio_A), 1e-5f);
            Assert.AreEqual(1f, m.GetFloat(ShaderUtilities.ID_ScaleRatio_B), 1e-5f);
            Assert.AreEqual(6.5f / 9f, m.GetFloat(ShaderUtilities.ID_ScaleRatio_C), 1e-5f);
            Assert.AreEqual(1.25f, ShaderUtilities.GetPadding(m, false, false), 1e-4f);
            Assert.AreEqual(10.25f, ShaderUtilities.GetPadding(m, true, false), 1e-4f);

            // Case 2: Centered dilated underlay (UNDERLAY_ON, _OutlineWidth=0.5, _UnderlayDilate=1, offset=0)
            var mDilate = CreateSdfMaterial(m_MobileSdfShader);
            mDilate.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mDilate.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.5f);
            mDilate.SetFloat(ShaderUtilities.ID_UnderlayDilate, 1.0f);
            ShaderUtilities.UpdateShaderRatios(mDilate);
            Assert.AreEqual(8f / 9f, mDilate.GetFloat(ShaderUtilities.ID_ScaleRatio_A), 1e-5f);
            Assert.AreEqual(6.5f / 9f, mDilate.GetFloat(ShaderUtilities.ID_ScaleRatio_C), 1e-5f);
            Assert.AreEqual(7.75f, ShaderUtilities.GetPadding(mDilate, false, false), 1e-4f);

            // Case 3: Drop-shadow underlay (UNDERLAY_ON, _UnderlayOffsetY=-0.812, _UnderlayDilate=0.312)
            var mDrop = CreateSdfMaterial(m_MobileSdfShader);
            mDrop.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mDrop.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
            mDrop.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.812f);
            mDrop.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.312f);
            ShaderUtilities.UpdateShaderRatios(mDrop);
            Assert.AreEqual(8f / 9f, mDrop.GetFloat(ShaderUtilities.ID_ScaleRatio_A), 1e-5f);
            Assert.AreEqual(6.5f / (9f * 1.124f), mDrop.GetFloat(ShaderUtilities.ID_ScaleRatio_C), 1e-5f);
            Assert.AreEqual(7.75f, ShaderUtilities.GetPadding(mDrop, false, false), 1e-4f);

            // Case 4: Offset-only underlay without dilation
            var mOffsetOnly = CreateSdfMaterial(m_MobileSdfShader);
            mOffsetOnly.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mOffsetOnly.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.812f);
            Assert.AreEqual(1.25f + 0.812f * 6.5f, ShaderUtilities.GetPadding(mOffsetOnly, false, false), 1e-4f);

            // Case 5: Offset + dilation + softness with positive X & negative Y
            var mSoft = CreateSdfMaterial(m_MobileSdfShader);
            mSoft.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mSoft.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
            mSoft.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
            mSoft.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.25f);
            mSoft.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.4f);
            ShaderUtilities.UpdateShaderRatios(mSoft);
            Assert.AreEqual(6.5f / (9f * 1.45f), mSoft.GetFloat(ShaderUtilities.ID_ScaleRatio_C), 1e-5f);
            Assert.AreEqual(7.75f, ShaderUtilities.GetPadding(mSoft, false, false), 1e-4f);

            // Case 6: UNDERLAY_INNER and disabled underlay keywords must NOT expand GetPadding
            var mInner = CreateSdfMaterial(m_MobileSdfShader);
            mInner.EnableKeyword("UNDERLAY_INNER");
            mInner.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
            mInner.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.5f);
            Assert.AreEqual(1.25f, ShaderUtilities.GetPadding(mInner, false, false), 1e-4f);

            var mNoKw = CreateSdfMaterial(m_MobileSdfShader);
            mNoKw.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
            mNoKw.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.5f);
            mNoKw.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.3f);
            Assert.AreEqual(1.25f, ShaderUtilities.GetPadding(mNoKw, false, false), 1e-4f);
            Assert.AreEqual(6.5f / (9f * 1.6f), mNoKw.GetFloat(ShaderUtilities.ID_ScaleRatio_C), 1e-5f);

            // Case 7: OUTLINE_ON + UNDERLAY_ON uses max(outlinePad, underlayPad), not sum
            var mBoth = CreateSdfMaterial(m_MobileSdfShader);
            mBoth.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mBoth.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mBoth.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
            mBoth.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0.1f);
            mBoth.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.2f);
            mBoth.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.3f);
            mBoth.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.1f);
            mBoth.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.1f);
            Assert.AreEqual(4.5f, ShaderUtilities.GetPadding(mBoth, false, false), 1e-4f);

            // Case 8: Negative face dilation increases _ScaleRatioC above 1.0 and reduces uniformPad
            var mNegFace = CreateSdfMaterial(m_MobileSdfShader);
            mNegFace.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mNegFace.SetFloat(ShaderUtilities.ID_FaceDilate, -0.3f);
            mNegFace.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
            mNegFace.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.5f);
            Assert.AreEqual(7.75f, ShaderUtilities.GetPadding(mNegFace, false, false), 1e-4f);
            Assert.AreEqual(8.9f / 9f, mNegFace.GetFloat(ShaderUtilities.ID_ScaleRatio_C), 1e-5f);

            // Case 9: RATIOS_OFF forces all ratios to 1.0 and GetPadding to gradScale + 1.25
            var mRatiosOff = CreateSdfMaterial(m_MobileSdfShader);
            mRatiosOff.EnableKeyword(ShaderUtilities.Keyword_Ratios);
            mRatiosOff.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mRatiosOff.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
            Assert.AreEqual(10.25f, ShaderUtilities.GetPadding(mRatiosOff, false, false), 1e-4f);
            Assert.AreEqual(1f, mRatiosOff.GetFloat(ShaderUtilities.ID_ScaleRatio_A), 1e-5f);
            Assert.AreEqual(1f, mRatiosOff.GetFloat(ShaderUtilities.ID_ScaleRatio_B), 1e-5f);
            Assert.AreEqual(1f, mRatiosOff.GetFloat(ShaderUtilities.ID_ScaleRatio_C), 1e-5f);

            // Case 10: GetPadding automatically updates stale _ScaleRatioA/C on the material
            var mStale = CreateSdfMaterial(m_MobileSdfShader, gradScale: 9f, weightNormal: 0f, weightBold: 2.0f);
            mStale.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mStale.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
            mStale.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
            mStale.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.3f);
            mStale.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 0.5f);
            mStale.SetFloat(ShaderUtilities.ID_ScaleRatio_C, 0.5f);
            Assert.AreEqual(5.25f, ShaderUtilities.GetPadding(mStale, false, false), 1e-4f);
            Assert.AreEqual(8f / 9f, mStale.GetFloat(ShaderUtilities.ID_ScaleRatio_A), 1e-5f);
            Assert.AreEqual(4f / (9f * 1.1f), mStale.GetFloat(ShaderUtilities.ID_ScaleRatio_C), 1e-5f);
        }

        [Test]
        public void UpdateShaderRatios_AndGetPadding_DesktopSdfGlowMatchesUnity6000_0_71f1()
        {
            if (m_DesktopSdfShader == null)
                Assert.Ignore("TextMeshPro/Distance Field shader not present.");

            var mGlowOff = CreateSdfMaterial(m_DesktopSdfShader);
            mGlowOff.SetFloat(ShaderUtilities.ID_GlowOffset, 0.3f);
            mGlowOff.SetFloat(ShaderUtilities.ID_GlowOuter, 0.4f);
            Assert.AreEqual(1.25f, ShaderUtilities.GetPadding(mGlowOff, false, false), 1e-4f);
            Assert.AreEqual(6.5f / 9f, mGlowOff.GetFloat(ShaderUtilities.ID_ScaleRatio_B), 1e-5f);

            var mGlowOn = CreateSdfMaterial(m_DesktopSdfShader);
            mGlowOn.EnableKeyword(ShaderUtilities.Keyword_Glow);
            mGlowOn.SetFloat(ShaderUtilities.ID_GlowOffset, 0.3f);
            mGlowOn.SetFloat(ShaderUtilities.ID_GlowOuter, 0.4f);
            Assert.AreEqual(5.8f, ShaderUtilities.GetPadding(mGlowOn, false, false), 1e-4f);

            var mGlowLarge = CreateSdfMaterial(m_DesktopSdfShader);
            mGlowLarge.EnableKeyword(ShaderUtilities.Keyword_Glow);
            mGlowLarge.SetFloat(ShaderUtilities.ID_GlowOffset, 0.8f);
            mGlowLarge.SetFloat(ShaderUtilities.ID_GlowOuter, 0.8f);
            Assert.AreEqual(7.75f, ShaderUtilities.GetPadding(mGlowLarge, false, false), 1e-4f);
            Assert.AreEqual(6.5f / (9f * 1.6f), mGlowLarge.GetFloat(ShaderUtilities.ID_ScaleRatio_B), 1e-5f);
        }

        private TMP_FontAsset CreateBakedSdfBoxFont(out Texture2D atlas, out Material mat)
        {
            const int atlasSize = 128;
            const int pad = 9;
            const int gx = 40;
            const int gy = 40;
            const int gw = 48;
            const int gh = 48;

            atlas = new Texture2D(atlasSize, atlasSize, TextureFormat.Alpha8, false);
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.filterMode = FilterMode.Bilinear;
            m_Created.Add(atlas);

            var pixels = new Color32[atlasSize * atlasSize];
            float spread = pad + 1f; // gradScale = 10
            for (int y = 0; y < atlasSize; y++)
            {
                for (int x = 0; x < atlasSize; x++)
                {
                    // Signed distance to solid square [gx..gx+gw, gy..gy+gh]
                    float dx = Mathf.Max(gx - (x + 0.5f), (x + 0.5f) - (gx + gw));
                    float dy = Mathf.Max(gy - (y + 0.5f), (y + 0.5f) - (gy + gh));
                    float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
                    float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
                    float sd = outside + inside; // negative inside, positive outside
                    float alpha01 = Mathf.Clamp01(0.5f - sd / (2f * spread));
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha01 * 255f), 0, 255);
                    pixels[y * atlasSize + x] = new Color32(255, 255, 255, a);
                }
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(false, false);

            var font = ScriptableObject.CreateInstance<TMP_FontAsset>();
            m_Created.Add(font);
            font.name = "BakedUnderlaySdfFont";
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.faceInfo = new FaceInfo
            {
                familyName = "BakedUnderlaySdf",
                pointSize = 64,
                scale = 1f,
                lineHeight = 72f,
                ascentLine = 56f,
                capLine = 48f,
                meanLine = 32f,
                baseline = 0f,
                descentLine = -16f,
            };
            font.atlasTextures = new[] { atlas };
            font.normalStyle = 0f;
            font.boldStyle = 0.75f;

            var glyph = new Glyph(1u, new GlyphMetrics(gw, gh, 0f, gh, gw + 4f), new GlyphRect(gx, gy, gw, gh), 1f, 0);
            font.glyphTable.Add(glyph);
            font.characterTable.Add(new TMP_Character('A', font, glyph));
            font.ReadFontAssetDefinition();

            mat = CreateSdfMaterial(m_MobileSdfShader, gradScale: spread, weightNormal: 0f, weightBold: 0.75f);
            mat.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            mat.SetFloat(ShaderUtilities.ID_TextureWidth, atlasSize);
            mat.SetFloat(ShaderUtilities.ID_TextureHeight, atlasSize);
            mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            font.material = mat;
            return font;
        }

        [UnityTest]
        public IEnumerator UnderlayOn_QuadPaddingAndGpuPixelReadback_RendersUnclippedDropShadow()
        {
            if (m_MobileSdfShader == null)
                Assert.Ignore("TextMeshPro/Mobile/Distance Field shader not present.");

            var font = CreateBakedSdfBoxFont(out _, out var mat);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.812f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.312f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 1f));
            ShaderUtilities.UpdateShaderRatios(mat);

            var camGo = new GameObject("UnderlayReadbackCam");
            m_Created.Add(camGo);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 64f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(1f, 0.85f, 0.1f, 1f); // bright yellow background
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = new GameObject("UnderlayCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);

            var txtGo = new GameObject("UnderlayText", typeof(RectTransform), typeof(CanvasRenderer));
            txtGo.transform.SetParent(canvasGo.transform, false);
            txtGo.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);
            var tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = mat;
            tmp.fontSize = 64f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.text = "A";

            yield return null;
            Canvas.ForceUpdateCanvases();

            // 1. Verify quad UV and vertex padding match Unity 6000.0.71f1 (8.5625 texels for gradScale=10)
            var mi = tmp.textInfo.meshInfo[0];
            float expectedPad = ShaderUtilities.GetPadding(mat, false, false);
            Assert.AreEqual(8.5625f, expectedPad, 1e-4f);
            float quadW = mi.vertices[2].x - mi.vertices[0].x;
            float quadH = mi.vertices[1].y - mi.vertices[0].y;
            Assert.AreEqual(48f + 2f * expectedPad, quadW, 1e-3f, "Underlay quad width must include full underlay padding.");
            Assert.AreEqual(48f + 2f * expectedPad, quadH, 1e-3f, "Underlay quad height must include full underlay padding.");

            // 2. Also verify Bold + Underlay vertical clamping matches Unity 6000.0.71f1 (uvPad=10, posPadY=8.3125)
            tmp.fontStyle = FontStyles.Bold;
            tmp.ForceMeshUpdate(true, true);
            var boldMi = tmp.textInfo.meshInfo[0];
            float boldUvSpanY = (boldMi.uvs0[1].y - boldMi.uvs0[0].y) * 128f;
            float boldQuadH = boldMi.vertices[1].y - boldMi.vertices[0].y;
            Assert.AreEqual(48f + 2f * 10f, boldUvSpanY, 1e-3f, "Bold+Underlay UV Y span must clamp at gradScale=10.");
            Assert.AreEqual(48f + 2f * 8.3125f, boldQuadH, 1e-3f, "Bold+Underlay vertex height must compensate stylePad when clamped.");

            // Restore normal style and verify steady-state 0 B GC under UNDERLAY_ON
            tmp.fontStyle = FontStyles.Normal;
            tmp.ForceMeshUpdate(true, true);
            tmp.ForceMeshUpdate(true, false);
            long beforeGc = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++)
                tmp.ForceMeshUpdate(true, false);
            long allocGc = GC.GetAllocatedBytesForCurrentThread() - beforeGc;
            Assert.AreEqual(0L, allocGc, $"Steady-state UNDERLAY_ON ForceMeshUpdate allocated {allocGc} B (must be 0 B).");

            yield return null;
            Canvas.ForceUpdateCanvases();

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var rt = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32);
                m_Created.Add(rt);
                var prevTarget = cam.targetTexture;
                var prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
                m_Created.Add(tex);
                tex.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                tex.Apply(false, false);
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;

                Color32[] px = tex.GetPixels32();
                int whiteFacePx = 0;
                int darkShadowPx = 0;
                int shadowBelowFaceRows = 0;
                int minFaceY = 128;
                int minShadowY = 128;

                for (int y = 0; y < 128; y++)
                {
                    bool rowHasShadow = false;
                    for (int x = 0; x < 128; x++)
                    {
                        var c = px[y * 128 + x];
                        if (c.r > 235 && c.g > 235 && c.b > 235)
                        {
                            whiteFacePx++;
                            if (y < minFaceY) minFaceY = y;
                        }
                        else if (c.r < 60 && c.g < 60 && c.b < 60)
                        {
                            darkShadowPx++;
                            rowHasShadow = true;
                            if (y < minShadowY) minShadowY = y;
                        }
                    }
                    if (rowHasShadow && y < minFaceY)
                        shadowBelowFaceRows++;
                }

                Assert.Greater(whiteFacePx, 1200, $"Expected solid white glyph face pixels, got {whiteFacePx}.");
                Assert.Greater(darkShadowPx, 250,
                    $"Expected unclipped dark drop-shadow pixels below glyph, got {darkShadowPx} (clipped quad loses drop shadow).");
                Assert.GreaterOrEqual(minFaceY - minShadowY, 5,
                    $"Expected drop shadow extending >=5 px below white glyph face (minFaceY={minFaceY}, minShadowY={minShadowY}).");
            }
        }
    }
}
