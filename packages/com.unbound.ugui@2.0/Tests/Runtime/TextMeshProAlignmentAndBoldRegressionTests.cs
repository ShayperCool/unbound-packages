// Clean-room Unbound UGUI/TMP regression tests (MIT License)
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class TextMeshProAlignmentAndBoldRegressionTests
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
            m_FontAsset.normalStyle = 0f;
            m_FontAsset.boldStyle = 0.75f;
            m_FontAsset.normalSpacingOffset = 0f;
            m_FontAsset.boldSpacing = 7f;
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
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_WeightNormal))
                    m_SdfMaterial.SetFloat(ShaderUtilities.ID_WeightNormal, 0f);
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_WeightBold))
                    m_SdfMaterial.SetFloat(ShaderUtilities.ID_WeightBold, 0.75f);
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_FaceColor))
                    m_SdfMaterial.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_FaceDilate))
                    m_SdfMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth))
                    m_SdfMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
                if (m_SdfMaterial.HasProperty(ShaderUtilities.ID_OutlineSoftness))
                    m_SdfMaterial.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0f);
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

        private GameObject CreateCanvas(RenderMode mode)
        {
            var go = new GameObject("TmpRegCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = mode;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(800f, 600f);
            return go;
        }

        private TextMeshProUGUI CreateTmpUgui(Transform parent, string name, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = m_FontAsset;
            tmp.fontSharedMaterial = m_FontAsset.material;
            tmp.fontSize = 36f;
            tmp.color = Color.black;
            return tmp;
        }

        private static void SetProtectedField(object target, string fieldName, object value)
        {
            FieldInfo fi = typeof(TMP_Text).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Expected field {fieldName} on TMP_Text");
            fi.SetValue(target, value);
        }

        private static object GetProtectedField(object target, string fieldName)
        {
            FieldInfo fi = typeof(TMP_Text).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Expected field {fieldName} on TMP_Text");
            return fi.GetValue(target);
        }

        [Test]
        public void ConvertedAlignment_DeserializesHorizontalAndVertical_AndCentersEachLine()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            var centered = CreateTmpUgui(canvas.transform, "CenteredConverted", 320f, 120f);
            centered.textWrappingMode = TextWrappingModes.NoWrap;
            centered.text = "Quality Level:\nDesktop";

            // Simulate Unity 6 / TMP 3+ YAML serialization:
            // m_textAlignment = Converted (65535), m_HorizontalAlignment = Center (2), m_VerticalAlignment = Top (256)
            SetProtectedField(centered, "m_textAlignment", TextAlignmentOptions.Converted);
            SetProtectedField(centered, "m_HorizontalAlignment", HorizontalAlignmentOptions.Center);
            SetProtectedField(centered, "m_VerticalAlignment", VerticalAlignmentOptions.Top);

            Assert.AreEqual(HorizontalAlignmentOptions.Center, centered.horizontalAlignment);
            Assert.AreEqual(VerticalAlignmentOptions.Top, centered.verticalAlignment);
            Assert.AreEqual(TextAlignmentOptions.Top, centered.alignment);

            centered.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, centered.textInfo.lineCount);

            Rect rect = centered.rectTransform.rect;
            float rectCenterX = (rect.xMin + rect.xMax) * 0.5f;

            for (int lineIdx = 0; lineIdx < 2; lineIdx++)
            {
                var line = centered.textInfo.lineInfo[lineIdx];
                float expectedStartX = rect.xMin + (rect.width - line.width) * 0.5f;
                float actualStartX = centered.textInfo.characterInfo[line.firstCharacterIndex].origin;
                Assert.AreEqual(expectedStartX, actualStartX, 1e-3f,
                    $"Line {lineIdx} origin should be centered in rect.");
                Assert.AreEqual(rectCenterX, actualStartX + line.width * 0.5f, 1e-3f,
                    $"Line {lineIdx} midpoint should match rect center.");
            }

            // Control: left-aligned starts at rect.xMin (materially to the left of centered).
            var left = CreateTmpUgui(canvas.transform, "LeftControl", 320f, 120f);
            left.textWrappingMode = TextWrappingModes.NoWrap;
            left.horizontalAlignment = HorizontalAlignmentOptions.Left;
            left.verticalAlignment = VerticalAlignmentOptions.Top;
            left.text = "Quality Level:\nDesktop";
            left.ForceMeshUpdate(true, true);

            float leftLine0Origin = left.textInfo.characterInfo[left.textInfo.lineInfo[0].firstCharacterIndex].origin;
            float centeredLine0Origin = centered.textInfo.characterInfo[centered.textInfo.lineInfo[0].firstCharacterIndex].origin;
            Assert.AreEqual(rect.xMin, leftLine0Origin, 1e-3f);
            Assert.Greater(centeredLine0Origin - leftLine0Origin, 20f,
                "Centered text must sit significantly to the right of left-aligned control.");

            // Control: legacy m_textAlignment (Center = 514) migrates into Horizontal/Vertical and marks Converted.
            var legacy = CreateTmpUgui(canvas.transform, "LegacyAlignment", 320f, 120f);
            SetProtectedField(legacy, "m_HorizontalAlignment", HorizontalAlignmentOptions.Left);
            SetProtectedField(legacy, "m_VerticalAlignment", VerticalAlignmentOptions.Top);
            SetProtectedField(legacy, "m_textAlignment", TextAlignmentOptions.Center);

            Assert.AreEqual(TextAlignmentOptions.Center, legacy.alignment);
            Assert.AreEqual(HorizontalAlignmentOptions.Center, legacy.horizontalAlignment);
            Assert.AreEqual(VerticalAlignmentOptions.Middle, legacy.verticalAlignment);
            Assert.AreEqual(TextAlignmentOptions.Converted, GetProtectedField(legacy, "m_textAlignment"));
        }

        [Test]
        public void BoldStyle_And_FontWeight_SetNegativeUvScale_ApplyInterCharBoldSpacing_AndExcludeTrailingSpacing()
        {
            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);

            var normal = CreateTmpUgui(canvas.transform, "NormalText", 400f, 120f);
            normal.textWrappingMode = TextWrappingModes.NoWrap;
            normal.fontStyle = FontStyles.Normal;
            normal.fontWeight = FontWeight.Regular;
            normal.text = "Desktop";
            normal.ForceMeshUpdate(true, true);

            var boldStyle = CreateTmpUgui(canvas.transform, "BoldStyleText", 400f, 120f);
            boldStyle.textWrappingMode = TextWrappingModes.NoWrap;
            boldStyle.fontStyle = FontStyles.Bold;
            boldStyle.fontWeight = FontWeight.Regular;
            boldStyle.text = "Desktop";
            boldStyle.ForceMeshUpdate(true, true);

            var boldWeight = CreateTmpUgui(canvas.transform, "BoldWeightText", 400f, 120f);
            boldWeight.textWrappingMode = TextWrappingModes.NoWrap;
            boldWeight.fontStyle = FontStyles.Normal;
            boldWeight.fontWeight = FontWeight.Bold;
            boldWeight.text = "Desktop";
            boldWeight.ForceMeshUpdate(true, true);

            Assert.IsFalse(normal.isUsingBold);
            Assert.IsTrue(boldStyle.isUsingBold);
            Assert.IsTrue(boldWeight.isUsingBold);

            // Shader TMP_SDF-Mobile checks step(input.texcoord0.w, 0) for bold weight selection.
            var normalUvs = normal.textInfo.meshInfo[0].uvs0;
            var boldStyleUvs = boldStyle.textInfo.meshInfo[0].uvs0;
            var boldWeightUvs = boldWeight.textInfo.meshInfo[0].uvs0;
            Assert.Greater(normal.textInfo.meshInfo[0].vertexCount, 0);
            for (int v = 0; v < normal.textInfo.meshInfo[0].vertexCount; v++)
            {
                Assert.Greater(normalUvs[v].w, 0f, $"Normal vertex {v} must have positive uv0.w");
                Assert.Less(boldStyleUvs[v].w, 0f, $"Bold-style vertex {v} must have negative uv0.w");
                Assert.Less(boldWeightUvs[v].w, 0f, $"Bold-weight vertex {v} must have negative uv0.w");
                Assert.AreEqual(normalUvs[v].w, -boldStyleUvs[v].w, 1e-4f);
            }

            // Bold spacing applies between characters (N - 1 gaps), NOT after the final visible character.
            float expectedDelta = (7 - 1) * m_FontAsset.boldSpacing * 0.01f * 36f;
            Assert.AreEqual(normal.textInfo.lineInfo[0].width + expectedDelta, boldStyle.textInfo.lineInfo[0].width, 1e-3f);
            Assert.AreEqual(boldStyle.textInfo.lineInfo[0].width, boldWeight.textInfo.lineInfo[0].width, 1e-3f);
            Assert.AreEqual(normal.GetPreferredValues().x + expectedDelta, boldStyle.GetPreferredValues().x, 1e-3f);

            // Control: a single visible character has 0 inter-character gaps, so line width matches normal (no centering shift).
            normal.text = "D";
            boldStyle.text = "D";
            normal.ForceMeshUpdate(true, true);
            boldStyle.ForceMeshUpdate(true, true);
            Assert.AreEqual(normal.textInfo.lineInfo[0].width, boldStyle.textInfo.lineInfo[0].width, 1e-4f,
                "Trailing boldSpacing must be excluded from line width so centered bold lines do not shift left.");
        }

        [TestCase(20f, 10f, 0f, false, 1.25f)]
        [TestCase(14f, 5f, 0f, false, 1.25f)]
        [TestCase(37f, 5f, 0.3f, false, 2.45f)]
        [TestCase(43f, 10f, 0.1f, false, 2.15f)]
        [TestCase(32f, 5f, 0f, true, 5f)]
        public void SdfMeshPadding_MatchesAtlasAndQuadAtFractionalSizes(
            float size, float gradient, float outline, bool extra, float expectedPad)
        {
            Assert.IsNotNull(m_SdfMaterial);
            m_SdfMaterial.SetFloat(ShaderUtilities.ID_GradientScale, gradient);
            m_SdfMaterial.SetFloat(ShaderUtilities.ID_ScaleRatio_A, (gradient - 1f) / gradient);
            m_SdfMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);

            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            canvas.GetComponent<Canvas>().scaleFactor = 2f / 3f;
            var text = CreateTmpUgui(canvas.transform, "Fractional", 240f, 80f);
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.extraPadding = extra;
            text.text = "G";
            text.ForceMeshUpdate(true, true);

            var info = text.textInfo;
            var ch = info.characterInfo[0];
            var glyph = ch.textElement.glyph;
            var rect = glyph.glyphRect;
            var mesh = info.meshInfo[0];
            Assert.AreEqual(4, mesh.vertexCount);
            Assert.AreEqual((rect.x - expectedPad) / m_FontAsset.atlasWidth, mesh.uvs0[0].x);
            Assert.AreEqual((rect.y - expectedPad) / m_FontAsset.atlasHeight, mesh.uvs0[0].y);
            Assert.AreEqual((rect.x + rect.width + expectedPad) / m_FontAsset.atlasWidth, mesh.uvs0[2].x);
            Assert.AreEqual((rect.y + rect.height + expectedPad) / m_FontAsset.atlasHeight, mesh.uvs0[2].y);
            var metrics = glyph.metrics;
            float left = (metrics.horizontalBearingX - expectedPad) * ch.scale;
            float top = (metrics.horizontalBearingY + expectedPad) * ch.scale;
            Assert.AreEqual(ch.origin + left, mesh.vertices[0].x);
            Assert.AreEqual(ch.baseLine + top, mesh.vertices[1].y);
            Assert.AreEqual(ch.origin + (left + (metrics.width + 2f * expectedPad) * ch.scale), mesh.vertices[2].x);
            Assert.AreEqual(ch.baseLine + (top - (metrics.height + 2f * expectedPad) * ch.scale), mesh.vertices[0].y);
        }

        [Test]
        public void BoldSdfQuadPadding_ExpandsXAndUvY_WhilePreservingVerticalCapHeight()
        {
            if (m_SdfMaterial == null || !m_SdfMaterial.HasProperty(ShaderUtilities.ID_GradientScale))
                Assert.Ignore("SDF shader with _GradientScale not present in this test project.");

            var canvas = CreateCanvas(RenderMode.ScreenSpaceOverlay);

            var normal = CreateTmpUgui(canvas.transform, "NormalPad", 400f, 160f);
            normal.fontStyle = FontStyles.Normal;
            normal.fontSize = 86f;
            normal.text = "D";
            normal.ForceMeshUpdate(true, true);

            var bold = CreateTmpUgui(canvas.transform, "BoldPad", 400f, 160f);
            bold.fontStyle = FontStyles.Bold;
            bold.fontSize = 86f;
            bold.text = "D";
            bold.ForceMeshUpdate(true, true);

            var nVerts = normal.textInfo.meshInfo[0].vertices;
            var bVerts = bold.textInfo.meshInfo[0].vertices;
            var nUvs = normal.textInfo.meshInfo[0].uvs0;
            var bUvs = bold.textInfo.meshInfo[0].uvs0;

            float normalWidth = nVerts[2].x - nVerts[0].x;
            float boldWidth = bVerts[2].x - bVerts[0].x;
            float normalHeight = nVerts[1].y - nVerts[0].y;
            float boldHeight = bVerts[1].y - bVerts[0].y;

            float normalUvSpanY = nUvs[1].y - nUvs[0].y;
            float boldUvSpanY = bUvs[1].y - bUvs[0].y;

            float expectedStylePad = 0.75f * 0.25f * 0.9f * 10f; // 1.6875 texels
            // Vertex X expands by 2 * stylePad (both left and right sides) so bold strokes thicken horizontally.
            Assert.AreEqual(normalWidth + 2f * expectedStylePad, boldWidth, 0.05f,
                "Bold quad vertex width must expand by 2 * stylePad.");
            // Vertex Y stays at normal cap-height/baseline while UV Y expands by 2 * stylePad to compensate vertical bold dilation.
            Assert.AreEqual(normalHeight, boldHeight, 1e-3f,
                "Bold quad vertex height must preserve normal cap-height/baseline.");
            Assert.AreEqual(normalUvSpanY + (2f * expectedStylePad) / m_FontAsset.atlasHeight, boldUvSpanY, 1e-4f,
                "Bold quad UV Y span must expand by 2 * stylePad / atlasHeight.");

            // Unity 6000.0.71f1 ShaderUtilities.GetPadding returns the 1.25f base sampling border for both
            // normal and bold (bold quad expansion is applied per-glyph during mesh generation above).
            float padNormal = ShaderUtilities.GetPadding(m_SdfMaterial, false, false);
            float padBold = ShaderUtilities.GetPadding(m_SdfMaterial, false, true);
            Assert.AreEqual(1.25f, padNormal, 1e-3f);
            Assert.AreEqual(1.25f, padBold, 1e-3f);
        }

        [Test]
        public void OverlayCanvas_SdfScale_ExcludesCanvasScaleFactor_WhileWorldSpacePreservesWorldScale()
        {
            // ScreenSpaceOverlay canvas with non-1 scaleFactor (as driven by CanvasScaler on 1280x720)
            var overlayGo = CreateCanvas(RenderMode.ScreenSpaceOverlay);
            overlayGo.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            var overlayCanvas = overlayGo.GetComponent<Canvas>();
            overlayCanvas.scaleFactor = 0.55f;

            var unscaledChild = CreateTmpUgui(overlayGo.transform, "OverlayUnscaled", 300f, 100f);
            unscaledChild.fontSize = 36f;
            unscaledChild.text = "A";
            unscaledChild.ForceMeshUpdate(true, true);

            var scaledChild = CreateTmpUgui(overlayGo.transform, "Overlay2xChild", 300f, 100f);
            scaledChild.rectTransform.localScale = new Vector3(2f, 2f, 1f);
            scaledChild.fontSize = 36f;
            scaledChild.text = "A";
            scaledChild.ForceMeshUpdate(true, true);

            float expectedBaseScale = 36f / m_FontAsset.faceInfo.pointSize;
            float unscaledUvW = Mathf.Abs(unscaledChild.textInfo.meshInfo[0].uvs0[0].w);
            float scaledUvW = Mathf.Abs(scaledChild.textInfo.meshInfo[0].uvs0[0].w);

            Assert.AreEqual(expectedBaseScale, unscaledUvW, 1e-3f,
                "ScreenSpaceOverlay child at localScale 1 must not double-multiply Canvas.scaleFactor into uv0.w.");
            Assert.AreEqual(expectedBaseScale * 2f, scaledUvW, 1e-3f,
                "ScreenSpaceOverlay child with localScale 2 must still scale uv0.w by 2 relative to root canvas.");

            // Control: WorldSpace canvas preserves world lossyScale.y for 3D perspective/ortho SDF sharpness.
            var worldGo = CreateCanvas(RenderMode.WorldSpace);
            worldGo.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
            var worldChild = CreateTmpUgui(worldGo.transform, "WorldText", 300f, 100f);
            worldChild.fontSize = 36f;
            worldChild.text = "A";
            worldChild.ForceMeshUpdate(true, true);

            float worldUvW = Mathf.Abs(worldChild.textInfo.meshInfo[0].uvs0[0].w);
            Assert.AreEqual(expectedBaseScale * 0.01f, worldUvW, 1e-5f,
                "WorldSpace canvas child must preserve full lossyScale.y in uv0.w.");
        }

        [Test]
        public void GpuReadback_ConvertedCenteredText_RendersCenteredComparedToLeftControl()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            var camGo = new GameObject("TmpRegCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = CreateCanvas(RenderMode.WorldSpace);
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 200f);
            canvasGo.GetComponent<Canvas>().worldCamera = cam;

            var tmp = CreateTmpUgui(canvasGo.transform, "GpuCentered", 360f, 160f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.fontSize = 48f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.black;
            tmp.text = "Desktop";
            SetProtectedField(tmp, "m_textAlignment", TextAlignmentOptions.Converted);
            SetProtectedField(tmp, "m_HorizontalAlignment", HorizontalAlignmentOptions.Center);
            SetProtectedField(tmp, "m_VerticalAlignment", VerticalAlignmentOptions.Middle);
            tmp.ForceMeshUpdate(true, true);

            var rt = new RenderTexture(400, 200, 16, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(400, 200, TextureFormat.RGBA32, false);
            m_Created.Add(rt);
            m_Created.Add(tex);

            float MeasureCentroidX()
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
                double sumX = 0;
                double sumW = 0;
                for (int y = 0; y < rt.height; y++)
                {
                    for (int x = 0; x < rt.width; x++)
                    {
                        Color32 c = pixels[y * rt.width + x];
                        int darkness = 255 - ((c.r + c.g + c.b) / 3);
                        if (darkness > 20)
                        {
                            sumX += x * darkness;
                            sumW += darkness;
                        }
                    }
                }
                Assert.Greater(sumW, 100.0, "Expected dark text ink pixels in GPU readback.");
                return (float)(sumX / sumW);
            }

            float centeredX = MeasureCentroidX();
            Assert.That(centeredX, Is.InRange(180f, 220f),
                $"Centered text ink centroid X={centeredX:F1} should be near image center (200).");

            // Control: switch to Left alignment and verify centroid moves strongly left.
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Left;
            tmp.ForceMeshUpdate(true, true);
            float leftX = MeasureCentroidX();
            Assert.Less(leftX, centeredX - 50f,
                $"Left-aligned control centroid X={leftX:F1} should be significantly left of centered X={centeredX:F1}.");
        }
    }
}
