// Clean-room Unbound UGUI/TMP kerning, boldSpacing & AutoSize regression tests (MIT License)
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
    public class TextMeshProKerningAndAutoSizeRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();
        private TMP_FontAsset m_FontAsset;
        private Font m_SourceFont;
        private Material m_SdfMaterial;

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

            m_FontAsset = CreateDynamicFont(m_SourceFont, getFeatures: true);
            m_FontAsset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .!?", true);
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
            m_FontAsset = null;
            m_SdfMaterial = null;
            m_SourceFont = null;
        }

        private TMP_FontAsset CreateDynamicFont(Font source, bool getFeatures)
        {
            var fa = TMP_FontAsset.CreateFontAsset(
                source,
                86,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true
            );
            Assert.IsNotNull(fa, "TMP_FontAsset.CreateFontAsset returned null");
            fa.getFontFeatures = getFeatures;
            fa.normalStyle = 0f;
            fa.boldStyle = 0.75f;
            fa.normalSpacingOffset = 0f;
            fa.boldSpacing = 7f;
            m_Created.Add(fa);
            if (fa.atlasTexture != null)
                m_Created.Add(fa.atlasTexture);

            Shader sdfShader = Shader.Find("TextMeshPro/Mobile/Distance Field")
                               ?? Shader.Find("TextMeshPro/Distance Field");
            if (sdfShader != null)
            {
                var mat = new Material(sdfShader);
                if (fa.atlasTexture != null)
                    mat.SetTexture(ShaderUtilities.ID_MainTex, fa.atlasTexture);
                if (mat.HasProperty(ShaderUtilities.ID_GradientScale))
                    mat.SetFloat(ShaderUtilities.ID_GradientScale, 10f);
                if (mat.HasProperty(ShaderUtilities.ID_ScaleRatio_A))
                    mat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 0.9f);
                if (mat.HasProperty(ShaderUtilities.ID_WeightNormal))
                    mat.SetFloat(ShaderUtilities.ID_WeightNormal, 0f);
                if (mat.HasProperty(ShaderUtilities.ID_WeightBold))
                    mat.SetFloat(ShaderUtilities.ID_WeightBold, 0.75f);
                if (mat.HasProperty(ShaderUtilities.ID_FaceColor))
                    mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
                fa.material = mat;
                m_SdfMaterial = mat;
                m_Created.Add(mat);
            }
            else if (fa.material != null)
            {
                m_Created.Add(fa.material);
            }
            return fa;
        }

        private GameObject CreateCanvas(RenderMode mode, float w = 800f, float h = 600f)
        {
            var go = new GameObject("TmpKernCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(go);
            go.GetComponent<Canvas>().renderMode = mode;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            return go;
        }

        private TextMeshProUGUI CreateTmpUgui(Transform parent, string name, float width, float height, TMP_FontAsset font = null)
        {
            var useFont = font ?? m_FontAsset;
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = useFont;
            tmp.fontSharedMaterial = useFont.material;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Top;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.color = Color.black;
            return tmp;
        }

        [Test]
        public void EnableKerning_SyncsWithFontFeaturesList()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "KernFeatureSync", 400f, 120f);

            // Default in Unity 6000.0 TMP has OTL_FeatureTag.kern active
            Assert.IsTrue(tmp.enableKerning, "enableKerning should default to true when OTL_FeatureTag.kern is active.");
            Assert.IsTrue(tmp.fontFeatures != null && tmp.fontFeatures.Contains(OTL_FeatureTag.kern));

            tmp.enableKerning = false;
            Assert.IsFalse(tmp.enableKerning);
            Assert.IsFalse(tmp.fontFeatures.Contains(OTL_FeatureTag.kern));

            tmp.enableKerning = true;
            Assert.IsTrue(tmp.enableKerning);
            Assert.IsTrue(tmp.fontFeatures.Contains(OTL_FeatureTag.kern));

            // Removing kern directly via fontFeatures disables kerning
            tmp.fontFeatures.Remove(OTL_FeatureTag.kern);
            Assert.IsFalse(tmp.enableKerning);
        }

        [Test]
        public void TryAddCharacters_RespectsIncludeFontFeaturesFlag_EvenWhenGetFontFeaturesIsTrue()
        {
            var fa = CreateDynamicFont(m_SourceFont, getFeatures: true);
            Assert.IsTrue(fa.getFontFeatures);
            Assert.AreEqual(0, fa.fontFeatureTable.glyphPairAdjustmentRecords.Count);

            // Control 1: includeFontFeatures=false must not fetch kerning records even on a default getFontFeatures=true asset
            Assert.IsTrue(fa.TryAddCharacters("AV", false));
            Assert.AreEqual(0, fa.fontFeatureTable.glyphPairAdjustmentRecords.Count,
                "TryAddCharacters(..., includeFontFeatures: false) must leave glyphPairAdjustmentRecords empty.");

            // Control 2: includeFontFeatures=true fetches OpenType kerning records for newly added glyphs
            Assert.IsTrue(fa.TryAddCharacters("TA", true));
            Assert.Greater(fa.fontFeatureTable.glyphPairAdjustmentRecords.Count, 0,
                "TryAddCharacters(..., includeFontFeatures: true) must populate glyphPairAdjustmentRecords.");
        }

        [Test]
        public void RealFontKerningPairs_MatchUnity6000Oracle_WithinPointZeroOnePx()
        {
            Assert.IsNotNull(m_FontAsset.fontFeatureTable);
            Assert.IsNotNull(m_FontAsset.fontFeatureTable.glyphPairAdjustmentRecords);
            Assert.Greater(m_FontAsset.fontFeatureTable.glyphPairAdjustmentRecords.Count, 10,
                "Dynamic Liberation Sans font asset must populate OpenType kerning pairs when getFontFeatures=true.");

            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "RealKernPairs", 400f, 120f);
            tmp.fontSize = 36f;
            tmp.fontStyle = FontStyles.Normal;

            // Measured Unity 6000.0.71f1 oracle on Liberation Sans (pointSize=86, fontSize=36, rect=[-200,+200]):
            var cases = new (string Text, float NoKernOrig1, float KernOrig1, float NoKernAdv1, float KernAdv1)[]
            {
                ("AV", -175.9891f, -178.6610f, -151.9782f, -154.6501f),
                ("TA", -178.0102f, -180.6821f, -153.9993f, -156.6711f),
                ("WA", -166.0211f, -167.3570f, -142.0102f, -143.3461f),
                ("To", -178.0102f, -182.0004f, -157.9891f, -161.9793f),
                ("LO", -179.9789f, -179.9789f, -151.9782f, -151.9782f),
                ("AD", -175.9891f, -175.9891f, -149.9898f, -149.9898f),
            };

            foreach (var c in cases)
            {
                tmp.text = c.Text;

                tmp.enableKerning = false;
                tmp.ForceMeshUpdate(true, true);
                Assert.AreEqual(c.NoKernOrig1, tmp.textInfo.characterInfo[1].origin, 0.01f, $"{c.Text} nokern char[1].origin");
                Assert.AreEqual(c.NoKernAdv1, tmp.textInfo.characterInfo[1].xAdvance, 0.01f, $"{c.Text} nokern char[1].xAdvance");

                tmp.enableKerning = true;
                tmp.ForceMeshUpdate(true, true);
                Assert.AreEqual(c.KernOrig1, tmp.textInfo.characterInfo[1].origin, 0.01f, $"{c.Text} kern char[1].origin");
                Assert.AreEqual(c.KernAdv1, tmp.textInfo.characterInfo[1].xAdvance, 0.01f, $"{c.Text} kern char[1].xAdvance");
            }

            // Control: kerning materially narrows "AV" and "To" when toggled on vs off
            tmp.text = "AV";
            tmp.enableKerning = false;
            tmp.ForceMeshUpdate(true, true);
            float avNoKernW = tmp.GetPreferredValues().x;
            tmp.enableKerning = true;
            tmp.ForceMeshUpdate(true, true);
            float avKernW = tmp.GetPreferredValues().x;
            Assert.Less(avKernW, avNoKernW - 2.5f, "Enabling kerning must narrow 'AV' by ~2.67 px at 36pt.");
        }

        [Test]
        public void BoldUpperCase_AutoSize_And_BoldSpacing_MatchUnity6000Oracle()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "BoldAutoSize", 200f, 60f);

            // 1. Bold + normalSpacingOffset + characterSpacing + kerning at fixed 36pt ("AV")
            tmp.rectTransform.sizeDelta = new Vector2(400f, 120f);
            tmp.enableAutoSizing = false;
            tmp.fontSize = 36f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableKerning = true;
            m_FontAsset.normalSpacingOffset = 3f;
            m_FontAsset.boldSpacing = 15f;
            tmp.characterSpacing = 5f;
            tmp.text = "AV";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(-170.3810f, tmp.textInfo.characterInfo[0].xAdvance, 0.01f, "AV bold+ns3+bs15+cs5+kern char[0].xAdvance");
            Assert.AreEqual(-138.0901f, tmp.textInfo.characterInfo[1].xAdvance, 0.01f, "AV bold+ns3+bs15+cs5+kern char[1].xAdvance");

            // Restore defaults
            m_FontAsset.normalSpacingOffset = 0f;
            m_FontAsset.boldSpacing = 7f;
            tmp.characterSpacing = 0f;

            // 2. AutoSize + Bold | UpperCase + Kerning matrix (measured Unity 6000.0.71f1 oracle)
            var autoCases = new (string Text, float RectW, float RectH, FontStyles Style, bool Kern, TextWrappingModes Wrap, float ExpectedFs, float ExpectedLastOrig)[]
            {
                ("LOADING", 250f, 180f, FontStyles.Normal, true, TextWrappingModes.NoWrap, 55.50f, 81.63263f),
                ("LOADING", 250f, 180f, FontStyles.Bold, true, TextWrappingModes.NoWrap, 50.80f, 85.47002f),
                ("Loading", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, true, TextWrappingModes.NoWrap, 40.60f, 68.21028f),
                ("Loading", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, true, TextWrappingModes.Normal, 40.60f, 68.21028f),
                ("LOADING", 180f, 40f, FontStyles.Bold, true, TextWrappingModes.NoWrap, 35.80f, 58.32333f),
                ("AVAVAV", 180f, 60f, FontStyles.Bold, false, TextWrappingModes.NoWrap, 41.35f, 62.36844f),
                ("AVAVAV", 180f, 60f, FontStyles.Bold, true, TextWrappingModes.NoWrap, 45.20f, 59.78168f),
                ("PLAY", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, false, TextWrappingModes.NoWrap, 53.70f, 12.77429f),
                ("PLAY", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, true, TextWrappingModes.NoWrap, 53.70f, 8.78874f),
                ("START", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, false, TextWrappingModes.NoWrap, 53.70f, 58.25226f),
                ("START", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, true, TextWrappingModes.NoWrap, 53.70f, 53.29655f),
                ("WAVE", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, false, TextWrappingModes.NoWrap, 53.70f, 33.59476f),
                ("WAVE", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, true, TextWrappingModes.NoWrap, 53.70f, 27.61644f),
                ("AVATAR", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, false, TextWrappingModes.NoWrap, 45.95f, 66.73907f),
                ("AVATAR", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, true, TextWrappingModes.NoWrap, 49.30f, 64.25928f),
                ("TAP TO PLAY", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, false, TextWrappingModes.NoWrap, 27.95f, 81.09001f),
                ("TAP TO PLAY", 200f, 60f, FontStyles.Bold | FontStyles.UpperCase, true, TextWrappingModes.NoWrap, 28.80f, 80.76126f),
            };

            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 96f;

            foreach (var c in autoCases)
            {
                tmp.rectTransform.sizeDelta = new Vector2(c.RectW, c.RectH);
                tmp.fontStyle = c.Style;
                tmp.enableKerning = c.Kern;
                tmp.textWrappingMode = c.Wrap;
                tmp.text = c.Text;
                tmp.ForceMeshUpdate(true, true);

                Assert.AreEqual(c.ExpectedFs, tmp.fontSize, 0.01f,
                    $"AutoSize fontSize mismatch for '{c.Text}' style={c.Style} kern={c.Kern}");
                int lastIdx = tmp.textInfo.characterCount - 1;
                Assert.AreEqual(c.ExpectedLastOrig, tmp.textInfo.characterInfo[lastIdx].origin, 0.01f,
                    $"AutoSize last char origin mismatch for '{c.Text}' style={c.Style} kern={c.Kern}");
            }

            // 3. Center + Capline with AutoSize + Bold | UpperCase (Unity 6000.0.71f1: orig[0] = -99.89439)
            tmp.rectTransform.sizeDelta = new Vector2(200f, 60f);
            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tmp.enableKerning = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
            tmp.text = "Loading";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(40.60f, tmp.fontSize, 0.01f);
            Assert.AreEqual(-99.89439f, tmp.textInfo.characterInfo[0].origin, 0.01f, "Centered AutoSize Bold|UpperCase origin[0]");
            Assert.AreEqual(102.7365f, tmp.textInfo.characterInfo[6].xAdvance, 0.01f, "Centered AutoSize Bold|UpperCase xAdvance[6]");
        }

        [Test]
        public void SyntheticGlyphPairAdjustment_AllFourValueRecordFields_FaceScale_And_CacheInvalidation()
        {
            var synthFont = CreateDynamicFont(m_SourceFont, getFeatures: false);
            synthFont.TryAddCharacters("AV", false);
            synthFont.fontFeatureTable.glyphPairAdjustmentRecords.Clear();

            uint gA = synthFont.characterLookupTable['A'].glyphIndex;
            uint gV = synthFont.characterLookupTable['V'].glyphIndex;

            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "SynthKern", 400f, 120f, synthFont);
            tmp.fontSize = 86f; // 1:1 with sampling pointSize=86
            tmp.fontStyle = FontStyles.Normal;
            tmp.enableAutoSizing = false;
            tmp.text = "AVA";

            // Baseline without kerning
            synthFont.fontFeatureTable.glyphPairAdjustmentRecords.Add(new GlyphPairAdjustmentRecord(
                new GlyphAdjustmentRecord(gA, new GlyphValueRecord(4f, 2f, -10f, 0f)),
                new GlyphAdjustmentRecord(gV, new GlyphValueRecord(-5f, 3f, -6f, 0f))));
            synthFont.ReadFontAssetDefinition();

            tmp.enableKerning = false;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(-200.0000f, tmp.textInfo.characterInfo[0].origin, 0.01f);
            Assert.AreEqual(-142.6406f, tmp.textInfo.characterInfo[0].xAdvance, 0.01f);
            Assert.AreEqual(-142.6406f, tmp.textInfo.characterInfo[1].origin, 0.01f);
            Assert.AreEqual(-85.28125f, tmp.textInfo.characterInfo[1].xAdvance, 0.01f);
            Assert.AreEqual(-27.92188f, tmp.textInfo.characterInfo[2].xAdvance, 0.01f);

            // Both first & second xPlacement, yPlacement, xAdvance active (matches Unity 6000.0.71f1 SYNTH [both_nonZero])
            tmp.enableKerning = true;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(-196.0000f, tmp.textInfo.characterInfo[0].origin, 0.01f, "first.xPlacement (+4)");
            Assert.AreEqual(-152.6406f, tmp.textInfo.characterInfo[0].xAdvance, 0.01f, "first.xAdvance (-10)");
            Assert.AreEqual(-157.6406f, tmp.textInfo.characterInfo[1].origin, 0.01f, "second.xPlacement (-5)");
            Assert.AreEqual(-101.2813f, tmp.textInfo.characterInfo[1].xAdvance, 0.01f, "second.xAdvance (-6)");
            Assert.AreEqual(-101.2813f, tmp.textInfo.characterInfo[2].origin, 0.01f, "char[2].origin");
            Assert.AreEqual(-43.92188f, tmp.textInfo.characterInfo[2].xAdvance, 0.01f, "char[2].xAdvance");
            // yPlacement: char[1] (+3) sits 1.0 higher than char[0] (+2), which sits 2.0 higher than char[2] (0)
            float y0 = tmp.textInfo.characterInfo[0].bottomLeft.y;
            float y1 = tmp.textInfo.characterInfo[1].bottomLeft.y;
            float y2 = tmp.textInfo.characterInfo[2].bottomLeft.y;
            Assert.AreEqual(2.0f, y0 - y2, 0.01f, "first.yPlacement (+2) relative to unshifted glyph");
            Assert.AreEqual(3.0f, y1 - y2, 0.01f, "second.yPlacement (+3) relative to unshifted glyph");

            // faceInfo.scale = 0.8f: kerning scales by faceInfo.scale, boldSpacing stays unscaled by faceInfo.scale
            synthFont.fontFeatureTable.glyphPairAdjustmentRecords.Clear();
            synthFont.fontFeatureTable.glyphPairAdjustmentRecords.Add(new GlyphPairAdjustmentRecord(
                new GlyphAdjustmentRecord(gA, new GlyphValueRecord(0f, 0f, -10f, 0f)),
                new GlyphAdjustmentRecord(gV, default)));
            synthFont.ReadFontAssetDefinition();

            var fiOrig = synthFont.faceInfo;
            var fiScaled = fiOrig;
            fiScaled.scale = 0.8f;
            synthFont.faceInfo = fiScaled;
            tmp.text = "AV";
            tmp.fontStyle = FontStyles.Bold;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(-156.0925f, tmp.textInfo.characterInfo[0].xAdvance, 0.01f, "scale=0.8 bold+kern char[0].xAdvance");
            Assert.AreEqual(-104.1850f, tmp.textInfo.characterInfo[1].xAdvance, 0.01f, "scale=0.8 bold+kern char[1].xAdvance");
            synthFont.faceInfo = fiOrig;

            // Cache invalidation: clearing glyphPairAdjustmentRecords without ReadFontAssetDefinition immediately drops kerning
            synthFont.fontFeatureTable.glyphPairAdjustmentRecords.Clear();
            tmp.fontStyle = FontStyles.Normal;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(-142.6406f, tmp.textInfo.characterInfo[0].xAdvance, 0.01f, "Cleared feature table must invalidate lookup cache.");

            // SortGlyphPairAdjustmentRecords sorts by (firstGlyphIndex, secondGlyphIndex)
            synthFont.fontFeatureTable.glyphPairAdjustmentRecords.Add(new GlyphPairAdjustmentRecord(
                new GlyphAdjustmentRecord(gV, default), new GlyphAdjustmentRecord(gA, default)));
            synthFont.fontFeatureTable.glyphPairAdjustmentRecords.Add(new GlyphPairAdjustmentRecord(
                new GlyphAdjustmentRecord(gA, default), new GlyphAdjustmentRecord(gV, default)));
            synthFont.fontFeatureTable.SortGlyphPairAdjustmentRecords();
            Assert.AreEqual(gA, synthFont.fontFeatureTable.glyphPairAdjustmentRecords[0].firstAdjustmentRecord.glyphIndex);
            Assert.AreEqual(gV, synthFont.fontFeatureTable.glyphPairAdjustmentRecords[1].firstAdjustmentRecord.glyphIndex);
        }

        [Test]
        public void SteadyState_KerningAndAutoSizeLayout_AllocatesZeroBytes()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "ZeroAllocKern", 200f, 60f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 96f;
            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tmp.enableKerning = true;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Geometry;
            tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
            tmp.text = "TAP TO PLAY";

            // Warm up dynamic atlas, kerning lookup dictionary, and mesh buffers
            tmp.ForceMeshUpdate(true, true);
            tmp.ForceMeshUpdate(true, true);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++)
                tmp.ForceMeshUpdate(true, false);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated, $"Steady-state kerning + AutoSize layout allocated {allocated} B (must be 0 B).");
        }

        [UnityTest]
        public IEnumerator PlayMode_KerningAndBoldControls_UpdateLayoutAndInkWidth()
        {
            var canvasGo = CreateCanvas(RenderMode.WorldSpace, 400f, 200f);
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;

            var tmp = CreateTmpUgui(canvasGo.transform, "PlayModeKern", 200f, 60f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 96f;
            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tmp.enableKerning = true;
            tmp.text = "START";

            yield return null;
            tmp.ForceMeshUpdate(true, true);
            float boldKernLastOrig = tmp.textInfo.characterInfo[4].origin;
            Assert.AreEqual(53.29655f, boldKernLastOrig, 0.01f, "PlayMode START Bold|UpperCase kern=true");

            // Control 1: disable kerning -> widens by ~4.96 px
            tmp.enableKerning = false;
            yield return null;
            tmp.ForceMeshUpdate(true, true);
            float boldNoKernLastOrig = tmp.textInfo.characterInfo[4].origin;
            Assert.AreEqual(58.25226f, boldNoKernLastOrig, 0.01f, "PlayMode START Bold|UpperCase kern=false");
            Assert.Greater(boldNoKernLastOrig - boldKernLastOrig, 4.5f, "Toggling enableKerning off must widen 'START' by ~4.96 px.");

            // Control 2: disable Bold -> narrows because boldSpacing is removed
            tmp.enableKerning = true;
            tmp.fontStyle = FontStyles.UpperCase;
            yield return null;
            tmp.ForceMeshUpdate(true, true);
            float normalKernLastOrig = tmp.textInfo.characterInfo[4].origin;
            Assert.Less(normalKernLastOrig, boldKernLastOrig - 10f, "Toggling FontStyles.Bold off must remove boldSpacing.");
        }

        [Test]
        public void GpuReadback_KerningEnabledVsDisabled_NarrowsRenderedInkSpan()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            var camGo = new GameObject("TmpKernGpuCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = CreateCanvas(RenderMode.WorldSpace, 400f, 200f);
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<Canvas>().worldCamera = cam;

            var tmp = CreateTmpUgui(canvasGo.transform, "GpuKernText", 200f, 60f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 96f;
            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = Color.black;
            tmp.text = "START";

            var rt = new RenderTexture(400, 200, 16, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(400, 200, TextureFormat.RGBA32, false);
            m_Created.Add(rt);
            m_Created.Add(tex);

            int MeasureInkSpanX()
            {
                Canvas.ForceUpdateCanvases();
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply(false, false);
                RenderTexture.active = prev;
                cam.targetTexture = null;

                Color32[] pixels = tex.GetPixels32();
                int minX = rt.width;
                int maxX = -1;
                for (int y = 0; y < rt.height; y++)
                {
                    for (int x = 0; x < rt.width; x++)
                    {
                        Color32 c = pixels[y * rt.width + x];
                        int darkness = 255 - ((c.r + c.g + c.b) / 3);
                        if (darkness > 20)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                        }
                    }
                }
                Assert.Greater(maxX, minX, "Expected rendered dark text ink pixels in GPU readback.");
                return maxX - minX;
            }

            tmp.enableKerning = false;
            tmp.ForceMeshUpdate(true, true);
            int spanNoKern = MeasureInkSpanX();

            tmp.enableKerning = true;
            tmp.ForceMeshUpdate(true, true);
            int spanKern = MeasureInkSpanX();

            int narrowingPx = spanNoKern - spanKern;
            Assert.That(narrowingPx, Is.InRange(3, 7),
                $"GPU ink span for Bold|UpperCase 'START' must narrow by ~5 px with kerning enabled (noKern={spanNoKern}px, kern={spanKern}px, delta={narrowingPx}px).");
        }
    }
}
