// Clean-room Unbound UGUI/TMP vertical alignment regression tests (MIT License)
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class TextMeshProVerticalAlignmentRegressionTests
    {
        private readonly List<Object> m_Created = new List<Object>();
        private TMP_FontAsset m_FontAsset;
        private Material m_SdfMaterial;

        [SetUp]
        public void SetUp()
        {
            ShaderUtilities.GetShaderPropertyIDs();
            Font sourceFont = Resources.Load<Font>("TestFont");
            if (sourceFont == null)
                sourceFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (sourceFont == null)
                sourceFont = Font.CreateDynamicFontFromOSFont("Liberation Sans", 36);
            Assert.IsNotNull(sourceFont, "A test Font must be available.");

            m_FontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                86,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true
            );
            Assert.IsNotNull(m_FontAsset, "TMP_FontAsset.CreateFontAsset returned null");
            m_Created.Add(m_FontAsset);
            if (m_FontAsset.atlasTexture != null)
                m_Created.Add(m_FontAsset.atlasTexture);

            Shader sdfShader = Shader.Find("TextMeshPro/Mobile/Distance Field")
                               ?? Shader.Find("TextMeshPro/Distance Field");
            if (sdfShader != null)
            {
                m_SdfMaterial = new Material(sdfShader);
                if (m_FontAsset.atlasTexture != null)
                    m_SdfMaterial.SetTexture(ShaderUtilities.ID_MainTex, m_FontAsset.atlasTexture);
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_GradientScale))
                    m_SdfMaterial.SetFloat(ShaderUtilities.ID_GradientScale, 10f);
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_ScaleRatio_A))
                    m_SdfMaterial.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 0.9f);
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_FaceColor))
                    m_SdfMaterial.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
                m_FontAsset.material = m_SdfMaterial;
                m_Created.Add(m_SdfMaterial);
            }
            else if (m_FontAsset.material == null)
            {
                Shader fallback = Shader.Find("UI/Default") ?? Shader.Find("Sprites/Default");
                var mat = new Material(fallback);
                if (m_FontAsset.atlasTexture != null)
                    mat.mainTexture = m_FontAsset.atlasTexture;
                m_FontAsset.material = mat;
                m_Created.Add(mat);
            }
            else
            {
                m_Created.Add(m_FontAsset.material);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = m_Created.Count - 1; i >= 0; i--)
            {
                if (m_Created[i] != null)
                    Object.DestroyImmediate(m_Created[i]);
            }
            m_Created.Clear();
            m_FontAsset = null;
            m_SdfMaterial = null;
        }

        private GameObject CreateCanvas(RenderMode mode, float w = 800f, float h = 600f)
        {
            var go = new GameObject("TmpVertAlignCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = mode;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            return go;
        }

        private TextMeshProUGUI CreateTmpUgui(Transform parent, string name, float width, float height, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = pivot;
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = m_FontAsset;
            tmp.fontSharedMaterial = m_FontAsset.material;
            tmp.fontSize = 50f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.color = Color.black;
            return tmp;
        }

        private static void SetProtectedField(object target, string fieldName, object value)
        {
            FieldInfo fi = typeof(TMP_Text).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Expected field {fieldName} on TMP_Text");
            fi.SetValue(target, value);
        }

        private static void GetVisibleQuadBounds(TMP_TextInfo ti, out float minX, out float maxX, out float minY, out float maxY)
        {
            minX = float.MaxValue;
            maxX = float.MinValue;
            minY = float.MaxValue;
            maxY = float.MinValue;
            for (int i = 0; i < ti.characterCount; i++)
            {
                var c = ti.characterInfo[i];
                if (!c.isVisible) continue;
                if (c.bottomLeft.x < minX) minX = c.bottomLeft.x;
                if (c.topRight.x > maxX) maxX = c.topRight.x;
                if (c.bottomLeft.y < minY) minY = c.bottomLeft.y;
                if (c.topLeft.y > maxY) maxY = c.topLeft.y;
            }
        }

        private void ComputeExpectedFontMetrics(float fontSize, out float asc, out float desc, out float cap, out float lineH)
        {
            var fi = m_FontAsset.faceInfo;
            float baseScale = (fontSize / fi.pointSize) * (fi.scale > 0f ? fi.scale : 1f);
            asc = fi.ascentLine * baseScale;
            desc = fi.descentLine * baseScale;
            cap = fi.capLine * baseScale;
            lineH = fi.lineHeight * baseScale;
        }

        [Test]
        public void AllSixVerticalAlignments_SingleLine_MatchExactMetricFormulas()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "SingleLineVert", 400f, 200f, new Vector2(0.5f, 0.5f));
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.text = "LOADING";

            ComputeExpectedFontMetrics(50f, out float asc, out float desc, out float cap, out _);
            Rect r = tmp.rectTransform.rect;
            float rectMidY = (r.yMin + r.yMax) * 0.5f;

            // 1. Top: ascender touches rect.yMax
            tmp.verticalAlignment = VerticalAlignmentOptions.Top;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(r.yMax - asc, tmp.textInfo.lineInfo[0].baseline, 1e-2f, "Top baseline mismatch");
            Assert.AreEqual(r.yMax, tmp.textInfo.lineInfo[0].ascender, 1e-2f, "Top ascender mismatch");

            // 2. Middle: typographic block [desc, asc] centered at rectMidY
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.ForceMeshUpdate(true, true);
            float expectedMiddleBase = rectMidY + (asc - desc) * 0.5f - asc;
            Assert.AreEqual(expectedMiddleBase, tmp.textInfo.lineInfo[0].baseline, 1e-2f, "Middle baseline mismatch");
            Assert.AreEqual(rectMidY, (tmp.textInfo.lineInfo[0].ascender + tmp.textInfo.lineInfo[0].descender) * 0.5f, 1e-2f, "Middle asc/desc midpoint mismatch");

            // 3. Bottom: descender touches rect.yMin
            tmp.verticalAlignment = VerticalAlignmentOptions.Bottom;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(r.yMin - desc, tmp.textInfo.lineInfo[0].baseline, 1e-2f, "Bottom baseline mismatch");
            Assert.AreEqual(r.yMin, tmp.textInfo.lineInfo[0].descender, 1e-2f, "Bottom descender mismatch");

            // 4. Baseline: line 0 baseline sits at rectMidY
            tmp.verticalAlignment = VerticalAlignmentOptions.Baseline;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(rectMidY, tmp.textInfo.lineInfo[0].baseline, 1e-2f, "Baseline mismatch");

            // 5. Geometry: visible glyph geometry vertically centered around rectMidY (both uppercase and mixed-case descender)
            tmp.verticalAlignment = VerticalAlignmentOptions.Geometry;
            tmp.ForceMeshUpdate(true, true);
            GetVisibleQuadBounds(tmp.textInfo, out _, out _, out float upperMinY, out float upperMaxY);
            Assert.AreEqual(rectMidY, (upperMinY + upperMaxY) * 0.5f, 1e-2f, "Geometry uppercase midpoint mismatch");

            tmp.text = "Loading";
            tmp.ForceMeshUpdate(true, true);
            GetVisibleQuadBounds(tmp.textInfo, out _, out _, out float mixedMinY, out float mixedMaxY);
            float mixedGeoBase = tmp.textInfo.lineInfo[0].baseline;
            Assert.AreEqual(rectMidY, (mixedMinY + mixedMaxY) * 0.5f, 1e-2f, "Geometry mixed-case midpoint mismatch");
            // Control: Geometry shifts baseline upward for descender glyphs compared to Middle
            Assert.Greater(mixedGeoBase, expectedMiddleBase + 1f, "Geometry with descender should sit higher than typographic Middle");

            // 6. Capline: capline midpoint centered at rectMidY -> baseline = rectMidY - cap * 0.5f
            tmp.text = "LOADING";
            SetProtectedField(tmp, "m_textAlignment", TextAlignmentOptions.Converted);
            SetProtectedField(tmp, "m_HorizontalAlignment", HorizontalAlignmentOptions.Geometry);
            SetProtectedField(tmp, "m_VerticalAlignment", VerticalAlignmentOptions.Capline);
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(rectMidY - cap * 0.5f, tmp.textInfo.lineInfo[0].baseline, 1e-2f, "Capline baseline mismatch");
            // Control: Capline must sit far below Top
            Assert.Less(tmp.textInfo.lineInfo[0].baseline, (r.yMax - asc) - 30f, "Capline must not drop to Top");

            // Control: Legacy serialized Center (514) migrates to Center | Middle and uses fixed Middle math
            var legacy = CreateTmpUgui(canvas.transform, "LegacyMiddle", 400f, 200f, new Vector2(0.5f, 0.5f));
            legacy.text = "Loading";
            SetProtectedField(legacy, "m_HorizontalAlignment", HorizontalAlignmentOptions.Left);
            SetProtectedField(legacy, "m_VerticalAlignment", VerticalAlignmentOptions.Top);
            SetProtectedField(legacy, "m_textAlignment", TextAlignmentOptions.Center);
            legacy.ForceMeshUpdate(true, true);
            Assert.AreEqual(expectedMiddleBase, legacy.textInfo.lineInfo[0].baseline, 1e-2f, "Legacy Center (514) Middle baseline mismatch");

            // Control: Zero capLine in faceInfo cleanly places Capline at rectMidY
            var origFi = m_FontAsset.faceInfo;
            var zeroCapFi = origFi;
            zeroCapFi.capLine = 0f;
            m_FontAsset.faceInfo = zeroCapFi;
            try
            {
                tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
                tmp.ForceMeshUpdate(true, true);
                Assert.AreEqual(rectMidY, tmp.textInfo.lineInfo[0].baseline, 1e-2f, "Zero-capLine Capline should align baseline to rectMidY");
            }
            finally
            {
                m_FontAsset.faceInfo = origFi;
            }
        }

        [Test]
        public void AllSixVerticalAlignments_MultiLine_AndLineSpacing_MatchExactContracts()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "MultiLineVert", 400f, 260f, new Vector2(0.5f, 0.5f));
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.text = "FIRST\nSecond\nThird";
            tmp.lineSpacing = 20f;

            ComputeExpectedFontMetrics(50f, out float asc, out float desc, out float cap, out float baseLineH);
            float lineStep = baseLineH + 20f * 0.01f * 50f;
            float blockHeight = 2f * lineStep + asc - desc;
            Rect r = tmp.rectTransform.rect;
            float rectMidY = (r.yMin + r.yMax) * 0.5f;

            // Top
            tmp.verticalAlignment = VerticalAlignmentOptions.Top;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(3, tmp.textInfo.lineCount);
            Assert.AreEqual(r.yMax, tmp.textInfo.lineInfo[0].ascender, 1e-2f);
            Assert.AreEqual(tmp.textInfo.lineInfo[0].baseline - lineStep, tmp.textInfo.lineInfo[1].baseline, 1e-2f);
            Assert.AreEqual(tmp.textInfo.lineInfo[0].baseline - 2f * lineStep, tmp.textInfo.lineInfo[2].baseline, 1e-2f);

            // Middle: first line ascender and last line descender symmetric around rectMidY
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(rectMidY + blockHeight * 0.5f, tmp.textInfo.lineInfo[0].ascender, 1e-2f);
            Assert.AreEqual(rectMidY - blockHeight * 0.5f, tmp.textInfo.lineInfo[2].descender, 1e-2f);

            // Bottom: last line descender sits on rect.yMin
            tmp.verticalAlignment = VerticalAlignmentOptions.Bottom;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(r.yMin, tmp.textInfo.lineInfo[2].descender, 1e-2f);
            Assert.AreEqual(r.yMin + blockHeight, tmp.textInfo.lineInfo[0].ascender, 1e-2f);

            // Baseline: line 0 baseline stays at rectMidY regardless of line count
            tmp.verticalAlignment = VerticalAlignmentOptions.Baseline;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(rectMidY, tmp.textInfo.lineInfo[0].baseline, 1e-2f);

            // Capline: line 0 capline stays centered at rectMidY regardless of line count
            tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(rectMidY - cap * 0.5f, tmp.textInfo.lineInfo[0].baseline, 1e-2f);

            // Geometry: full 3-line visible glyph geometry vertically centered at rectMidY
            tmp.verticalAlignment = VerticalAlignmentOptions.Geometry;
            tmp.ForceMeshUpdate(true, true);
            GetVisibleQuadBounds(tmp.textInfo, out _, out _, out float minY, out float maxY);
            Assert.AreEqual(rectMidY, (minY + maxY) * 0.5f, 1e-2f);
        }

        [Test]
        public void VerticalAlignments_MarginsAndNonCenteredPivot_AndHorizontalGeometry()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "PivotMarginVert", 400f, 200f, new Vector2(0.2f, 0.8f));
            tmp.text = "LOADING";
            tmp.margin = new Vector4(10f, 25f, 15f, 35f);
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Geometry;

            ComputeExpectedFontMetrics(50f, out float asc, out float desc, out float cap, out _);
            Rect r = tmp.rectTransform.rect;
            float innerLeft = r.xMin + 10f;
            float innerRight = r.xMax - 15f;
            float innerTop = r.yMax - 25f;
            float innerBottom = r.yMin + 35f;
            float innerMidX = (innerLeft + innerRight) * 0.5f;
            float innerMidY = (innerTop + innerBottom) * 0.5f;
            float rectMidY = (r.yMin + r.yMax) * 0.5f;

            // Top respects top margin
            tmp.verticalAlignment = VerticalAlignmentOptions.Top;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(innerTop, tmp.textInfo.lineInfo[0].ascender, 1e-2f);

            // Horizontal Geometry centers visible glyph X bounds at innerMidX
            GetVisibleQuadBounds(tmp.textInfo, out float minX, out float maxX, out _, out _);
            Assert.AreEqual(innerMidX, (minX + maxX) * 0.5f, 1e-2f, "Horizontal Geometry X midpoint mismatch");

            // Middle respects asymmetric margins & pivot
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(innerMidY, (tmp.textInfo.lineInfo[0].ascender + tmp.textInfo.lineInfo[0].descender) * 0.5f, 1e-2f);

            // Bottom respects bottom margin
            tmp.verticalAlignment = VerticalAlignmentOptions.Bottom;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(innerBottom, tmp.textInfo.lineInfo[0].descender, 1e-2f);

            // Baseline anchors line 0 baseline to rectMidY (observed Unity 6000.0.71f1 contract: ignores vertical margins)
            tmp.verticalAlignment = VerticalAlignmentOptions.Baseline;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(rectMidY, tmp.textInfo.lineInfo[0].baseline, 1e-2f);

            // Geometry centers visible glyph Y bounds at innerMidY
            tmp.verticalAlignment = VerticalAlignmentOptions.Geometry;
            tmp.ForceMeshUpdate(true, true);
            GetVisibleQuadBounds(tmp.textInfo, out _, out _, out float gMinY, out float gMaxY);
            Assert.AreEqual(innerMidY, (gMinY + gMaxY) * 0.5f, 1e-2f);

            // Capline honors pivot and observed Unity 6000.0.71f1 margin offset: +(margin.y + margin.w) * 0.5f
            tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
            tmp.ForceMeshUpdate(true, true);
            float expectedCapBase = rectMidY + (25f + 35f) * 0.5f - cap * 0.5f;
            Assert.AreEqual(expectedCapBase, tmp.textInfo.lineInfo[0].baseline, 1e-2f);

            // Control: symmetric vertical margins still match the observed Unity 6000.0.71f1 Capline offset
            tmp.margin = new Vector4(0f, 20f, 0f, 20f);
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(rectMidY + 20f - cap * 0.5f, tmp.textInfo.lineInfo[0].baseline, 1e-2f);

            // Control: Horizontal Geometry vs Center on asymmetric-bearing text ("LT")
            tmp.margin = Vector4.zero;
            tmp.text = "LT";
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Geometry;
            tmp.ForceMeshUpdate(true, true);
            GetVisibleQuadBounds(tmp.textInfo, out float geoMinX, out float geoMaxX, out _, out _);
            float rectMidX = (r.xMin + r.xMax) * 0.5f;
            Assert.AreEqual(rectMidX, (geoMinX + geoMaxX) * 0.5f, 1e-2f, "Horizontal Geometry should center actual quad X extents");

            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.ForceMeshUpdate(true, true);
            GetVisibleQuadBounds(tmp.textInfo, out float ctrMinX, out float ctrMaxX, out _, out _);
            float ctrMidX = (ctrMinX + ctrMaxX) * 0.5f;
            Assert.Greater(Mathf.Abs(ctrMidX - rectMidX), 0.05f, "Control: advance-centered 'LT' differs from geometric X center");
        }

        [Test]
        public void VerticalAlignments_EdgeCases_EmptyWhitespace_RichTextSize_AndPageOverflow()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "EdgeCasesVert", 400f, 200f, new Vector2(0.5f, 0.5f));
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Geometry;

            // 1. Empty text & whitespace-only text under Geometry and Capline produce finite values without throwing
            tmp.verticalAlignment = VerticalAlignmentOptions.Geometry;
            tmp.text = string.Empty;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(0, tmp.textInfo.lineCount);

            tmp.text = "   ";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, tmp.textInfo.lineCount);
            Assert.IsFalse(float.IsNaN(tmp.textInfo.lineInfo[0].baseline));

            // 2. Rich-text <size=80> scales line 0 ascender/descender/capHeight for Middle and Capline
            tmp.richText = true;
            tmp.fontSize = 50f;
            tmp.text = "<size=80>A</size>B";
            ComputeExpectedFontMetrics(80f, out float asc80, out float desc80, out float cap80, out _);

            tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(-cap80 * 0.5f, tmp.textInfo.lineInfo[0].baseline, 1e-2f, "Rich-text <size=80> Capline mismatch");

            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual((asc80 - desc80) * 0.5f - asc80, tmp.textInfo.lineInfo[0].baseline, 1e-2f, "Rich-text <size=80> Middle mismatch");

            // 3. Page overflow: pageToDisplay=1 with maxVisibleLines=0 still uses Page 0's own line range (no cross-page mix)
            tmp.richText = false;
            tmp.fontSize = 50f;
            tmp.overflowMode = TextOverflowModes.Page;
            tmp.rectTransform.sizeDelta = new Vector2(400f, 130f); // fits 2 lines per page
            tmp.text = "L1\nL2\nL3";
            tmp.pageToDisplay = 1;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.maxVisibleLines = 99999;
            tmp.ForceMeshUpdate(true, true);
            Assert.GreaterOrEqual(tmp.textInfo.pageCount, 2);
            float page1MidBaseNormal = tmp.textInfo.lineInfo[0].baseline;

            tmp.maxVisibleLines = 0;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(page1MidBaseNormal, tmp.textInfo.lineInfo[0].baseline, 1e-2f,
                "Page overflow with maxVisibleLines=0 must stay scoped to targetPage instead of mixing across pages");
        }

        [Test]
        public void AllSixVerticalAlignments_WithEnableAutoSizing_AlignUsingSolvedFontSize()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "AutoSizeVert", 250f, 180f, new Vector2(0.5f, 0.5f));
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 96f;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.text = "LOADING";

            Rect r = tmp.rectTransform.rect;
            float rectMidY = (r.yMin + r.yMax) * 0.5f;

            var alignments = new[]
            {
                VerticalAlignmentOptions.Top,
                VerticalAlignmentOptions.Middle,
                VerticalAlignmentOptions.Bottom,
                VerticalAlignmentOptions.Baseline,
                VerticalAlignmentOptions.Geometry,
                VerticalAlignmentOptions.Capline
            };

            foreach (var va in alignments)
            {
                tmp.verticalAlignment = va;
                tmp.ForceMeshUpdate(true, true);

                float solvedFs = tmp.fontSize;
                Assert.Greater(solvedFs, 12f, $"AutoSize {va} should grow above min");
                Assert.Less(solvedFs, 96f, $"AutoSize {va} should stay below max");

                ComputeExpectedFontMetrics(solvedFs, out float asc, out float desc, out float cap, out _);
                var l0 = tmp.textInfo.lineInfo[0];

                switch (va)
                {
                    case VerticalAlignmentOptions.Top:
                        Assert.AreEqual(r.yMax - asc, l0.baseline, 1e-2f, "AutoSize Top");
                        break;
                    case VerticalAlignmentOptions.Middle:
                        Assert.AreEqual(rectMidY + (asc - desc) * 0.5f - asc, l0.baseline, 1e-2f, "AutoSize Middle");
                        break;
                    case VerticalAlignmentOptions.Bottom:
                        Assert.AreEqual(r.yMin - desc, l0.baseline, 1e-2f, "AutoSize Bottom");
                        break;
                    case VerticalAlignmentOptions.Baseline:
                        Assert.AreEqual(rectMidY, l0.baseline, 1e-2f, "AutoSize Baseline");
                        break;
                    case VerticalAlignmentOptions.Geometry:
                        GetVisibleQuadBounds(tmp.textInfo, out _, out _, out float minY, out float maxY);
                        Assert.AreEqual(rectMidY, (minY + maxY) * 0.5f, 1e-2f, "AutoSize Geometry");
                        break;
                    case VerticalAlignmentOptions.Capline:
                        Assert.AreEqual(rectMidY - cap * 0.5f, l0.baseline, 1e-2f, "AutoSize Capline");
                        break;
                }
            }
        }

        private float RenderAndMeasureInkCentroidY(Camera cam, RenderTexture rt, Texture2D tex)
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
            double sumY = 0;
            double sumW = 0;
            for (int y = 0; y < rt.height; y++)
            {
                for (int x = 0; x < rt.width; x++)
                {
                    Color32 c = pixels[y * rt.width + x];
                    int darkness = 255 - ((c.r + c.g + c.b) / 3);
                    if (darkness > 20)
                    {
                        sumY += y * darkness;
                        sumW += darkness;
                    }
                }
            }
            Assert.Greater(sumW, 100.0, "Expected dark text ink pixels in GPU readback.");
            return (float)(sumY / sumW);
        }

        [Test]
        public void GpuReadback_AllSixVerticalAlignments_RenderAtExpectedVerticalCentroids()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            var camGo = new GameObject("TmpVertGpuCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = CreateCanvas(RenderMode.WorldSpace, 400f, 240f);
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<Canvas>().worldCamera = cam;

            var tmp = CreateTmpUgui(canvasGo.transform, "GpuVertTmp", 360f, 200f, new Vector2(0.5f, 0.5f));
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Geometry;
            tmp.fontSize = 50f;
            tmp.color = Color.black;
            tmp.text = "LOADING";

            var rt = new RenderTexture(400, 240, 16, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(400, 240, TextureFormat.RGBA32, false);
            m_Created.Add(rt);
            m_Created.Add(tex);

            // Image height is 240 -> world y=0 maps to pixel y=120; rect y in [-100, +100] maps to pixel y in [20, 220].
            tmp.verticalAlignment = VerticalAlignmentOptions.Top;
            tmp.ForceMeshUpdate(true, true);
            float topY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.Greater(topY, 175f, $"Top ink centroid Y={topY:F1} should sit near top of rect");

            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.ForceMeshUpdate(true, true);
            float midY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.That(midY, Is.InRange(112f, 128f), $"Middle ink centroid Y={midY:F1} should sit near vertical center (120)");

            tmp.verticalAlignment = VerticalAlignmentOptions.Bottom;
            tmp.ForceMeshUpdate(true, true);
            float botY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.Less(botY, 65f, $"Bottom ink centroid Y={botY:F1} should sit near bottom of rect");

            tmp.verticalAlignment = VerticalAlignmentOptions.Baseline;
            tmp.ForceMeshUpdate(true, true);
            float baseY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.Greater(baseY, 128f, $"Baseline ink centroid Y={baseY:F1} should rise above center baseline (120)");
            Assert.Less(baseY, topY - 30f, $"Baseline ink centroid Y={baseY:F1} should stay below Top Y={topY:F1}");

            tmp.verticalAlignment = VerticalAlignmentOptions.Geometry;
            tmp.ForceMeshUpdate(true, true);
            float geoY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.That(geoY, Is.InRange(115f, 125f), $"Geometry ink centroid Y={geoY:F1} should be tightly centered on 120");

            tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
            tmp.ForceMeshUpdate(true, true);
            float capY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.That(capY, Is.InRange(114f, 126f), $"Capline ink centroid Y={capY:F1} should be centered on 120, not dropped to Top ({topY:F1})");

            // AutoSize + Multi-line GPU verification
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 80f;
            tmp.text = "LINE ONE\nLINE TWO";
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.ForceMeshUpdate(true, true);
            float multiMidY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.That(multiMidY, Is.InRange(112f, 128f), $"AutoSize multi-line Middle ink centroid Y={multiMidY:F1} should be centered on 120");

            tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
            tmp.ForceMeshUpdate(true, true);
            float multiCapY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.Less(multiCapY, multiMidY - 12f, $"Multi-line Capline anchors line 0 capline, so 2-line ink centroid Y={multiCapY:F1} sits below Middle Y={multiMidY:F1}");
        }

        [UnityTest]
        public IEnumerator PlayMode_GpuReadback_CaplineAndMiddle_AlignAfterCanvasRebuild()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                yield break;

            var camGo = new GameObject("TmpVertPlayCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = CreateCanvas(RenderMode.WorldSpace, 400f, 240f);
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<Canvas>().worldCamera = cam;

            var tmp = CreateTmpUgui(canvasGo.transform, "PlayModeCapline", 360f, 200f, new Vector2(0.5f, 0.5f));
            tmp.fontSize = 50f;
            tmp.color = Color.black;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Geometry;
            tmp.verticalAlignment = VerticalAlignmentOptions.Capline;
            tmp.text = "LOADING";

            var rt = new RenderTexture(400, 240, 16, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(400, 240, TextureFormat.RGBA32, false);
            m_Created.Add(rt);
            m_Created.Add(tex);

            yield return null;

            float capY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.That(capY, Is.InRange(114f, 126f), $"PlayMode Capline ink centroid Y={capY:F1} should center near 120");

            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            yield return null;

            float midY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.That(midY, Is.InRange(112f, 128f), $"PlayMode Middle ink centroid Y={midY:F1} should center near 120");

            tmp.verticalAlignment = VerticalAlignmentOptions.Bottom;
            yield return null;

            float botY = RenderAndMeasureInkCentroidY(cam, rt, tex);
            Assert.Less(botY, 65f, $"PlayMode Bottom ink centroid Y={botY:F1} should sit near bottom");
        }

        [Test]
        public void RichText_MultiLineSizeTags_AdvanceBaselinesByPerLineMetrics_AndUpdatePreferredHeightAndOverflow()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var tmp = CreateTmpUgui(canvas.transform, "RichMultiLineSize", 800f, 400f, new Vector2(0.5f, 0.5f));
            tmp.richText = true;
            tmp.fontSize = 1f;
            tmp.lineSpacing = 0f;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.text = "<size=80>FIRST\n<size=110>SECOND";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(2, tmp.textInfo.lineCount);
            ComputeExpectedFontMetrics(1f, out float asc1, out float desc1, out _, out float lineH1);
            ComputeExpectedFontMetrics(80f, out float asc80, out float desc80, out _, out _);
            ComputeExpectedFontMetrics(110f, out float asc110, out float desc110, out _, out _);
            float lineGap1 = lineH1 - (asc1 - desc1);
            float expectedStep = -desc80 + asc110 + lineGap1;

            float actualStep = tmp.textInfo.lineInfo[0].baseline - tmp.textInfo.lineInfo[1].baseline;
            Assert.AreEqual(expectedStep, actualStep, 0.5f,
                $"Per-line <size> baseline advance must use -prev.Descender + cur.Ascender + lineGap (expected {expectedStep:F2}, got {actualStep:F2})");
            Assert.GreaterOrEqual(tmp.textInfo.lineInfo[0].descender, tmp.textInfo.lineInfo[1].ascender - Mathf.Abs(lineGap1) - 0.5f,
                "Line 0 and Line 1 must not collapse onto the same baseline");

            float expectedTotalHeight = (asc80 - desc80) + (asc110 - desc110) + lineGap1;
            Assert.AreEqual(expectedTotalHeight, tmp.preferredHeight, 1.0f,
                "preferredHeight must reflect per-line scaled baseline advance");

            // Truncate overflow must clip lines using per-line height (2 lines need ~expectedTotalHeight > 120).
            tmp.rectTransform.sizeDelta = new Vector2(800f, 120f);
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, tmp.textInfo.lineCount,
                "Truncate overflow must count per-line scaled height instead of base fontSize lineH");
            Assert.IsTrue(tmp.isTextTruncated);

            // Page overflow must paginate using per-line height as well.
            tmp.overflowMode = TextOverflowModes.Page;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.pageCount,
                "Page overflow must split large <size> lines across pages when combined height exceeds maxHeight");

            // EnableAutoSizing with relative <size=200%> multiline text must shrink fontSize so the
            // per-line scaled total height fits inside the box height.
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.rectTransform.sizeDelta = new Vector2(800f, 140f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 8f;
            tmp.fontSizeMax = 80f;
            tmp.text = "<size=200%>TOP\n<size=200%>BOT";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.lineCount);
            float autoBlockHeight = tmp.textInfo.lineInfo[0].ascender - tmp.textInfo.lineInfo[1].descender;
            Assert.LessOrEqual(autoBlockHeight, 140.5f,
                $"AutoSize multiline <size=200%> block height ({autoBlockHeight:F2}) must fit within boxHeight 140");
        }

        [Test]
        public void GpuReadback_RichTextMultiLineSizeTags_StackWithoutOverlap()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            var camGo = new GameObject("TmpRichSizeGpuCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = CreateCanvas(RenderMode.WorldSpace, 400f, 240f);
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<Canvas>().worldCamera = cam;

            var tmp = CreateTmpUgui(canvasGo.transform, "GpuRichSizeTmp", 380f, 220f, new Vector2(0.5f, 0.5f));
            tmp.richText = true;
            tmp.fontSize = 1f;
            tmp.lineSpacing = 0f;
            tmp.color = Color.black;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.text = "<size=50>FIRST\n<size=70>SECOND";
            tmp.ForceMeshUpdate(true, true);

            var rt = new RenderTexture(400, 240, 16, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(400, 240, TextureFormat.RGBA32, false);
            m_Created.Add(rt);
            m_Created.Add(tex);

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
            bool[] rowHasInk = new bool[rt.height];
            double upperSumY = 0, upperW = 0;
            double lowerSumY = 0, lowerW = 0;
            int midRow = rt.height / 2;
            for (int y = 0; y < rt.height; y++)
            {
                int rowInk = 0;
                for (int x = 0; x < rt.width; x++)
                {
                    Color32 c = pixels[y * rt.width + x];
                    int darkness = 255 - ((c.r + c.g + c.b) / 3);
                    if (darkness > 30)
                    {
                        rowInk++;
                        if (y >= midRow)
                        {
                            upperSumY += y * darkness;
                            upperW += darkness;
                        }
                        else
                        {
                            lowerSumY += y * darkness;
                            lowerW += darkness;
                        }
                    }
                }
                rowHasInk[y] = rowInk >= 5;
            }

            Assert.Greater(upperW, 500.0, "Expected dark ink pixels for upper <size=50> line");
            Assert.Greater(lowerW, 500.0, "Expected dark ink pixels for lower <size=70> line");

            // Find vertical ink bands: there must be a clear white gap separating the two lines.
            int firstInkRow = -1, lastInkRow = -1;
            for (int y = 0; y < rt.height; y++)
            {
                if (rowHasInk[y])
                {
                    if (firstInkRow < 0) firstInkRow = y;
                    lastInkRow = y;
                }
            }
            int gapRows = 0;
            for (int y = firstInkRow; y <= lastInkRow; y++)
            {
                if (!rowHasInk[y]) gapRows++;
            }
            Assert.GreaterOrEqual(gapRows, 5,
                $"Expected at least 5 blank rows separating the two <size> lines (ink span [{firstInkRow}..{lastInkRow}], gapRows={gapRows})");

            float upperCentroid = (float)(upperSumY / upperW);
            float lowerCentroid = (float)(lowerSumY / lowerW);
            Assert.Greater(upperCentroid - lowerCentroid, 45f,
                $"Expected upper ({upperCentroid:F1}) and lower ({lowerCentroid:F1}) line centroids separated by >45px");
        }
    }
}
