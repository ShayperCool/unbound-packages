// Clean-room Unbound UGUI/TMP dynamic cleared-on-build 1x1 SDF atlas & AutoSize
// single-token wrapping regression tests (PlayMode + GPU readback) (MIT License)
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class TextMeshProDynamicClearedAtlasAndAutoSizeRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();
        private Font m_SourceFont;

        [SetUp]
        public void SetUp()
        {
            ShaderUtilities.GetShaderPropertyIDs();
            m_SourceFont = Resources.Load<Font>("TestFont");
            if (m_SourceFont == null)
                m_SourceFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (m_SourceFont == null)
                m_SourceFont = Font.CreateDynamicFontFromOSFont("Liberation Sans", 86);
            Assert.IsNotNull(m_SourceFont, "A test Font must be available.");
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
            TMP_MaterialManager.ClearMaterials();
            m_SourceFont = null;
        }

        private static void SetFontField(TMP_FontAsset target, string fieldName, object value)
        {
            var fi = typeof(TMP_FontAsset).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Expected field {fieldName} on TMP_FontAsset");
            fi.SetValue(target, value);
        }

        /// <summary>
        /// Constructs a dynamic TMP_FontAsset mirroring a serialized ClearDynamicDataOnBuild asset:
        /// empty glyph/character tables, 1x1 readable Alpha8 primary atlas texture,
        /// target m_AtlasWidth/m_AtlasHeight = atlasSize, and material bound to atlas 0.
        /// </summary>
        private TMP_FontAsset CreateClearedOnBuildDynamicFont(
            bool multiAtlasEnabled,
            int atlasSize = 512,
            int pointSize = 86,
            int padding = 9)
        {
            var tex0 = new Texture2D(1, 1, TextureFormat.Alpha8, false);
            tex0.name = "ClearedDynamicAtlas_0";
            tex0.SetPixels32(new[] { new Color32(255, 255, 255, 0) });
            tex0.Apply(false, false);
            m_Created.Add(tex0);

            Shader shader = Shader.Find("TextMeshPro/Mobile/Distance Field")
                            ?? Shader.Find("TextMeshPro/Distance Field");
            Assert.IsNotNull(shader, "An SDF TMP shader must be available.");

            var mat = new Material(shader);
            mat.name = "ClearedDynamicAtlas_Mat";
            mat.SetTexture(ShaderUtilities.ID_MainTex, tex0);
            if (mat.HasProperty(ShaderUtilities.ID_TextureWidth)) mat.SetFloat(ShaderUtilities.ID_TextureWidth, atlasSize);
            if (mat.HasProperty(ShaderUtilities.ID_TextureHeight)) mat.SetFloat(ShaderUtilities.ID_TextureHeight, atlasSize);
            if (mat.HasProperty(ShaderUtilities.ID_GradientScale)) mat.SetFloat(ShaderUtilities.ID_GradientScale, padding + 1f);
            if (mat.HasProperty(ShaderUtilities.ID_ScaleRatio_A)) mat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 0.9f);
            if (mat.HasProperty(ShaderUtilities.ID_WeightNormal)) mat.SetFloat(ShaderUtilities.ID_WeightNormal, 0f);
            if (mat.HasProperty(ShaderUtilities.ID_WeightBold)) mat.SetFloat(ShaderUtilities.ID_WeightBold, 0.75f);
            if (mat.HasProperty(ShaderUtilities.ID_FaceColor)) mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            if (mat.HasProperty(ShaderUtilities.ID_FaceDilate)) mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
            m_Created.Add(mat);

            FontEngine.InitializeFontEngine();
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(m_SourceFont, pointSize));
            FaceInfo fi = FontEngine.GetFaceInfo();

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = "ClearedDynamicSDF";
            SetFontField(fa, "m_SourceFontFile", m_SourceFont);
            fa.faceInfo = fi;
            fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fa.isMultiAtlasTexturesEnabled = multiAtlasEnabled;
            fa.clearDynamicDataOnBuild = true;
            fa.getFontFeatures = true;
            SetFontField(fa, "m_AtlasWidth", atlasSize);
            SetFontField(fa, "m_AtlasHeight", atlasSize);
            SetFontField(fa, "m_AtlasPadding", padding);
            SetFontField(fa, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
            SetFontField(fa, "m_GlyphTable", new List<Glyph>());
            SetFontField(fa, "m_CharacterTable", new List<TMP_Character>());
            SetFontField(fa, "m_UsedGlyphRects", new List<GlyphRect>());
            SetFontField(fa, "m_FreeGlyphRects", new List<GlyphRect> { new GlyphRect(0, 0, atlasSize - 1, atlasSize - 1) });
            fa.atlasTextures = new[] { tex0 };
            fa.atlas = null;
            SetFontField(fa, "m_AtlasTextureIndex", 0);
            fa.material = mat;
            fa.ReadFontAssetDefinition();
            m_Created.Add(fa);
            return fa;
        }

        private TMP_FontAsset CreateStandardDynamicFont(int atlasSize = 1024, int pointSize = 86)
        {
            var fa = TMP_FontAsset.CreateFontAsset(
                m_SourceFont,
                pointSize,
                9,
                GlyphRenderMode.SDFAA,
                atlasSize,
                atlasSize,
                AtlasPopulationMode.Dynamic,
                true);
            Assert.IsNotNull(fa);
            fa.getFontFeatures = true;
            m_Created.Add(fa);
            if (fa.atlasTexture != null) m_Created.Add(fa.atlasTexture);
            if (fa.material != null) m_Created.Add(fa.material);
            return fa;
        }

        private GameObject CreateCanvas(RenderMode mode, Camera cam = null, float w = 640f, float h = 320f)
        {
            var go = new GameObject("DynAutoCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = mode;
            if (cam != null) canvas.worldCamera = cam;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            return go;
        }

        private TextMeshProUGUI CreateTmpUgui(Transform parent, string name, TMP_FontAsset font, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
            tmp.color = Color.white;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            return tmp;
        }

        private static Color32[] RenderToPixels(Camera cam, int width, int height, List<UnityEngine.Object> cleanup)
        {
            var rt = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            cleanup.Add(rt);
            cleanup.Add(tex);

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            return tex.GetPixels32();
        }

        private static void AssertAtlasBackgroundIsTransparentAndGlyphsPopulated(TMP_FontAsset font, Texture2D atlas, string sampleText, int expectedAtlasIndex = 0)
        {
            Color32[] pixels = atlas.GetPixels32();
            int w = atlas.width;
            int h = atlas.height;
            Assert.AreEqual(w * h, pixels.Length);

            // Top-right corner far away from packed glyphs (packing starts bottom-left) must have alpha == 0.
            int topRightIdx = (h - 2) * w + (w - 2);
            Assert.AreEqual(0, pixels[topRightIdx].a,
                "Uninitialized/reinitialized dynamic SDF atlas background must have alpha == 0, not grey default 205.");

            // Every visible character must have a valid non-empty rect on the expected atlas with opaque SDF ink inside.
            for (int i = 0; i < sampleText.Length; i++)
            {
                char c = sampleText[i];
                if (char.IsWhiteSpace(c)) continue;
                Assert.IsTrue(font.characterLookupTable.TryGetValue(c, out var ch) && ch != null && ch.glyph != null,
                    $"Character '{c}' should be dynamically populated.");
                Assert.AreEqual(expectedAtlasIndex, ch.glyph.atlasIndex, $"Character '{c}' should pack into atlas {expectedAtlasIndex}.");
                var r = ch.glyph.glyphRect;
                Assert.Greater(r.width, 0, $"Character '{c}' glyphRect.width must be > 0.");
                Assert.Greater(r.height, 0, $"Character '{c}' glyphRect.height must be > 0.");

                byte maxAlpha = 0;
                for (int y = r.y; y < r.y + r.height && y < h; y++)
                {
                    int row = y * w;
                    for (int x = r.x; x < r.x + r.width && x < w; x++)
                    {
                        byte a = pixels[row + x].a;
                        if (a > maxAlpha) maxAlpha = a;
                    }
                }
                Assert.Greater(maxAlpha, 140, $"Character '{c}' must contain high-alpha SDF interior pixels inside its packed rect.");
            }
        }

        [Test]
        public void DynamicClearedAtlas_SingleAtlas_1x1_ReinitializesPrimaryAtlasAndPopulatesGlyphs()
        {
            var font = CreateClearedOnBuildDynamicFont(multiAtlasEnabled: false, atlasSize: 512, pointSize: 64);
            var atlas0 = font.atlasTextures[0];
            Assert.AreEqual(1, atlas0.width);
            Assert.AreEqual(1, atlas0.height);

            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "SingleCleared", font, 500f, 120f);
            tmp.fontSize = 48f;
            tmp.text = "HOLD TO PLAY";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(512, atlas0.width, "1x1 cleared primary atlas must reinitialize in-place to m_AtlasWidth.");
            Assert.AreEqual(512, atlas0.height, "1x1 cleared primary atlas must reinitialize in-place to m_AtlasHeight.");
            Assert.AreEqual(1, font.atlasTextureCount);
            Assert.AreEqual(1, tmp.textInfo.materialCount);
            Assert.AreEqual(0, tmp.transform.childCount);
            AssertAtlasBackgroundIsTransparentAndGlyphsPopulated(font, atlas0, "HOLD TO PLAY");
        }

        [Test]
        public void DynamicClearedAtlas_MultiAtlasEnabled_1x1_ReinitializesPrimaryAtlas0_NoSpuriousSubMesh()
        {
            var font = CreateClearedOnBuildDynamicFont(multiAtlasEnabled: true, atlasSize: 512, pointSize: 64);
            var atlas0 = font.atlasTextures[0];
            Assert.AreEqual(1, atlas0.width);
            Assert.AreEqual(1, atlas0.height);

            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "MultiCleared", font, 500f, 160f);
            tmp.fontSize = 48f;
            tmp.text = "HOLD TO\nDECORATE";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(512, atlas0.width, "Multi-atlas cleared 1x1 primary atlas must reinitialize atlas 0 in-place rather than spilling to atlas 1.");
            Assert.AreEqual(512, atlas0.height);
            Assert.AreEqual(1, font.atlasTextureCount, "Primary atlas 0 must hold the first glyphs without allocating an unnecessary overflow atlas.");
            Assert.AreEqual(1, tmp.textInfo.materialCount);
            Assert.AreEqual(0, tmp.transform.childCount, "Reinitializing atlas 0 in-place avoids spurious TMP_SubMeshUI children.");
            AssertAtlasBackgroundIsTransparentAndGlyphsPopulated(font, atlas0, "HOLD TO DECORATE");
        }

        [Test]
        public void DynamicFont_CreateFontAsset_ClearsInitialAtlasAlphaToZero()
        {
            var font = CreateStandardDynamicFont(atlasSize: 512, pointSize: 64);
            var atlas0 = font.atlasTexture;
            Assert.IsNotNull(atlas0);
            Color32[] pixels = atlas0.GetPixels32();
            Assert.AreEqual(0, pixels[0].a, "CreateFontAsset must initialize dynamic atlas pixels to alpha == 0.");
            Assert.AreEqual(0, pixels[pixels.Length - 1].a, "CreateFontAsset must initialize dynamic atlas pixels to alpha == 0.");
        }

        [Test]
        public void DynamicClearedAtlas_ClearFontAssetDataSetSizeZero_ThenRepopulate_WorksCleanly()
        {
            var font = CreateStandardDynamicFont(atlasSize: 512, pointSize: 64);
            Assert.IsTrue(font.TryAddCharacters("ABC"));
            Assert.Greater(font.glyphTable.Count, 0);

            font.ClearFontAssetData(setAtlasSizeToZero: true);
            Assert.AreEqual(0, font.glyphTable.Count);
            Assert.AreEqual(0, font.characterTable.Count);
            Assert.LessOrEqual(font.atlasTexture.width, 1);
            Assert.LessOrEqual(font.atlasTexture.height, 1);

            Assert.IsTrue(font.TryAddCharacters("HOLD"));
            Assert.AreEqual(512, font.atlasTexture.width);
            Assert.AreEqual(512, font.atlasTexture.height);
            AssertAtlasBackgroundIsTransparentAndGlyphsPopulated(font, font.atlasTexture, "HOLD");
        }

        [Test]
        public void GpuPixelReadback_DynamicClearedAtlas_1x1_RendersCrispTextWithCleanBackground()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            foreach (bool multiAtlas in new[] { false, true })
            {
                var font = CreateClearedOnBuildDynamicFont(multiAtlasEnabled: multiAtlas, atlasSize: 512, pointSize: 64);

                var camGo = new GameObject("ClearedAtlasCam_" + multiAtlas, typeof(Camera));
                m_Created.Add(camGo);
                var cam = camGo.GetComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 100f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.20f, 0.35f, 1f);
                cam.transform.position = new Vector3(0f, 0f, -10f);

                var canvasGo = CreateCanvas(RenderMode.WorldSpace, cam, 520f, 200f);
                canvasGo.transform.position = Vector3.zero;
                canvasGo.transform.localScale = Vector3.one;

                var tmp = CreateTmpUgui(canvasGo.transform, "ClearedAtlasGpuText_" + multiAtlas, font, 480f, 120f);
                tmp.fontSize = 48f;
                tmp.color = Color.white;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.text = "HOLD TO PLAY";
                tmp.ForceMeshUpdate(true, true);
                Canvas.ForceUpdateCanvases();

                const int rw = 520;
                const int rh = 200;
                Color32[] px = RenderToPixels(cam, rw, rh, m_Created);

                int brightPixels = 0;
                int topBorderBright = 0;
                int bottomBorderBright = 0;
                for (int y = 0; y < rh; y++)
                {
                    int row = y * rw;
                    for (int x = 0; x < rw; x++)
                    {
                        Color32 c = px[row + x];
                        int luma = (c.r + c.g + c.b) / 3;
                        if (luma >= 200)
                        {
                            brightPixels++;
                            if (y >= rh - 20) topBorderBright++;
                            if (y < 20) bottomBorderBright++;
                        }
                    }
                }

                Assert.Greater(brightPixels, 400,
                    $"Dynamic 1x1 cleared atlas (multiAtlas={multiAtlas}) must render visible white glyphs, got {brightPixels} bright pixels.");
                Assert.Less(brightPixels, (rw * rh) / 3,
                    $"Dynamic 1x1 cleared atlas (multiAtlas={multiAtlas}) must not fill quad/background with solid white (alpha=205 leak), got {brightPixels}.");
                Assert.AreEqual(0, topBorderBright, $"Top border must stay clean background (multiAtlas={multiAtlas}).");
                Assert.AreEqual(0, bottomBorderBright, $"Bottom border must stay clean background (multiAtlas={multiAtlas}).");

                UnityEngine.Object.DestroyImmediate(canvasGo);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void AutoSize_SingleTokenWithPunctuation_KeepsOneLine_MatchesUnity6000Oracle()
        {
            var font = CreateStandardDynamicFont(atlasSize: 1024, pointSize: 86);
            font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,-_/$%'\"", true);

            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "AutoSizeSingleToken", font, 200f, 100f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 10f;
            tmp.fontSizeMax = 100f;
            tmp.enableKerning = true;
            tmp.overflowMode = TextOverflowModes.Overflow;

            // Measured Unity 6000.0.71f1 black-box oracle on TestFont (pointSize=86):
            var cases = new (string Text, float W, float H, TextWrappingModes Wrap, float ExpectedFs)[]
            {
                ("LOOSER!", 200f, 100f, TextWrappingModes.Normal, 44.95f),
                ("LOOSER!", 200f, 100f, TextWrappingModes.NoWrap, 44.95f),
                ("LOOSER!", 200f, 150f, TextWrappingModes.Normal, 44.95f),
                ("LOOSER!", 120f, 200f, TextWrappingModes.Normal, 26.95f),
                ("LOOSER", 120f, 200f, TextWrappingModes.Normal, 28.75f),
                ("HELLO_WORLD", 140f, 200f, TextWrappingModes.Normal, 18.50f),
                ("FOO/BAR", 100f, 200f, TextWrappingModes.Normal, 22.20f),
                ("DON'T!", 100f, 200f, TextWrappingModes.Normal, 30.25f),
                ("WAIT...", 100f, 200f, TextWrappingModes.Normal, 31.35f),
                ("$99.99!", 100f, 200f, TextWrappingModes.Normal, 29.95f),
            };

            foreach (var c in cases)
            {
                tmp.rectTransform.sizeDelta = new Vector2(c.W, c.H);
                tmp.textWrappingMode = c.Wrap;
                tmp.text = c.Text;
                tmp.ForceMeshUpdate(true, true);

                Assert.AreEqual(1, tmp.textInfo.lineCount,
                    $"Single-token '{c.Text}' ({c.W}x{c.H}, {c.Wrap}) must stay on 1 line under AutoSize, not orphan trailing punctuation or split mid-word.");
                Assert.AreEqual(c.ExpectedFs, tmp.fontSize, 0.25f,
                    $"Single-token '{c.Text}' ({c.W}x{c.H}, {c.Wrap}) AutoSize fontSize must match Unity 6000.0.71f1.");
            }

            // 3D TextMeshPro world-space sign dimensions (2.2566 x 1.094, min=4, max=10)
            var go3d = new GameObject("WorldSign3D", typeof(RectTransform));
            m_Created.Add(go3d);
            go3d.GetComponent<RectTransform>().sizeDelta = new Vector2(2.2566f, 1.094f);
            var tmp3d = go3d.AddComponent<TextMeshPro>();
            tmp3d.font = font;
            tmp3d.fontSharedMaterial = font.material;
            tmp3d.enableAutoSizing = true;
            tmp3d.fontSizeMin = 4f;
            tmp3d.fontSizeMax = 10f;
            tmp3d.textWrappingMode = TextWrappingModes.Normal;
            tmp3d.overflowMode = TextOverflowModes.Overflow;
            tmp3d.enableKerning = true;
            tmp3d.text = "LOOSER!";
            tmp3d.ForceMeshUpdate(true, true);

            Assert.AreEqual(1, tmp3d.textInfo.lineCount, "3D TextMeshPro 'LOOSER!' must fit on 1 line inside 2.2566x1.094 box.");
            Assert.AreEqual(5.05f, tmp3d.fontSize, 0.25f, "3D TextMeshPro 'LOOSER!' AutoSize must match Unity 6000.0.71f1 (~5.05pt).");
        }

        [Test]
        public void AutoSize_MultiWordAndExplicitNewline_Controls_WrapAtValidBreaks_AndRespectFontSizeMin()
        {
            var font = CreateStandardDynamicFont(atlasSize: 1024, pointSize: 86);
            font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,-_/$%'\"", true);

            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "AutoSizeMultiWord", font, 200f, 120f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 10f;
            tmp.fontSizeMax = 100f;
            tmp.enableKerning = true;
            tmp.overflowMode = TextOverflowModes.Overflow;

            // Control 1: multi-word wraps across spaces to achieve larger font size than NoWrap
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.text = "HOLD TO PLAY";
            tmp.ForceMeshUpdate(true, true);
            float noWrapFs = tmp.fontSize;
            Assert.AreEqual(1, tmp.textInfo.lineCount);
            Assert.AreEqual(27.85f, noWrapFs, 0.25f);

            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.lineCount, "Multi-word 'HOLD TO PLAY' should wrap across spaces for larger AutoSize.");
            Assert.Greater(tmp.fontSize, noWrapFs + 15f);
            Assert.AreEqual(48.40f, tmp.fontSize, 0.35f);

            // Control 2: "MISS ME!" wraps across space into 2 lines
            tmp.text = "MISS ME!";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.lineCount);
            Assert.AreEqual(52.90f, tmp.fontSize, 0.35f);

            // Control 3: short word + long word ("A SUPERCALI") wraps at space, then shrinks so "SUPERCALI" stays unbroken
            tmp.rectTransform.sizeDelta = new Vector2(160f, 200f);
            tmp.text = "A SUPERCALI";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.lineCount, "'A SUPERCALI' must wrap at the space and keep 'SUPERCALI' unbroken on line 2.");
            Assert.AreEqual(28.20f, tmp.fontSize, 0.35f);

            // Control 4: explicit newline keeps both words unbroken on 2 lines
            tmp.text = "LOOSER!\nWIN!";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.lineCount);
            Assert.AreEqual(35.95f, tmp.fontSize, 0.35f);

            // Control 5: when even fontSizeMin cannot fit a single token on 1 line, AutoSize clamps to fontSizeMin and wraps mid-word
            tmp.rectTransform.sizeDelta = new Vector2(60f, 200f);
            tmp.fontSizeMin = 30f;
            tmp.fontSizeMax = 100f;
            tmp.text = "LOOSER!";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(30f, tmp.fontSize, 0.01f, "When minSize still forces mid-word break, AutoSize must clamp to fontSizeMin.");
            Assert.Greater(tmp.textInfo.lineCount, 1, "At fontSizeMin wider than box, final layout still wraps mid-word.");
        }

        [Test]
        public void GpuPixelReadback_AutoSize_SingleTokenLooser_RendersSingleLineWithoutOrphanPunctuation()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            var font = CreateStandardDynamicFont(atlasSize: 1024, pointSize: 86);
            font.TryAddCharacters("LOOSER!", true);

            var camGo = new GameObject("LooserGpuCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 0.95f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var go3d = new GameObject("LooserSignGpu", typeof(RectTransform));
            m_Created.Add(go3d);
            go3d.transform.position = Vector3.zero;
            go3d.GetComponent<RectTransform>().sizeDelta = new Vector2(1.90f, 1.40f);
            var tmp3d = go3d.AddComponent<TextMeshPro>();
            tmp3d.font = font;
            tmp3d.fontSharedMaterial = font.material;
            tmp3d.color = Color.black;
            tmp3d.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp3d.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp3d.enableAutoSizing = true;
            tmp3d.fontSizeMin = 4f;
            tmp3d.fontSizeMax = 10f;
            tmp3d.textWrappingMode = TextWrappingModes.Normal;
            tmp3d.overflowMode = TextOverflowModes.Overflow;
            tmp3d.text = "LOOSER!";
            tmp3d.ForceMeshUpdate(true, true);

            Assert.AreEqual(1, tmp3d.textInfo.lineCount);

            const int rw = 320;
            const int rh = 160;
            Color32[] px = RenderToPixels(cam, rw, rh, m_Created);

            // Count how many distinct vertical ink bands exist (1 = single-line "LOOSER!", 2 = wrapped "LOOSER\n!").
            int bands = 0;
            bool inBand = false;
            int totalDark = 0;
            for (int y = 0; y < rh; y++)
            {
                int rowDark = 0;
                int row = y * rw;
                for (int x = 0; x < rw; x++)
                {
                    Color32 c = px[row + x];
                    int darkness = 255 - ((c.r + c.g + c.b) / 3);
                    if (darkness > 40) rowDark++;
                }
                totalDark += rowDark;
                if (rowDark > 0 && !inBand)
                {
                    bands++;
                    inBand = true;
                }
                else if (rowDark == 0)
                {
                    inBand = false;
                }
            }

            Assert.Greater(totalDark, 150, "Expected rendered black ink pixels for 'LOOSER!'.");
            Assert.AreEqual(1, bands,
                $"Expected exactly 1 horizontal text row (single-line 'LOOSER!'), found {bands} separate vertical ink bands (orphan punctuation wrap).");
        }

        [Test]
        public void SteadyState_DynamicClearedAtlasAndAutoSize_AllocatesZeroBytes()
        {
            var font = CreateClearedOnBuildDynamicFont(multiAtlasEnabled: true, atlasSize: 512, pointSize: 64);
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "ZeroAllocAutoDyn", font, 200f, 120f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 10f;
            tmp.fontSizeMax = 100f;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.enableKerning = true;
            tmp.text = "LOOSER!";

            // Warm up dynamic atlas population & mesh buffers
            tmp.ForceMeshUpdate(true, true);
            tmp.ForceMeshUpdate(true, true);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++)
                tmp.ForceMeshUpdate(true, false);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated, $"Steady-state AutoSize + dynamic cleared atlas allocated {allocated} B (must be 0 B).");
        }

        [Test]
        public void DynamicAtlas_NonReadableTexture_DoesNotThrow_AndUsesOverflowWhenMultiAtlasEnabled()
        {
            foreach (bool multiAtlas in new[] { false, true })
            {
                foreach (int initialSize in new[] { 1, 512 })
                {
                    var font = CreateStandardDynamicFont(atlasSize: 512, pointSize: 48);
                    font.isMultiAtlasTexturesEnabled = multiAtlas;
                    var nonReadable = new Texture2D(initialSize, initialSize, TextureFormat.Alpha8, false);
                    nonReadable.name = $"NonReadableAtlas_{initialSize}_{multiAtlas}";
                    nonReadable.Apply(false, makeNoLongerReadable: true);
                    Assert.IsFalse(nonReadable.isReadable, "Precondition: texture must be non-readable.");
                    m_Created.Add(nonReadable);

                    font.atlasTextures = new[] { nonReadable };
                    font.atlas = nonReadable;
                    font.material.SetTexture(ShaderUtilities.ID_MainTex, nonReadable);
                    font.ClearFontAssetData(setAtlasSizeToZero: false);

                    Assert.DoesNotThrow(() => font.TryAddCharacters("HOLD", true),
                        $"TryAddCharacters on non-readable {initialSize}x{initialSize} atlas (multiAtlas={multiAtlas}) must not throw.");

                    var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
                    var tmp = CreateTmpUgui(canvas.transform, $"NonReadableTmp_{initialSize}_{multiAtlas}", font, 300f, 100f);
                    tmp.text = "PLAY!";
                    Assert.DoesNotThrow(() => tmp.ForceMeshUpdate(true, true),
                        $"ForceMeshUpdate on non-readable {initialSize}x{initialSize} atlas (multiAtlas={multiAtlas}) must not throw.");

                    if (multiAtlas)
                    {
                        Assert.AreEqual(2, font.atlasTextureCount,
                            $"With multiAtlas=true and non-readable primary {initialSize}x{initialSize} atlas, should allocate a readable overflow atlas.");
                        Assert.IsTrue(font.atlasTextures[1].isReadable, "Allocated overflow atlas must be readable.");
                        AssertAtlasBackgroundIsTransparentAndGlyphsPopulated(font, font.atlasTextures[1], "HOLD", expectedAtlasIndex: 1);
                    }
                    else
                    {
                        Assert.AreEqual(1, font.atlasTextureCount,
                            "With multiAtlas=false and non-readable primary atlas, must not create extra atlases or throw.");
                    }

                    UnityEngine.Object.DestroyImmediate(canvas);
                }
            }
        }
    }
}
