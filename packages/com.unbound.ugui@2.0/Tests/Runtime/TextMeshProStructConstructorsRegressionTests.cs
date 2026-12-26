// Clean-room Unbound UGUI/TMP regression tests for TMP struct constructors and related members (MIT License)
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace TMPro.Tests
{
    public class TextMeshProStructConstructorsRegressionTests
    {
        private readonly List<Object> m_Created = new List<Object>();
        private TMP_FontAsset m_FontAsset;

        private void EnsureFontAsset()
        {
            if (m_FontAsset != null)
                return;

            ShaderUtilities.GetShaderPropertyIDs();
            Font sourceFont = Resources.Load<Font>("TestFont");
            if (sourceFont == null)
                sourceFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (sourceFont == null)
                sourceFont = Font.CreateDynamicFontFromOSFont("Liberation Sans", 36);
            Assert.IsNotNull(sourceFont, "A test Font must be available.");

            m_FontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                48,
                6,
                GlyphRenderMode.SDFAA,
                512,
                512,
                AtlasPopulationMode.Dynamic,
                true
            );
            Assert.IsNotNull(m_FontAsset, "TMP_FontAsset.CreateFontAsset returned null");
            m_Created.Add(m_FontAsset);
            if (m_FontAsset.atlasTexture != null)
                m_Created.Add(m_FontAsset.atlasTexture);

            if (m_FontAsset.material == null)
            {
                Shader shader = Shader.Find("TextMeshPro/Mobile/Distance Field")
                                ?? Shader.Find("TextMeshPro/Distance Field")
                                ?? Shader.Find("UI/Default")
                                ?? Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    var mat = new Material(shader);
                    if (m_FontAsset.atlasTexture != null)
                        mat.SetTexture(ShaderUtilities.ID_MainTex, m_FontAsset.atlasTexture);
                    m_FontAsset.material = mat;
                    m_Created.Add(mat);
                }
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
        }

        private TextMeshProUGUI CreateTmpText(string text)
        {
            EnsureFontAsset();
            var canvasGo = new GameObject("TmpGradientCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var textGo = new GameObject("TmpGradientText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            m_Created.Add(textGo);
            textGo.transform.SetParent(canvasGo.transform, false);
            var rt = textGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400f, 120f);

            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.font = m_FontAsset;
            tmp.fontSize = 36f;
            tmp.color = Color.white;
            tmp.text = text;
            return tmp;
        }

        [Test]
        public void TextMeshProUGUI_WithColorGradientPreset_ProducesExactNonZeroCornerVertexColors()
        {
            var tmp = CreateTmpText("ABC");

            var preset = ScriptableObject.CreateInstance<TMP_ColorGradient>();
            m_Created.Add(preset);
            preset.colorMode = ColorMode.FourCornersGradient;
            preset.topLeft = new Color(1.0f, 0.2f, 0.1f, 0.9f);
            preset.topRight = new Color(0.2f, 0.9f, 0.3f, 0.8f);
            preset.bottomLeft = new Color(0.1f, 0.4f, 1.0f, 0.7f);
            preset.bottomRight = new Color(0.9f, 0.8f, 0.1f, 1.0f);

            tmp.enableVertexGradient = true;
            tmp.colorGradientPreset = preset;
            tmp.ForceMeshUpdate(true, true);

            var textInfo = tmp.textInfo;
            Assert.GreaterOrEqual(textInfo.characterCount, 3, "Expected glyphs for 'ABC'");

            Color32 expectedBL = preset.bottomLeft;
            Color32 expectedTL = preset.topLeft;
            Color32 expectedTR = preset.topRight;
            Color32 expectedBR = preset.bottomRight;

            int visibleChecked = 0;
            for (int i = 0; i < textInfo.characterCount; i++)
            {
                var ci = textInfo.characterInfo[i];
                if (!ci.isVisible)
                    continue;
                visibleChecked++;

                var colors = textInfo.meshInfo[ci.materialReferenceIndex].colors32;
                int v = ci.vertexIndex;

                // Vertex order in TMP quads: 0=bottomLeft, 1=topLeft, 2=topRight, 3=bottomRight
                Assert.Greater(colors[v].a, 0, $"Glyph {i} bottomLeft alpha must be non-zero");
                Assert.AreEqual(expectedBL, colors[v], $"Glyph {i} bottomLeft color mismatch");
                Assert.AreEqual(expectedTL, colors[v + 1], $"Glyph {i} topLeft color mismatch");
                Assert.AreEqual(expectedTR, colors[v + 2], $"Glyph {i} topRight color mismatch");
                Assert.AreEqual(expectedBR, colors[v + 3], $"Glyph {i} bottomRight color mismatch");
            }
            Assert.AreEqual(3, visibleChecked, "Expected 3 visible glyphs for 'ABC'");

            // Control 1: default colorGradient (without preset) relies on new VertexGradient(Color.white)
            tmp.colorGradientPreset = null;
            tmp.ForceMeshUpdate(true, true);
            var defaultCi = tmp.textInfo.characterInfo[0];
            var defaultColors = tmp.textInfo.meshInfo[defaultCi.materialReferenceIndex].colors32;
            Color32 white32 = new Color32(255, 255, 255, 255);
            Assert.AreEqual(white32, defaultColors[defaultCi.vertexIndex], "Default VertexGradient(Color.white) bottomLeft must be opaque white");
            Assert.AreEqual(white32, defaultColors[defaultCi.vertexIndex + 1], "Default VertexGradient(Color.white) topLeft must be opaque white");
            Assert.AreEqual(white32, defaultColors[defaultCi.vertexIndex + 2], "Default VertexGradient(Color.white) topRight must be opaque white");
            Assert.AreEqual(white32, defaultColors[defaultCi.vertexIndex + 3], "Default VertexGradient(Color.white) bottomRight must be opaque white");

            // Control 2: lineExtents populated via new Extents(min, max) must be non-zero
            Assert.Greater(tmp.textInfo.lineCount, 0);
            var lineExtents = tmp.textInfo.lineInfo[0].lineExtents;
            Assert.Greater(lineExtents.max.x, lineExtents.min.x, "lineExtents width must be positive");
            Assert.Greater(lineExtents.max.y, lineExtents.min.y, "lineExtents height must be positive");
        }

        [Test]
        public void TextMeshProUGUI_WithColorGradientPreset_GpuPixelReadback_RendersVisibleGradientInk()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("GPU pixel readback requires a graphics device.");

            EnsureFontAsset();

            var camGo = new GameObject("TmpGradientCamera", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 64f;
            cam.nearClipPlane = -100f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = new GameObject("TmpGradientGpuCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var canvasRt = canvasGo.GetComponent<RectTransform>();
            canvasRt.position = Vector3.zero;
            canvasRt.sizeDelta = new Vector2(128f, 128f);

            var textGo = new GameObject("TmpGradientGpuText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            m_Created.Add(textGo);
            textGo.transform.SetParent(canvasGo.transform, false);
            var rt = textGo.GetComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(128f, 128f);

            var preset = ScriptableObject.CreateInstance<TMP_ColorGradient>();
            m_Created.Add(preset);
            preset.colorMode = ColorMode.FourCornersGradient;
            preset.topLeft = Color.red;
            preset.topRight = Color.red;
            preset.bottomLeft = Color.blue;
            preset.bottomRight = Color.blue;

            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.font = m_FontAsset;
            tmp.fontSize = 80f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.enableVertexGradient = true;
            tmp.colorGradientPreset = preset;
            tmp.text = "H";
            tmp.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();

            var rtTex = new RenderTexture(128, 128, 16, RenderTextureFormat.ARGB32);
            m_Created.Add(rtTex);
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            m_Created.Add(tex);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rtTex;
                cam.Render();
                RenderTexture.active = rtTex;
                tex.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                tex.Apply(false, false);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
            }

            Color32[] pixels = tex.GetPixels32();
            int redTopPx = 0;
            int blueBottomPx = 0;
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    Color32 c = pixels[y * 128 + x];
                    if (y >= 64 && c.r > 120 && c.r > c.b + 40)
                        redTopPx++;
                    if (y < 64 && c.b > 120 && c.b > c.r + 40)
                        blueBottomPx++;
                }
            }

            Assert.Greater(redTopPx, 50, $"Expected visible red gradient pixels in upper half, got {redTopPx} (stubbed VertexGradient yields 0).");
            Assert.Greater(blueBottomPx, 50, $"Expected visible blue gradient pixels in lower half, got {blueBottomPx} (stubbed VertexGradient yields 0).");
        }

        [Test]
        public void VertexGradient_Constructors_AssignAllCorners()
        {
            var singleColor = new Color(0.25f, 0.5f, 0.75f, 0.9f);
            var uniform = new VertexGradient(singleColor);
            Assert.AreEqual(singleColor, uniform.topLeft);
            Assert.AreEqual(singleColor, uniform.topRight);
            Assert.AreEqual(singleColor, uniform.bottomLeft);
            Assert.AreEqual(singleColor, uniform.bottomRight);

            var tl = new Color(1f, 0f, 0f, 1f);
            var tr = new Color(0f, 1f, 0f, 0.8f);
            var bl = new Color(0f, 0f, 1f, 0.6f);
            var br = new Color(1f, 1f, 0f, 0.4f);
            var fourCorner = new VertexGradient(tl, tr, bl, br);
            Assert.AreEqual(tl, fourCorner.topLeft);
            Assert.AreEqual(tr, fourCorner.topRight);
            Assert.AreEqual(bl, fourCorner.bottomLeft);
            Assert.AreEqual(br, fourCorner.bottomRight);
        }

        [Test]
        public void TMP_Offset_ConstructorsPropertiesAndOperators()
        {
            var hv = new TMP_Offset(3.5f, -2.25f);
            Assert.AreEqual(3.5f, hv.left);
            Assert.AreEqual(3.5f, hv.right);
            Assert.AreEqual(-2.25f, hv.top);
            Assert.AreEqual(-2.25f, hv.bottom);
            Assert.AreEqual(3.5f, hv.horizontal);
            Assert.AreEqual(-2.25f, hv.vertical);

            var lrtb = new TMP_Offset(1f, 2f, 3f, 4f);
            Assert.AreEqual(1f, lrtb.left);
            Assert.AreEqual(2f, lrtb.right);
            Assert.AreEqual(3f, lrtb.top);
            Assert.AreEqual(4f, lrtb.bottom);

            lrtb.left = 5f;
            lrtb.right = 6f;
            lrtb.top = 7f;
            lrtb.bottom = 8f;
            Assert.AreEqual(new TMP_Offset(5f, 6f, 7f, 8f), lrtb);

            lrtb.horizontal = 9f;
            lrtb.vertical = 10f;
            Assert.AreEqual(9f, lrtb.left);
            Assert.AreEqual(9f, lrtb.right);
            Assert.AreEqual(10f, lrtb.top);
            Assert.AreEqual(10f, lrtb.bottom);

            Assert.AreEqual(new TMP_Offset(0f, 0f, 0f, 0f), TMP_Offset.zero);

            var scaled = new TMP_Offset(1f, -2f, 3f, 4f) * 2.5f;
            Assert.AreEqual(new TMP_Offset(2.5f, -5f, 7.5f, 10f), scaled);

            var a = new TMP_Offset(1f, 2f, 3f, 4f);
            var b = new TMP_Offset(1f, 2f, 3f, 4f);
            var c = new TMP_Offset(1f, 2f, 3f, 5f);
            Assert.IsTrue(a == b);
            Assert.IsFalse(a != b);
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a.Equals((object)b));
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.IsFalse(a == c);
            Assert.IsTrue(a != c);
            Assert.IsFalse(a.Equals(c));
            Assert.IsFalse(a.Equals("not an offset"));
        }

        [Test]
        public void TMP_GlyphValueRecord_And_AdjustmentRecord_ConstructorsAndOperators()
        {
            var recA = new TMP_GlyphValueRecord(1.5f, -2.5f, 3.25f, 0.75f);
            Assert.AreEqual(1.5f, recA.xPlacement);
            Assert.AreEqual(-2.5f, recA.yPlacement);
            Assert.AreEqual(3.25f, recA.xAdvance);
            Assert.AreEqual(0.75f, recA.yAdvance);

            var recB = new TMP_GlyphValueRecord(0.5f, 1.5f, -0.25f, 1.25f);
            var sum = recA + recB;
            Assert.AreEqual(2.0f, sum.xPlacement);
            Assert.AreEqual(-1.0f, sum.yPlacement);
            Assert.AreEqual(3.0f, sum.xAdvance);
            Assert.AreEqual(2.0f, sum.yAdvance);

            recA.xPlacement = 10f;
            recA.yPlacement = 20f;
            recA.xAdvance = 30f;
            recA.yAdvance = 40f;
            Assert.AreEqual(10f, recA.xPlacement);
            Assert.AreEqual(20f, recA.yPlacement);
            Assert.AreEqual(30f, recA.xAdvance);
            Assert.AreEqual(40f, recA.yAdvance);

            var adj = new TMP_GlyphAdjustmentRecord(42u, sum);
            Assert.AreEqual(42u, adj.glyphIndex);
            Assert.AreEqual(sum.xPlacement, adj.glyphValueRecord.xPlacement);
            Assert.AreEqual(sum.yPlacement, adj.glyphValueRecord.yPlacement);
            Assert.AreEqual(sum.xAdvance, adj.glyphValueRecord.xAdvance);
            Assert.AreEqual(sum.yAdvance, adj.glyphValueRecord.yAdvance);

            adj.glyphIndex = 99u;
            adj.glyphValueRecord = recA;
            Assert.AreEqual(99u, adj.glyphIndex);
            Assert.AreEqual(30f, adj.glyphValueRecord.xAdvance);
        }

        [Test]
        public void GlyphPairKey_And_KerningPairKey_PackSecondInHigh16Bits()
        {
            var gp1 = new GlyphPairKey(65u, 86u);
            Assert.AreEqual(65u, gp1.firstGlyphIndex);
            Assert.AreEqual(86u, gp1.secondGlyphIndex);
            Assert.AreEqual((86u << 16) | 65u, gp1.key);

            var gp2 = new GlyphPairKey(86u, 65u);
            Assert.AreEqual((65u << 16) | 86u, gp2.key);
            Assert.AreNotEqual(gp1.key, gp2.key);

            var kp1 = new KerningPairKey(65u, 86u);
            Assert.AreEqual(65u, kp1.ascii_Left);
            Assert.AreEqual(86u, kp1.ascii_Right);
            Assert.AreEqual((86u << 16) | 65u, kp1.key);

            var kp2 = new KerningPairKey(86u, 65u);
            Assert.AreEqual((65u << 16) | 86u, kp2.key);
            Assert.AreNotEqual(kp1.key, kp2.key);
        }

        [Test]
        public void MeshExtents_Extents_CaretInfo_HighlightState_MarkPositionAdjustment_Constructors()
        {
            var min = new Vector2(-10.5f, -4.25f);
            var max = new Vector2(25.75f, 18.5f);

            var meshExtents = new Mesh_Extents(min, max);
            Assert.AreEqual(min, meshExtents.min);
            Assert.AreEqual(max, meshExtents.max);
            string meshStr = meshExtents.ToString();
            Assert.IsFalse(string.IsNullOrEmpty(meshStr));
            Assert.IsTrue(meshStr.Contains("Min") && meshStr.Contains("Max"), $"Unexpected Mesh_Extents.ToString(): {meshStr}");

            var extents = new Extents(min, max);
            Assert.AreEqual(min, extents.min);
            Assert.AreEqual(max, extents.max);
            string extStr = extents.ToString();
            Assert.IsFalse(string.IsNullOrEmpty(extStr));
            Assert.IsTrue(extStr.Contains("Min") && extStr.Contains("Max"), $"Unexpected Extents.ToString(): {extStr}");

            var caretLeft = new CaretInfo(7, CaretPosition.Left);
            Assert.AreEqual(7, caretLeft.index);
            Assert.AreEqual(CaretPosition.Left, caretLeft.position);

            var caretRight = new CaretInfo(12, CaretPosition.Right);
            Assert.AreEqual(12, caretRight.index);
            Assert.AreEqual(CaretPosition.Right, caretRight.position);

            var color1 = new Color32(10, 20, 30, 200);
            var color2 = new Color32(10, 20, 30, 201);
            var pad1 = new TMP_Offset(1f, 2f, 3f, 4f);
            var pad2 = new TMP_Offset(1f, 2f, 3f, 5f);
            var hs1 = new HighlightState(color1, pad1);
            var hs2 = new HighlightState(color1, pad1);
            var hsDiffColor = new HighlightState(color2, pad1);
            var hsDiffPad = new HighlightState(color1, pad2);

            Assert.AreEqual(color1, hs1.color);
            Assert.AreEqual(pad1, hs1.padding);
            Assert.IsTrue(hs1 == hs2);
            Assert.IsFalse(hs1 != hs2);
            Assert.IsTrue(hs1.Equals(hs2));
            Assert.IsTrue(hs1.Equals((object)hs2));
            Assert.AreEqual(hs1.GetHashCode(), hs2.GetHashCode());
            Assert.IsFalse(hs1 == hsDiffColor);
            Assert.IsTrue(hs1 != hsDiffColor);
            Assert.IsFalse(hs1 == hsDiffPad);
            Assert.IsTrue(hs1 != hsDiffPad);
            Assert.IsFalse(hs1.Equals("not a highlight state"));

            var mark = new MarkPositionAdjustment(-3.5f, 7.25f);
            Assert.AreEqual(-3.5f, mark.xPositionAdjustment);
            Assert.AreEqual(7.25f, mark.yPositionAdjustment);
            mark.xPositionAdjustment = 1.25f;
            mark.yPositionAdjustment = -4.75f;
            Assert.AreEqual(1.25f, mark.xPositionAdjustment);
            Assert.AreEqual(-4.75f, mark.yPositionAdjustment);
        }

        [Test]
        public void TMP_TextProcessingStack_ConstructorsAndOperations()
        {
            // Capacity constructor + Push/Pop/Peek/Grow
            var stack = new TMP_TextProcessingStack<int>(2);
            Assert.IsNotNull(stack.itemStack);
            Assert.AreEqual(2, stack.itemStack.Length);
            Assert.AreEqual(0, stack.index);
            Assert.AreEqual(0, stack.Count);
            Assert.AreEqual(0, stack.rolloverSize);

            stack.Push(10);
            stack.Push(20);
            stack.Push(30); // triggers resize past capacity 2
            Assert.AreEqual(3, stack.Count);
            Assert.AreEqual(30, stack.Peek());
            Assert.AreEqual(30, stack.current);
            Assert.AreEqual(30, stack.CurrentItem());
            Assert.AreEqual(20, stack.PreviousItem());
            Assert.AreEqual(30, stack.Pop());
            Assert.AreEqual(20, stack.Pop());
            Assert.AreEqual(10, stack.Pop());
            Assert.AreEqual(0, stack.Count);
            Assert.AreEqual(0, stack.Peek(), "Peek after popping all items must return default, not stale slot 0");
            Assert.AreEqual(0, stack.CurrentItem(), "CurrentItem after popping all items must return default");
            Assert.AreEqual(0, stack.Pop(), "Pop on empty stack must return default");

            // Reference-type stack clears popped slot
            var refStack = new TMP_TextProcessingStack<string>(2);
            refStack.Push("alpha");
            Assert.AreEqual("alpha", refStack.Pop());
            Assert.IsNull(refStack.itemStack[0], "Pop must clear popped slot to avoid pinning references");
            Assert.IsNull(refStack.Peek());

            // Clear resets stale slot values
            stack.Push(77);
            stack.Clear();
            Assert.AreEqual(0, stack.index);
            Assert.AreEqual(0, stack.Count);
            Assert.AreEqual(0, stack.Peek(), "Peek after Clear must return default");

            // Rollover constructor: Count clamps to rolloverSize and Pop stops cleanly at 0
            var rolling = new TMP_TextProcessingStack<int>(3, 3);
            Assert.IsNotNull(rolling.itemStack);
            Assert.AreEqual(3, rolling.itemStack.Length);
            Assert.AreEqual(3, rolling.rolloverSize);
            rolling.Push(1);
            rolling.Push(2);
            rolling.Push(3); // wraps index to 0
            Assert.AreEqual(3, rolling.Count);
            Assert.AreEqual(3, rolling.Peek());
            Assert.AreEqual(3, rolling.current);
            Assert.AreEqual(2, rolling.PreviousItem());
            rolling.Push(4); // overwrites slot 0
            Assert.AreEqual(3, rolling.itemStack.Length, "Rollover stack must not grow beyond rolloverSize");
            Assert.AreEqual(3, rolling.Count, "Rollover stack Count must clamp to rolloverSize");
            Assert.AreEqual(4, rolling.Peek());
            Assert.AreEqual(3, rolling.PreviousItem());
            Assert.AreEqual(4, rolling.Pop());
            Assert.AreEqual(3, rolling.Pop());
            Assert.AreEqual(2, rolling.Pop());
            Assert.AreEqual(0, rolling.Count);
            Assert.AreEqual(0, rolling.Pop(), "4th Pop on rolloverSize=3 stack must return default, not re-pop wrapped entries");
            Assert.AreEqual(0, rolling.Peek());

            // Rollover edge case: rolloverSize == 1 and SetDefault + Push/Pop
            var rollOne = new TMP_TextProcessingStack<int>(1, 1);
            rollOne.SetDefault(-1);
            Assert.AreEqual(-1, rollOne.Peek());
            rollOne.Push(5);
            Assert.AreEqual(1, rollOne.Count);
            Assert.AreEqual(5, rollOne.Peek());
            Assert.AreEqual(5, rollOne.PreviousItem());
            Assert.AreEqual(5, rollOne.Pop());
            Assert.AreEqual(-1, rollOne.Peek());

            // Default-initialized & zero-capacity & out-of-bounds index safety
            var defaultStack = default(TMP_TextProcessingStack<int>);
            Assert.AreEqual(0, defaultStack.Peek());
            Assert.AreEqual(0, defaultStack.PreviousItem());
            Assert.AreEqual(0, defaultStack.Pop());
            defaultStack.Push(123);
            Assert.AreEqual(123, defaultStack.Peek());

            var zeroCap = new TMP_TextProcessingStack<int>(0);
            Assert.AreEqual(0, zeroCap.Peek());
            zeroCap.Push(456);
            Assert.AreEqual(456, zeroCap.Pop());

            var negIdx = new TMP_TextProcessingStack<int>(2, 2);
            negIdx.index = -3;
            negIdx.Push(88);
            Assert.AreEqual(88, negIdx.Peek());
            Assert.AreEqual(88, negIdx.Pop());
            negIdx.rolloverSize = 0;
            negIdx.index = 99;
            Assert.AreEqual(0, negIdx.Peek());
            Assert.AreEqual(0, negIdx.Pop());

            // Pre-allocated array constructor + SetDefault/Add/Remove/Clear
            var backing = new int[4];
            var reused = new TMP_TextProcessingStack<int>(backing);
            Assert.AreSame(backing, reused.itemStack);
            Assert.AreEqual(0, reused.index);
            Assert.AreEqual(0, reused.Count);

            reused.SetDefault(99);
            Assert.AreEqual(1, reused.index);
            Assert.AreEqual(99, reused.CurrentItem());
            reused.Add(11);
            reused.Add(22);
            Assert.AreEqual(22, reused.CurrentItem());
            Assert.AreEqual(11, reused.PreviousItem());
            Assert.AreEqual(11, reused.Remove());
            Assert.AreEqual(99, reused.Remove());
            Assert.AreEqual(99, reused.Remove(), "Remove must clamp to baseline default item");

            reused.Clear();
            Assert.AreEqual(0, reused.index);
            Assert.AreEqual(0, reused.Count);
        }
    }
}
