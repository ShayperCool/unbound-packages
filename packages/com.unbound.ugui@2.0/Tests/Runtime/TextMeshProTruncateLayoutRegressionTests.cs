// Clean-room Unbound TMP Truncate/Ellipsis horizontal boundary tolerance and
// GetPreferredValues rounding regression tests inside HorizontalLayoutGroup (MIT License)
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class TextMeshProTruncateLayoutRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            ShaderUtilities.GetShaderPropertyIDs();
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
        }

        private static void SetField(object target, string fieldName, object value)
        {
            Type t = target.GetType();
            while (t != null)
            {
                var fi = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (fi != null)
                {
                    fi.SetValue(target, value);
                    return;
                }
                t = t.BaseType;
            }
            Assert.Fail($"Expected field '{fieldName}' on {target.GetType().Name}");
        }

        private TMP_FontAsset CreateFontShell(string name, int pointSize, float lineHeight, float ascent, float cap, float descent)
        {
            const int atlasSize = 128;
            var atlas = new Texture2D(atlasSize, atlasSize, TextureFormat.Alpha8, false);
            atlas.name = name + "_Atlas";
            m_Created.Add(atlas);

            Shader shader = Shader.Find("TextMeshPro/Mobile/Distance Field")
                ?? Shader.Find("TextMeshPro/Distance Field")
                ?? Shader.Find("UI/Default");
            Assert.IsNotNull(shader, "A TMP or UI shader must be available.");

            var mat = new Material(shader);
            mat.name = name + "_Mat";
            mat.SetTexture(ShaderUtilities.ID_MainTex, atlas);
            if (mat.HasProperty(ShaderUtilities.ID_TextureWidth)) mat.SetFloat(ShaderUtilities.ID_TextureWidth, atlasSize);
            if (mat.HasProperty(ShaderUtilities.ID_TextureHeight)) mat.SetFloat(ShaderUtilities.ID_TextureHeight, atlasSize);
            if (mat.HasProperty(ShaderUtilities.ID_GradientScale)) mat.SetFloat(ShaderUtilities.ID_GradientScale, 6f);
            if (mat.HasProperty(ShaderUtilities.ID_ScaleRatio_A)) mat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 1f);
            m_Created.Add(mat);

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = name;
            m_Created.Add(fa);

            fa.atlasTextures = new[] { atlas };
            SetField(fa, "m_AtlasTextureIndex", 0);
            SetField(fa, "m_AtlasWidth", atlasSize);
            SetField(fa, "m_AtlasHeight", atlasSize);
            SetField(fa, "m_AtlasPadding", 5);
            fa.material = mat;
            fa.faceInfo = new FaceInfo
            {
                familyName = name,
                pointSize = pointSize,
                scale = 1f,
                lineHeight = lineHeight,
                ascentLine = ascent,
                capLine = cap,
                meanLine = cap * 0.75f,
                baseline = 0f,
                descentLine = descent,
            };
            fa.normalStyle = 0f;
            fa.normalSpacingOffset = 0f;
            fa.boldStyle = 0.75f;
            fa.boldSpacing = 7f;
            if (fa.fontFeatureTable == null)
                SetField(fa, "m_FontFeatureTable", new TMP_FontFeatureTable());
            return fa;
        }

        private static void AddGlyph(TMP_FontAsset fa, char ch, uint glyphIndex, float w, float h, float bx, float by, float adv)
        {
            var g = new Glyph(glyphIndex, new GlyphMetrics(w, h, bx, by, adv), new GlyphRect(10, 10, 40, 40), 1f, 0);
            fa.glyphTable.Add(g);
            fa.characterTable.Add(new TMP_Character(ch, fa, g));
        }

        private static void AddKernPair(TMP_FontAsset fa, uint firstGlyph, uint secondGlyph, float firstXAdvance)
        {
            fa.fontFeatureTable.glyphPairAdjustmentRecords.Add(new GlyphPairAdjustmentRecord(
                new GlyphAdjustmentRecord(firstGlyph, new GlyphValueRecord(0f, 0f, firstXAdvance, 0f)),
                new GlyphAdjustmentRecord(secondGlyph, new GlyphValueRecord(0f, 0f, 0f, 0f))));
        }

        private TMP_FontAsset CreateFractionalScale67Font()
        {
            // PointSize=67 rendered at fontSize=32 produces non-terminating binary fractional advances
            // where float32 (preferredWidth - margin.x - margin.z) loses 1 ULP without proper rounding/epsilon.
            var fa = CreateFontShell("Frac67", 67, 81.673f, 64.856f, 47f, -16.817f);
            AddGlyph(fa, 'G', 110u, 44.21875f, 47f, 2.953125f, 47f, 51.71875f);
            AddGlyph(fa, 'e', 653u, 36.578125f, 36f, 2.546875f, 36f, 41.671875f);
            AddGlyph(fa, 'n', 780u, 35.234375f, 36f, 5.5f, 36f, 45.890625f);
            AddGlyph(fa, 'r', 845u, 20.703125f, 36f, 5.5f, 36f, 28.140625f);
            AddGlyph(fa, 'a', 580u, 32.484375f, 36f, 2.953125f, 36f, 40.671875f);
            AddGlyph(fa, 'l', 757u, 8.375f, 47f, 5.5f, 47f, 19.359375f);
            AddGlyph(fa, 'A', 1u, 50.84375f, 47f, -0.328125f, 47f, 50.1875f);
            AddGlyph(fa, 'i', 719u, 10.71875f, 47f, 4.34375f, 47f, 19.359375f);
            AddGlyph(fa, 'm', 774u, 59.828125f, 36f, 5.5f, 36f, 70.546875f);
            AddGlyph(fa, 's', 859u, 31.359375f, 36f, 1.40625f, 36f, 34.5f);
            AddGlyph(fa, 'M', 183u, 51.328125f, 47f, 6.296875f, 47f, 63.984375f);
            AddGlyph(fa, 'g', 691u, 38.453125f, 36f, 2.546875f, 36f, 46.5f);
            AddGlyph(fa, 'c', 626u, 34.640625f, 36f, 2.546875f, 36f, 38.921875f);
            AddGlyph(fa, '&', 2321u, 43.34375f, 47f, 2.75f, 47f, 47.296875f);
            AddGlyph(fa, 'y', 937u, 40.140625f, 36f, -1.140625f, 36f, 38.71875f);
            AddGlyph(fa, 't', 873u, 26.265625f, 45f, 0.734375f, 45f, 28.40625f);
            AddGlyph(fa, 'H', 111u, 40f, 47f, 5f, 47f, 48f);
            AddGlyph(fa, '.', 46u, 8f, 8f, 2f, 8f, 12f);
            AddGlyph(fa, '\u2026', 8230u, 30f, 8f, 2f, 8f, 36f);

            AddKernPair(fa, 780u, 653u, 0.067f);
            AddKernPair(fa, 845u, 580u, -2.881f);
            AddKernPair(fa, 580u, 691u, 0.067f);
            AddKernPair(fa, 626u, 2321u, -1.34f);
            AddKernPair(fa, 937u, 859u, -0.469f);
            AddKernPair(fa, 873u, 653u, -1.2060001f);

            fa.ReadFontAssetDefinition();
            return fa;
        }

        private TMP_FontAsset CreateExactScale50Font()
        {
            var fa = CreateFontShell("Exact50", 50, 60f, 45f, 35f, -15f);
            AddGlyph(fa, 'A', 1u, 40f, 40f, 5f, 40f, 50f);
            AddGlyph(fa, 'B', 2u, 40f, 40f, 5f, 40f, 50.0001f);
            AddGlyph(fa, 'D', 4u, 40f, 40f, 5f, 40f, 50.00999f);
            AddGlyph(fa, 'F', 6u, 40f, 40f, 5f, 40f, 50.0101f);
            AddGlyph(fa, ' ', 32u, 0f, 0f, 0f, 0f, 20f);
            AddGlyph(fa, '.', 46u, 8f, 8f, 2f, 8f, 12f);
            AddGlyph(fa, '\u2026', 8230u, 30f, 8f, 2f, 8f, 36f);
            fa.ReadFontAssetDefinition();
            return fa;
        }

        private static string CollectVisibleText(TMP_Text tmp)
        {
            var ti = tmp.textInfo;
            char[] buf = new char[ti.characterCount];
            int n = 0;
            for (int i = 0; i < ti.characterCount; i++)
            {
                if (ti.characterInfo[i].isVisible)
                    buf[n++] = ti.characterInfo[i].character;
            }
            return new string(buf, 0, n);
        }

        [Test]
        public void HorizontalLayoutGroup_NoWrapTruncateWithMargins_RendersAllGlyphsWithoutClippingLastChar()
        {
            var font = CreateFractionalScale67Font();

            var canvasGo = new GameObject("Canvas_TruncateLayout", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1080f, 2400f);

            var tabsGo = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            tabsGo.transform.SetParent(canvasGo.transform, false);
            var barLayout = tabsGo.GetComponent<HorizontalLayoutGroup>();
            barLayout.childControlWidth = true;
            barLayout.childControlHeight = true;
            barLayout.childForceExpandWidth = false;
            barLayout.childForceExpandHeight = false;
            var csf = tabsGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            var tabsRt = tabsGo.GetComponent<RectTransform>();
            tabsRt.sizeDelta = new Vector2(0f, 68f);

            string[] labels = { "General", "Animals", "Magic&Mystery", "Hi" };
            float[] expectedPreferredWidths = { 243.20f, 249.98f, 368.15f, 148.18f };
            var tmps = new TextMeshProUGUI[labels.Length];

            for (int i = 0; i < labels.Length; i++)
            {
                var tabGo = new GameObject("Tab_" + labels[i], typeof(RectTransform), typeof(HorizontalLayoutGroup));
                tabGo.transform.SetParent(tabsGo.transform, false);
                var tabLayout = tabGo.GetComponent<HorizontalLayoutGroup>();
                tabLayout.childControlWidth = true;
                tabLayout.childControlHeight = true;
                tabLayout.childForceExpandWidth = true;
                tabLayout.childForceExpandHeight = true;

                var lblGo = new GameObject("ButtonLabel_" + labels[i], typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
                lblGo.transform.SetParent(tabGo.transform, false);
                var le = lblGo.GetComponent<LayoutElement>();
                le.minWidth = 168f;
                le.preferredWidth = -1f;

                var tmp = lblGo.GetComponent<TextMeshProUGUI>();
                tmp.font = font;
                tmp.fontSharedMaterial = font.material;
                tmp.fontSize = 32f;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Truncate;
                tmp.margin = new Vector4(58f, 3f, 58f, 10.47f);
                tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
                tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
                tmp.enableKerning = true;
                tmp.text = labels[i];
                tmps[i] = tmp;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(tabsRt);

            for (int i = 0; i < labels.Length; i++)
            {
                var tmp = tmps[i];
                tmp.ForceMeshUpdate(true, true);

                Assert.AreEqual(expectedPreferredWidths[i], tmp.preferredWidth, 1e-4f,
                    $"Label '{labels[i]}' preferredWidth should match Unity 6000.0.71f1 0.01-step ceiling.");
                Assert.IsFalse(tmp.isTextTruncated,
                    $"Label '{labels[i]}' inside HorizontalLayoutGroup must NOT truncate its final glyph (rectW={tmp.rectTransform.rect.width:F6}, prefW={tmp.preferredWidth:F6}).");
                Assert.AreEqual(-1, tmp.firstOverflowCharacterIndex,
                    $"Label '{labels[i]}' must have no overflow index.");
                Assert.AreEqual(labels[i], CollectVisibleText(tmp),
                    $"Label '{labels[i]}' must render every character.");
                Assert.AreEqual(labels[i].Length * 4, tmp.textInfo.meshInfo[0].vertexCount,
                    $"Label '{labels[i]}' must emit 4 vertices per visible glyph.");
            }

            // Short label "Hi" (preferredWidth < minWidth) must respect LayoutElement.minWidth = 168.
            Assert.AreEqual(168f, tmps[3].rectTransform.rect.width, 1e-3f,
                "Short label width must be clamped up to LayoutElement.minWidth = 168.");
        }

        [Test]
        public void TruncateAndEllipsis_DirectRawWidthWithFloat32MarginLoss_DoesNotClipFinalGlyph()
        {
            var font = CreateFractionalScale67Font();

            var canvasGo = new GameObject("Canvas_RawWidth", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var go = new GameObject("RawWidthLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvasGo.transform, false);

            var styleSheet = ScriptableObject.CreateInstance<TMP_StyleSheet>();
            m_Created.Add(styleSheet);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
            tmp.styleSheet = styleSheet;
            tmp.fontSize = 32f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.margin = new Vector4(58f, 3f, 58f, 10.47f);
            tmp.enableKerning = true;

            // Raw unrounded line widths measured on Frac67 at fontSize=32:
            // (raw + 58f + 58f) - 58f - 58f loses 1 ULP (~1.5e-5f) in float32.
            (string text, float rawWidth)[] cases =
            {
                ("General", 127.193306f),
                ("Magic&Mystery", 252.144241f),
            };

            foreach (var mode in new[] { TextOverflowModes.Truncate, TextOverflowModes.Ellipsis })
            {
                tmp.overflowMode = mode;
                foreach (var c in cases)
                {
                    tmp.text = c.text;
                    float exactRectW = c.rawWidth + tmp.margin.x + tmp.margin.z;
                    tmp.rectTransform.sizeDelta = new Vector2(exactRectW, 68f);
                    tmp.ForceMeshUpdate(true, true);

                    Assert.IsFalse(tmp.isTextTruncated,
                        $"Mode={mode} text='{c.text}' at exact unrounded rawWidth+margins ({exactRectW:F6}) must not clip due to float32 subtraction loss.");
                    Assert.AreEqual(c.text, CollectVisibleText(tmp),
                        $"Mode={mode} text='{c.text}' must render all glyphs at exact rawWidth+margins.");
                }
            }

            // Same tolerance applies to word-wrapping so exact raw width stays on a single line.
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.text = "General";
            tmp.rectTransform.sizeDelta = new Vector2(127.193306f + 116f, 200f);
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, tmp.textInfo.lineCount,
                "Normal wrapping at exact rawWidth+margins must stay on 1 line despite float32 margin loss.");
        }

        [Test]
        public void TruncateAndEllipsis_GenuineOverflowInNarrowerFixedRect_StillTruncates()
        {
            var font = CreateFractionalScale67Font();

            var canvasGo = new GameObject("Canvas_NarrowControl", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var go = new GameObject("NarrowLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvasGo.transform, false);

            var styleSheet = ScriptableObject.CreateInstance<TMP_StyleSheet>();
            m_Created.Add(styleSheet);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
            tmp.styleSheet = styleSheet;
            tmp.fontSize = 32f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.margin = new Vector4(58f, 3f, 58f, 10.47f);
            tmp.enableKerning = true;

            // Control 1: Truncate with a genuinely narrower fixed-width rect clips trailing characters.
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.text = "General"; // raw inner width = 127.1933f -> full rectW = 243.1933f
            tmp.rectTransform.sizeDelta = new Vector2(243.19f, 68f); // inner = 127.19 (< 127.1933 - 0.0001)
            tmp.ForceMeshUpdate(true, true);

            Assert.IsTrue(tmp.isTextTruncated,
                "Control: rect narrower than raw advance + margins must still set isTextTruncated=true.");
            Assert.AreEqual("Genera", CollectVisibleText(tmp),
                "Control: narrowing slightly below final glyph advance must truncate 'l'.");

            tmp.rectTransform.sizeDelta = new Vector2(230f, 68f); // inner = 114
            tmp.ForceMeshUpdate(true, true);
            Assert.IsTrue(tmp.isTextTruncated);
            Assert.Less(CollectVisibleText(tmp).Length, "General".Length - 1,
                "Control: much narrower rect must truncate multiple trailing glyphs.");

            tmp.text = "Magic&Mystery"; // raw inner = 252.1442f -> full rectW = 368.1442f
            tmp.rectTransform.sizeDelta = new Vector2(300f, 68f); // inner = 184
            tmp.ForceMeshUpdate(true, true);
            Assert.IsTrue(tmp.isTextTruncated);
            Assert.Less(CollectVisibleText(tmp).Length, "Magic&Mystery".Length);

            // Control 2: Ellipsis with genuinely narrower rect truncates and appends ellipsis.
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.text = "General";
            tmp.rectTransform.sizeDelta = new Vector2(235f, 68f);
            tmp.ForceMeshUpdate(true, true);
            string ellVis = CollectVisibleText(tmp);
            Assert.IsTrue(tmp.isTextTruncated, "Control: Ellipsis overflow must set isTextTruncated=true.");
            Assert.IsTrue(ellVis.EndsWith("\u2026") || ellVis.EndsWith("."),
                $"Control: Ellipsis overflow must end with ellipsis character, got '{ellVis}'.");

            // Control 3: Normal wrap with genuinely narrower rect wraps onto 2 lines.
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.text = "General";
            tmp.rectTransform.sizeDelta = new Vector2(243.10f, 200f);
            tmp.ForceMeshUpdate(true, true);
            Assert.Greater(tmp.textInfo.lineCount, 1,
                "Control: Normal wrapping narrower than raw width must wrap onto multiple lines.");
        }

        [Test]
        public void GetPreferredValues_MatchesUnity6000RoundingAndEmptyTextContract()
        {
            var font = CreateExactScale50Font();

            var canvasGo = new GameObject("Canvas_PrefRounding", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var go = new GameObject("PrefLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvasGo.transform, false);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
            tmp.fontSize = 50f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.margin = Vector4.zero;

            // Measured Unity 6000.0.71f1 contract on Exact50 (scale=1, lineHeight=60):
            tmp.text = "";
            Assert.AreEqual(Vector2.zero, tmp.GetPreferredValues());

            tmp.text = "A"; // raw (50, 60) -> (50.01, 60.01)
            Vector2 pv = tmp.GetPreferredValues();
            Assert.AreEqual(50.01f, pv.x, 1e-4f);
            Assert.AreEqual(60.01f, pv.y, 1e-4f);

            tmp.text = "AA"; // raw (100, 60) -> (100.01, 60.01)
            pv = tmp.GetPreferredValues();
            Assert.AreEqual(100.01f, pv.x, 1e-4f);
            Assert.AreEqual(60.01f, pv.y, 1e-4f);

            tmp.text = "AD"; // raw 100.00999 -> 100.01
            Assert.AreEqual(100.01f, tmp.GetPreferredValues().x, 1e-4f);

            tmp.text = "AF"; // raw 100.0101 -> 100.02
            Assert.AreEqual(100.02f, tmp.GetPreferredValues().x, 1e-4f);

            // With non-zero margins (58, 3, 58, 10.47):
            tmp.margin = new Vector4(58f, 3f, 58f, 10.47f);
            tmp.text = "";
            Assert.AreEqual(Vector2.zero, tmp.GetPreferredValues(),
                "Empty text must return Vector2.zero even with non-zero margins.");

            tmp.text = "AA"; // raw (216, 73.47) -> (216.01, 73.48)
            pv = tmp.GetPreferredValues();
            Assert.AreEqual(216.01f, pv.x, 1e-4f);
            Assert.AreEqual(73.48f, pv.y, 1e-4f);

            tmp.text = " "; // whitespace-only non-empty text includes horizontal margins: x == 116.01
            pv = tmp.GetPreferredValues();
            Assert.AreEqual(116.01f, pv.x, 1e-4f);
            Assert.GreaterOrEqual(pv.y, 13.48f - 1e-4f);

            // String overload matches instance overload.
            Vector2 strPv = tmp.GetPreferredValues("AA");
            Assert.AreEqual(216.01f, strPv.x, 1e-4f);
            Assert.AreEqual(73.48f, strPv.y, 1e-4f);
            Assert.AreEqual(Vector2.zero, tmp.GetPreferredValues(string.Empty));
        }

        [Test]
        public void TruncateAndPreferredValues_ZeroAllocSteadyState()
        {
            var font = CreateFractionalScale67Font();

            var canvasGo = new GameObject("Canvas_TruncZeroAlloc", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var go = new GameObject("ZeroAllocLabel", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvasGo.transform, false);

            var styleSheet = ScriptableObject.CreateInstance<TMP_StyleSheet>();
            m_Created.Add(styleSheet);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = font.material;
            tmp.styleSheet = styleSheet;
            tmp.fontSize = 32f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.margin = new Vector4(58f, 3f, 58f, 10.47f);
            tmp.enableKerning = true;
            tmp.text = "Magic&Mystery";
            tmp.rectTransform.sizeDelta = new Vector2(tmp.preferredWidth, 68f);

            // Warm up caches and buffers
            tmp.ForceMeshUpdate(true, true);
            _ = tmp.GetPreferredValues();
            tmp.CalculateLayoutInputHorizontal();
            tmp.CalculateLayoutInputVertical();

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                _ = tmp.GetPreferredValues();
                tmp.CalculateLayoutInputHorizontal();
                tmp.CalculateLayoutInputVertical();
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, alloc,
                $"Steady-state GetPreferredValues() and layout calculation must allocate 0 bytes (allocated {alloc} B).");
        }
    }
}
