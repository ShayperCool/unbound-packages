// Clean-room Unbound UGUI/TMP fontWeightTable, boldSpacing & TMP_SubMeshUI/TMP_SubMesh regression tests (MIT License)
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class TextMeshProFontWeightTableAndSubMeshRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();
        private TMP_FontAsset m_RegFont;
        private TMP_FontAsset m_BoldFont;
        private TMP_FontAsset m_ItalicFont;
        private TMP_FontAsset m_BoldItalicFont;

        [SetUp]
        public void SetUp()
        {
            ShaderUtilities.GetShaderPropertyIDs();
            Font baseFont = Resources.Load<Font>("TestFont")
                            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                            ?? Font.CreateDynamicFontFromOSFont("Liberation Sans", 77);
            Assert.IsNotNull(baseFont, "A test Font must be available.");

            m_RegFont = CreateTestFont(baseFont, "Reg77", 77, "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ", 0f, 7f);
            m_BoldFont = CreateTestFont(baseFont, "Bold74", 74, "ABCDEFGHIJKLMNOPQRSTUVWX ", 0f, 7f);
            m_ItalicFont = CreateTestFont(baseFont, "Italic77", 77, "ABCDEFGHIJKLMNOPQRSTUVWXYZ ", 0f, 7f);
            m_BoldItalicFont = CreateTestFont(baseFont, "BoldItalic74", 74, "ABCDEFGHIJKLMNOPQRSTUVWXYZ ", 0f, 7f);

            // Give boldFont distinct horizontal advances so tests unambiguously prove which font supplied each glyph
            foreach (var ch in m_BoldFont.characterTable)
            {
                if (ch?.glyph != null)
                {
                    var m = ch.glyph.metrics;
                    m.horizontalAdvance *= 1.08f;
                    ch.glyph.metrics = m;
                }
            }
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
            m_RegFont = null;
            m_BoldFont = null;
            m_ItalicFont = null;
            m_BoldItalicFont = null;
        }

        private TMP_FontAsset CreateTestFont(Font source, string name, int ptSize, string chars, float normalSpacing, float boldSpacing)
        {
            var fa = TMP_FontAsset.CreateFontAsset(source, ptSize, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            Assert.IsNotNull(fa);
            fa.name = name;
            fa.getFontFeatures = false;
            fa.normalStyle = 0f;
            fa.boldStyle = 0.75f;
            fa.normalSpacingOffset = normalSpacing;
            fa.boldSpacing = boldSpacing;
            fa.TryAddCharacters(chars, false);
            m_Created.Add(fa);
            if (fa.atlasTexture != null) m_Created.Add(fa.atlasTexture);
            if (fa.material != null)
            {
                fa.material.name = name + " Material";
                m_Created.Add(fa.material);
            }
            return fa;
        }

        private TextMeshProUGUI CreateUGUI(float width = 400f, float height = 90.9749f)
        {
            var canvasGo = new GameObject("Canvas_WT", typeof(RectTransform), typeof(Canvas));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            m_Created.Add(canvasGo);

            var go = new GameObject("TMP_WT", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(canvasGo.transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = m_RegFont;
            tmp.fontSharedMaterial = m_RegFont.material;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.enableKerning = false;
            tmp.enableAutoSizing = false;
            return tmp;
        }

        [Test]
        public void BoldStyle_WithoutWeightTable_AppliesSyntheticBoldAndBoldSpacing()
        {
            var tmp = CreateUGUI();
            tmp.fontSize = 75.8f;
            tmp.text = "Loading";
            tmp.fontStyle = FontStyles.UpperCase;
            tmp.ForceMeshUpdate(true, true);
            float normalLAdv = tmp.textInfo.characterInfo[0].xAdvance - tmp.textInfo.characterInfo[0].origin;

            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            m_RegFont.boldSpacing = 7f;
            tmp.ForceMeshUpdate(true, true);

            var ti = tmp.textInfo;
            Assert.AreEqual(1, ti.materialCount);
            Assert.AreEqual(0, tmp.transform.childCount);
            Assert.AreEqual(28, ti.meshInfo[0].vertexCount);
            Assert.Less(ti.meshInfo[0].uvs0[0].w, 0f, "Synthetic bold must encode negative uv0.w.");
            float boldLAdv = ti.characterInfo[0].xAdvance - ti.characterInfo[0].origin;
            Assert.AreEqual(normalLAdv + 7f * 75.8f * 0.01f, boldLAdv, 0.02f, "Synthetic bold must add boldSpacing * fontSize * 0.01.");
        }

        [Test]
        public void BoldStyle_WithWeightTable_UsesBoldTypeface_SkipsBoldSpacing_AndSpawnsSubMeshUI()
        {
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;
            var tmp = CreateUGUI();
            tmp.fontSize = 75.8f;
            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tmp.text = "Loading";
            tmp.ForceMeshUpdate(true, true);

            var ti = tmp.textInfo;
            Assert.AreEqual(2, ti.materialCount, "Alternative bold typeface must occupy material slot 1.");
            Assert.AreEqual(0, ti.meshInfo[0].vertexCount, "Primary slot must have 0 verts when all glyphs come from bold weight.");
            Assert.AreEqual(28, ti.meshInfo[1].vertexCount, "SubMesh slot 1 must contain all 7 glyph quads (28 verts).");
            Assert.Greater(ti.meshInfo[1].uvs0[0].w, 0f, "Real bold typeface must NOT set synthetic-bold negative uv0.w.");
            Assert.AreEqual(1, tmp.transform.childCount, "TMP_SubMeshUI child must be created.");

            var sub = tmp.transform.GetChild(0).GetComponent<TMP_SubMeshUI>();
            Assert.IsNotNull(sub);
            Assert.AreSame(m_BoldFont, sub.fontAsset);
            Assert.AreSame(m_BoldFont.material, sub.sharedMaterial);
            Assert.IsNotNull(sub.mesh);
            Assert.Greater(sub.mesh.triangles.Length, 0);

            // Glyph advance must match boldFont's metrics scaled by 75.8/74 with ZERO boldSpacing added
            float expectedScale = 75.8f / m_BoldFont.faceInfo.pointSize;
            float boldGlyphAdv = m_BoldFont.characterLookupTable['L'].glyph.metrics.horizontalAdvance;
            var ch0 = ti.characterInfo[0];
            Assert.AreSame(m_BoldFont, ch0.fontAsset);
            Assert.AreEqual(1, ch0.materialReferenceIndex);
            Assert.AreEqual(expectedScale, ch0.scale, 1e-4f);
            Assert.AreEqual(boldGlyphAdv * expectedScale, ch0.xAdvance - ch0.origin, 0.02f,
                "Real bold typeface must NOT add boldSpacing.");

            // textBounds must be valid across submesh even when meshInfo[0] has 0 verts
            Assert.Greater(tmp.textBounds.size.x, 100f);
            Assert.AreEqual(ch0.origin, tmp.textBounds.min.x, 0.05f);
            Assert.AreEqual(ti.characterInfo[6].xAdvance, tmp.textBounds.max.x, 0.05f);

            // Control: normalSpacingOffset on boldFont applies, while boldSpacing on both fonts is ignored
            m_RegFont.normalSpacingOffset = 3f;
            m_RegFont.boldSpacing = 15f;
            m_BoldFont.normalSpacingOffset = 5f;
            m_BoldFont.boldSpacing = 20f;
            tmp.ForceMeshUpdate(true, true);
            float advWithOffset = ti.characterInfo[0].xAdvance - ti.characterInfo[0].origin;
            Assert.AreEqual(boldGlyphAdv * expectedScale + 5f * 75.8f * 0.01f, advWithOffset, 0.02f,
                "Alternative typeface must use its own normalSpacingOffset and ignore boldSpacing on both fonts.");
        }

        [Test]
        public void MixedRichText_SplitsSlots_AndShrinkRegrowPreservesSubMeshTriangles()
        {
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;
            var tmp = CreateUGUI();
            tmp.fontSize = 36f;
            tmp.fontStyle = FontStyles.Normal;
            tmp.text = "AB<b>CD</b>EF";
            tmp.ForceMeshUpdate(true, true);

            var ti = tmp.textInfo;
            Assert.AreEqual(2, ti.materialCount);
            Assert.AreEqual(16, ti.meshInfo[0].vertexCount, "A,B,E,F belong to primary slot 0.");
            Assert.AreEqual(8, ti.meshInfo[1].vertexCount, "C,D belong to bold submesh slot 1.");
            Assert.AreSame(m_RegFont, ti.characterInfo[0].fontAsset);
            Assert.AreSame(m_BoldFont, ti.characterInfo[2].fontAsset);
            Assert.AreSame(m_BoldFont, ti.characterInfo[3].fontAsset);
            Assert.AreSame(m_RegFont, ti.characterInfo[4].fontAsset);
            Assert.Greater(ti.meshInfo[0].uvs0[0].w, 0f);
            Assert.Greater(ti.meshInfo[1].uvs0[0].w, 0f);

            // Shrink back to single material (no bold) -> slot 1 must clear its vertices without wiping triangles
            tmp.text = "ABCDEF";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, ti.materialCount);
            Assert.AreEqual(24, ti.meshInfo[0].vertexCount);
            Assert.AreEqual(0, ti.meshInfo[1].vertexCount);
            var sub = tmp.transform.GetChild(0).GetComponent<TMP_SubMeshUI>();
            Assert.AreEqual(Vector3.zero, sub.mesh.vertices[0], "Unused submesh vertices must be zeroed.");

            // Regrow back to bold -> must reuse existing child (no duplicate) with valid triangles
            tmp.text = "AB<b>CD</b>EF";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, tmp.transform.childCount, "SubMesh child must be reused without duplication.");
            Assert.AreEqual(2, ti.materialCount);
            Assert.AreEqual(8, ti.meshInfo[1].vertexCount);
            Assert.Greater(sub.mesh.triangles.Length, 0, "SubMesh index buffer must remain intact across shrink/regrow.");
        }

        [Test]
        public void StaticBoldWeight_MissingGlyph_FallsBackToPrimaryWithSyntheticBold()
        {
            m_BoldFont.atlasPopulationMode = AtlasPopulationMode.Static; // 'Z' was intentionally omitted in SetUp
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;
            var tmp = CreateUGUI();
            tmp.fontSize = 36f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.text = "AZ";
            tmp.ForceMeshUpdate(true, true);

            var ti = tmp.textInfo;
            Assert.AreEqual(2, ti.materialCount);
            Assert.AreSame(m_BoldFont, ti.characterInfo[0].fontAsset);
            Assert.AreEqual(1, ti.characterInfo[0].materialReferenceIndex);
            Assert.Greater(ti.meshInfo[1].uvs0[0].w, 0f, "'A' from real bold weight must have positive uv0.w.");

            Assert.AreSame(m_RegFont, ti.characterInfo[1].fontAsset);
            Assert.AreEqual(0, ti.characterInfo[1].materialReferenceIndex);
            Assert.Less(ti.meshInfo[0].uvs0[0].w, 0f, "'Z' fallen back to primary must use synthetic bold (negative uv0.w).");

            float regZAdv = m_RegFont.characterLookupTable['Z'].glyph.metrics.horizontalAdvance * (36f / m_RegFont.faceInfo.pointSize);
            float actualZAdv = ti.characterInfo[1].xAdvance - ti.characterInfo[1].origin;
            Assert.AreEqual(regZAdv + m_RegFont.boldSpacing * 36f * 0.01f, actualZAdv, 0.02f,
                "Fallback glyph rendered with synthetic bold must still include boldSpacing.");
        }

        [Test]
        public void FontWeightBold_Italic_And_BoldItalic_ResolveWeightTableEntries()
        {
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;
            m_RegFont.fontWeightTable[7].italicTypeface = m_BoldItalicFont;
            m_RegFont.fontWeightTable[4].italicTypeface = m_ItalicFont;
            var tmp = CreateUGUI();
            tmp.fontSize = 36f;
            tmp.text = "AB";

            // FontWeight.Bold with FontStyles.Normal
            tmp.fontStyle = FontStyles.Normal;
            tmp.fontWeight = FontWeight.Bold;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreSame(m_BoldFont, tmp.textInfo.characterInfo[0].fontAsset);
            Assert.AreEqual(FontStyles.Normal, tmp.textInfo.characterInfo[0].style);
            Assert.Greater(tmp.textInfo.meshInfo[1].uvs0[0].w, 0f);

            // Italic
            tmp.fontWeight = FontWeight.Regular;
            tmp.fontStyle = FontStyles.Italic;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreSame(m_ItalicFont, tmp.textInfo.characterInfo[0].fontAsset);

            // Bold | Italic
            tmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
            tmp.ForceMeshUpdate(true, true);
            Assert.AreSame(m_BoldItalicFont, tmp.textInfo.characterInfo[0].fontAsset);
        }

        [Test]
        public void AutoSize_WidthConstrained_WithBoldWeight_UsesBoldMetricsWithoutBoldSpacingInflation()
        {
            m_RegFont.boldSpacing = 30f; // Exaggerated boldSpacing to make any leak unmistakable
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;

            var tmp = CreateUGUI(200f, 50f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 18f;
            tmp.fontSizeMax = 120f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tmp.text = "Loading";
            tmp.ForceMeshUpdate(true, true);
            float sizeWithWeight = tmp.fontSize;

            // Control: removing weight table activates synthetic bold + boldSpacing=30, shrinking AutoSize significantly
            m_RegFont.fontWeightTable[7].regularTypeface = null;
            tmp.ForceMeshUpdate(true, true);
            float sizeWithoutWeight = tmp.fontSize;

            Assert.Greater(sizeWithWeight, sizeWithoutWeight + 5f,
                $"Real bold typeface must not incur boldSpacing=30 shrinkage (with={sizeWithWeight}, without={sizeWithoutWeight}).");
        }

        [Test]
        public void TextMeshPro3D_WithBoldWeightTable_SpawnsTMPSubMesh()
        {
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;
            var go = new GameObject("TMP3D_WT", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(go);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = m_RegFont;
            tmp.fontSharedMaterial = m_RegFont.material;
            tmp.fontSize = 36f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.text = "HI";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(2, tmp.textInfo.materialCount);
            Assert.AreEqual(1, tmp.transform.childCount);
            var sub = tmp.transform.GetChild(0).GetComponent<TMP_SubMesh>();
            Assert.IsNotNull(sub);
            Assert.AreSame(m_BoldFont, sub.fontAsset);
            Assert.AreSame(m_BoldFont.material, sub.renderer.sharedMaterial);
            Assert.IsNotNull(sub.meshFilter.sharedMesh);
            Assert.AreEqual(8, tmp.textInfo.meshInfo[1].vertexCount);
        }

        [Test]
        public void SteadyState_WeightTableForceMeshUpdate_ZeroBytesGC()
        {
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;
            var tmp = CreateUGUI();
            tmp.fontSize = 48f;
            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tmp.text = "LOADING";
            // Warm up all buffers & submesh
            tmp.ForceMeshUpdate(true, true);
            tmp.ForceMeshUpdate(true, true);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++)
                tmp.ForceMeshUpdate(true, false);
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, alloc, $"Weight-table steady-state ForceMeshUpdate allocated {alloc} B (must be 0 B).");
        }

        [UnityTest]
        public IEnumerator TextMeshProUGUI_DisableEnableAndComponentDestroy_ManageSubMeshLifecycleCleanly()
        {
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;
            var tmp = CreateUGUI();
            var hostGo = tmp.gameObject;
            tmp.fontSize = 48f;
            tmp.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            tmp.text = "LOADING";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(1, hostGo.transform.childCount);
            var sub = hostGo.transform.GetChild(0).GetComponent<TMP_SubMeshUI>();
            Assert.IsNotNull(sub);
            Assert.IsTrue(sub.enabled);

            // Disabling the TextMeshProUGUI component must disable its submesh and clear its CanvasRenderer
            tmp.enabled = false;
            Assert.IsFalse(sub.enabled, "Disabling TextMeshProUGUI must disable TMP_SubMeshUI.");
            Assert.AreEqual(0, sub.canvasRenderer.materialCount,
                "Disabled TMP_SubMeshUI must not leave a stale material on CanvasRenderer.");

            // Re-enabling must restore the submesh cleanly
            tmp.enabled = true;
            tmp.ForceMeshUpdate(true, true);
            Assert.IsTrue(sub.enabled, "Re-enabling TextMeshProUGUI must re-enable TMP_SubMeshUI.");
            Assert.AreEqual(1, sub.canvasRenderer.materialCount);

            // ClearMesh must also reset textBounds
            tmp.ClearMesh(true);
            Assert.AreEqual(Vector3.zero, tmp.textBounds.size, "ClearMesh must clear stale textBounds.");

            // Destroying ONLY the TextMeshProUGUI component on a live GameObject must disable immediately and destroy child TMP_SubMeshUI
            UnityEngine.Object.DestroyImmediate(tmp);
            Assert.IsFalse(sub.enabled, "SubMeshUI must be disabled immediately when parent TextMeshProUGUI is destroyed.");
            yield return null;
            Assert.IsTrue(hostGo != null, "Host GameObject should still exist.");
            Assert.IsTrue(sub == null, "Child TMP_SubMeshUI must be destroyed.");
            Assert.AreEqual(0, hostGo.transform.childCount, "Destroying TextMeshProUGUI component must clean up child TMP_SubMeshUI objects.");
        }

        [UnityTest]
        public IEnumerator TextMeshPro3D_DisableEnableAndComponentDestroy_ManageSubMeshLifecycleCleanly()
        {
            m_RegFont.fontWeightTable[7].regularTypeface = m_BoldFont;
            var hostGo = new GameObject("TMP3D_Lifecycle", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(hostGo);
            var tmp = hostGo.AddComponent<TextMeshPro>();
            tmp.font = m_RegFont;
            tmp.fontSharedMaterial = m_RegFont.material;
            tmp.fontSize = 36f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.text = "HI";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(1, hostGo.transform.childCount);
            var sub = hostGo.transform.GetChild(0).GetComponent<TMP_SubMesh>();
            Assert.IsNotNull(sub);
            Assert.IsTrue(sub.renderer.enabled);

            tmp.enabled = false;
            Assert.IsFalse(sub.renderer.enabled, "Disabling 3D TextMeshPro must disable submesh MeshRenderer.");

            tmp.enabled = true;
            Assert.IsTrue(sub.renderer.enabled, "Re-enabling 3D TextMeshPro must re-enable submesh MeshRenderer.");

            UnityEngine.Object.DestroyImmediate(tmp);
            Assert.IsFalse(sub.renderer.enabled, "SubMesh renderer must be disabled immediately when parent TextMeshPro is destroyed.");
            yield return null;
            Assert.IsTrue(hostGo != null);
            Assert.IsTrue(sub == null, "Child TMP_SubMesh must be destroyed.");
            Assert.AreEqual(0, hostGo.transform.childCount, "Destroying 3D TextMeshPro component must destroy child TMP_SubMesh objects.");
        }
    }
}
