// Clean-room Unbound UGUI/TMP EditMode regression tests for dynamic 1x1 cleared SDF
// font atlas population and AutoSize single-token wrapping (MIT License)
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace TMPro.EditModeTests
{
    public class TextMeshProDynamicClearedAtlasAndAutoSizeEditModeTests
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
            Assert.IsNotNull(m_SourceFont);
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
            Assert.IsNotNull(fi);
            fi.SetValue(target, value);
        }

        private TMP_FontAsset CreateClearedDynamicFont(bool multiAtlas, int atlasSize = 512, int pointSize = 64)
        {
            var tex0 = new Texture2D(1, 1, TextureFormat.Alpha8, false);
            tex0.SetPixels32(new[] { new Color32(255, 255, 255, 0) });
            tex0.Apply(false, false);
            m_Created.Add(tex0);

            FontEngine.InitializeFontEngine();
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(m_SourceFont, pointSize));

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = "EditModeClearedDynamicSDF";
            SetFontField(fa, "m_SourceFontFile", m_SourceFont);
            fa.faceInfo = FontEngine.GetFaceInfo();
            fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fa.isMultiAtlasTexturesEnabled = multiAtlas;
            fa.clearDynamicDataOnBuild = true;
            SetFontField(fa, "m_AtlasWidth", atlasSize);
            SetFontField(fa, "m_AtlasHeight", atlasSize);
            SetFontField(fa, "m_AtlasPadding", 9);
            SetFontField(fa, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
            SetFontField(fa, "m_GlyphTable", new List<Glyph>());
            SetFontField(fa, "m_CharacterTable", new List<TMP_Character>());
            SetFontField(fa, "m_UsedGlyphRects", new List<GlyphRect>());
            SetFontField(fa, "m_FreeGlyphRects", new List<GlyphRect> { new GlyphRect(0, 0, atlasSize - 1, atlasSize - 1) });
            fa.atlasTextures = new[] { tex0 };
            SetFontField(fa, "m_AtlasTextureIndex", 0);
            fa.ReadFontAssetDefinition();
            m_Created.Add(fa);
            return fa;
        }

        [Test]
        public void FractionalAdvances_TranslateCompletedGlyphsWithTheLine()
        {
            var font = TMP_FontAsset.CreateFontAsset(m_SourceFont, 86, 9, GlyphRenderMode.SDFAA,
                512, 512, AtlasPopulationMode.Dynamic, true);
            m_Created.Add(font);
            m_Created.Add(font.atlasTexture);
            m_Created.Add(font.material);
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvas);
            var go = new GameObject("Caption", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(canvas.transform, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = 17f;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.text = "Repeated fractional advances";
            var rect = text.rectTransform;
            rect.sizeDelta = new Vector2(570f, 60f);
            rect.pivot = new Vector2(0f, 1f);
            text.ForceMeshUpdate(true, true);

            var info = text.textInfo;
            Assert.AreEqual(1, info.lineCount);
            Assert.AreEqual(text.text.Length, info.characterCount);
            var original = (TMP_CharacterInfo[])info.characterInfo.Clone();
            rect.pivot = new Vector2(0.5f, 1f);
            text.ForceMeshUpdate(true, true);
            float shift = rect.rect.xMin;
            Assert.AreEqual(-285f, shift);
            Assert.AreEqual(text.text.Length, text.textInfo.characterCount);
            for (int i = 0; i < text.textInfo.characterCount; ++i)
            {
                var current = text.textInfo.characterInfo[i];
                Assert.AreEqual(original[i].origin + shift, current.origin);
                Assert.AreEqual(original[i].xAdvance + shift, current.xAdvance);
                if (!current.isVisible) continue;
                var vertices = text.textInfo.meshInfo[current.materialReferenceIndex].vertices;
                Assert.AreEqual(original[i].bottomLeft.x + shift, vertices[current.vertexIndex].x);
                Assert.AreEqual(original[i].topRight.x + shift, vertices[current.vertexIndex + 2].x);
            }
        }

        [Test]
        public void EditMode_DynamicClearedAtlas_1x1_ReinitializesInPlaceForSingleAndMultiAtlas()
        {
            foreach (bool multi in new[] { false, true })
            {
                var font = CreateClearedDynamicFont(multi, 512, 64);
                var tex0 = font.atlasTextures[0];
                Assert.AreEqual(1, tex0.width);

                Assert.IsTrue(font.TryAddCharacters("HOLD TO PLAY"));
                Assert.AreEqual(512, tex0.width, $"multi={multi}: atlas0 must resize in-place to 512.");
                Assert.AreEqual(512, tex0.height, $"multi={multi}: atlas0 must resize in-place to 512.");
                Assert.AreEqual(1, font.atlasTextureCount, $"multi={multi}: no spurious overflow atlas.");

                Assert.IsTrue(font.characterLookupTable.TryGetValue('H', out var chH));
                Assert.AreEqual(0, chH.glyph.atlasIndex);
                Assert.Greater(chH.glyph.glyphRect.width, 0);
                Assert.Greater(chH.glyph.glyphRect.height, 0);

                Color32[] px = tex0.GetPixels32();
                Assert.AreEqual(0, px[px.Length - 1].a, $"multi={multi}: empty atlas corner must have alpha 0.");
            }
        }

        [Test]
        public void EditMode_AutoSize_SingleTokenLooser_StaysOnOneLine_MultiWordWraps()
        {
            var fa = TMP_FontAsset.CreateFontAsset(m_SourceFont, 86, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            Assert.IsNotNull(fa);
            m_Created.Add(fa);
            if (fa.atlasTexture != null) m_Created.Add(fa.atlasTexture);
            if (fa.material != null) m_Created.Add(fa.material);
            fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZ !?", true);

            var canvasGo = new GameObject("EditAutoCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var go = new GameObject("EditAutoText", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(canvasGo.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200f, 150f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = fa;
            tmp.fontSharedMaterial = fa.material;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 10f;
            tmp.fontSizeMax = 100f;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;

            tmp.text = "LOOSER!";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, tmp.textInfo.lineCount, "Single-token 'LOOSER!' must remain on 1 line.");
            Assert.AreEqual(44.95f, tmp.fontSize, 0.25f);

            rt.sizeDelta = new Vector2(200f, 120f);
            tmp.text = "HOLD TO PLAY";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.lineCount, "Multi-word 'HOLD TO PLAY' must still wrap across spaces.");
            Assert.AreEqual(48.40f, tmp.fontSize, 0.35f);
        }
    }
}
