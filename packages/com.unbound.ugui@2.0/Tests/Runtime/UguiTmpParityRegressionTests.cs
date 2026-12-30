// Clean-room Unbound UGUI & TMP parity regression tests (MIT License)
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
    public class UguiTmpParityRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();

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

        private GameObject CreateCanvas(float w = 800f, float h = 600f)
        {
            var go = new GameObject("ParityCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(go);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            return go;
        }

        private TMP_FontAsset CreateFixedMetricFont(out Texture2D atlasTex, out Material fontMat)
        {
            atlasTex = new Texture2D(128, 128, TextureFormat.Alpha8, false);
            m_Created.Add(atlasTex);

            Shader shader = Shader.Find("UI/Default") ?? Shader.Find("Sprites/Default");
            fontMat = shader != null ? new Material(shader) : null;
            if (fontMat != null)
            {
                if (fontMat.HasProperty(ShaderUtilities.ID_MainTex))
                    fontMat.SetTexture(ShaderUtilities.ID_MainTex, atlasTex);
                m_Created.Add(fontMat);
            }

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            m_Created.Add(fa);
            fa.name = "FixedMetricFont";
            fa.faceInfo = new FaceInfo
            {
                pointSize = 90,
                scale = 1f,
                lineHeight = 108f,
                ascentLine = 80f,
                capLine = 66f,
                descentLine = -20f
            };
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            fa.atlasTextures = new[] { atlasTex };
            fa.material = fontMat;

            var gA = new Glyph(1, new GlyphMetrics(50, 66, 2, 66, 56), new GlyphRect(4, 4, 50, 66), 1f, 0);
            var gB = new Glyph(2, new GlyphMetrics(50, 66, 2, 66, 56), new GlyphRect(60, 4, 50, 66), 1f, 0);
            var gV = new Glyph(3, new GlyphMetrics(50, 66, 2, 66, 56), new GlyphRect(4, 72, 50, 66), 1f, 0);
            fa.glyphTable.Add(gA);
            fa.glyphTable.Add(gB);
            fa.glyphTable.Add(gV);
            fa.characterTable.Add(new TMP_Character('A', fa, gA));
            fa.characterTable.Add(new TMP_Character('B', fa, gB));
            fa.characterTable.Add(new TMP_Character('V', fa, gV));
            fa.ReadFontAssetDefinition();
            return fa;
        }

        private TMP_SpriteAsset CreateTestSpriteAsset(string assetName, string spriteName, out Texture2D sheet, out Material spriteMat)
        {
            sheet = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            m_Created.Add(sheet);

            Shader shader = Shader.Find("TextMeshPro/Sprite")
                ?? Shader.Find("UI/Default")
                ?? Shader.Find("Sprites/Default");
            spriteMat = shader != null ? new Material(shader) : null;
            if (spriteMat != null)
            {
                spriteMat.name = assetName + "_Mat";
                if (spriteMat.HasProperty(ShaderUtilities.ID_MainTex))
                    spriteMat.SetTexture(ShaderUtilities.ID_MainTex, sheet);
                m_Created.Add(spriteMat);
            }

            var sa = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            m_Created.Add(sa);
            sa.name = assetName;
            sa.hashCode = TMP_TextUtilities.GetSimpleHashCode(assetName);
            sa.spriteSheet = sheet;
            sa.material = spriteMat;
            var glyph = new TMP_SpriteGlyph(
                1,
                new GlyphMetrics(70f, 70f, 0f, 60f, 70f),
                new GlyphRect(10, 52, 70, 70),
                1f,
                0);
            sa.spriteGlyphTable.Add(glyph);
            var spChar = new TMP_SpriteCharacter(0u, sa, glyph)
            {
                name = spriteName,
                scale = 1f
            };
            sa.spriteCharacterTable.Add(spChar);
            sa.UpdateLookupTables();
            return sa;
        }

        [Test]
        public void LayoutElement_OnDisable_MarksParentLayoutForRebuildAndShrinksContentSizeFitter()
        {
            var canvasGo = CreateCanvas();
            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            panelGo.transform.SetParent(canvasGo.transform, false);

            var vlg = panelGo.GetComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var csf = panelGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject MakeItem(string name, float prefH)
            {
                var g = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
                g.transform.SetParent(panelGo.transform, false);
                g.GetComponent<LayoutElement>().preferredHeight = prefH;
                return g;
            }

            MakeItem("Item1", 150f);
            MakeItem("Item2", 300f);
            var item3 = MakeItem("Item3", 250f);

            var panelRt = panelGo.GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(700f, panelRt.rect.height, 0.5f, "Active LayoutElement children should sum to 700.");

            // Unity 6000.0.71f1 contract: deactivating a LayoutElement-only child triggers
            // LayoutElement.OnDisable -> LayoutRebuilder.MarkLayoutForRebuild even though IsActive() is already false.
            item3.SetActive(false);
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(450f, panelRt.rect.height, 0.5f, "Deactivating a 250px LayoutElement child must shrink ContentSizeFitter panel from 700 to 450.");

            // Control: re-activating restores the full preferred height.
            item3.SetActive(true);
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(700f, panelRt.rect.height, 0.5f, "Re-enabling the child must restore panel height to 700.");
        }

        [Test]
        public void Image_TypeFilled_WithOutline_MatchesUnity6000FiveQuadGeometryAndControls()
        {
            var canvasGo = CreateCanvas();
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            m_Created.Add(tex);
            var spr = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f);
            m_Created.Add(spr);

            var imgGo = new GameObject("FilledImg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            imgGo.transform.SetParent(canvasGo.transform, false);
            imgGo.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 100f);

            var img = imgGo.GetComponent<Image>();
            img.sprite = spr;
            img.color = Color.white;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Vertical;
            img.fillOrigin = 0;
            img.fillAmount = 0.416f;

            var outline = imgGo.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            MethodInfo onPopulateMesh = typeof(Image).GetMethod(
                "OnPopulateMesh",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(VertexHelper) },
                null);
            Assert.IsNotNull(onPopulateMesh);

            // Unity 6000.0.71f1 contract: Filled vertical image (fillAmount=0.416) emits 1 quad (4 verts),
            // and Outline.ModifyMesh emits 4 offset shadow quads + original quad = 30 triangle-stream vertices.
            using (var vh = new VertexHelper())
            {
                onPopulateMesh.Invoke(img, new object[] { vh });
                Assert.AreEqual(4, vh.currentVertCount, "Filled vertical image must populate 4 vertices before Outline.");

                outline.ModifyMesh(vh);
                Assert.AreEqual(30, vh.currentVertCount, "Outline must emit 5 quads (30 vertices) for a Filled image.");

                var expectedOffsets = new[]
                {
                    new Vector2(2f, -2f),
                    new Vector2(2f, 2f),
                    new Vector2(-2f, -2f),
                    new Vector2(-2f, 2f),
                    Vector2.zero
                };
                var v0 = new UIVertex();
                var v2 = new UIVertex();
                for (int q = 0; q < 5; q++)
                {
                    vh.PopulateUIVertex(ref v0, q * 6);
                    vh.PopulateUIVertex(ref v2, q * 6 + 2);
                    Assert.AreEqual(-50f + expectedOffsets[q].x, v0.position.x, 0.01f);
                    Assert.AreEqual(-50f + expectedOffsets[q].y, v0.position.y, 0.01f);
                    Assert.AreEqual(50f + expectedOffsets[q].x, v2.position.x, 0.01f);
                    Assert.AreEqual(-8.40f + expectedOffsets[q].y, v2.position.y, 0.05f);
                    if (q < 4)
                        Assert.AreEqual(new Color32(0, 0, 0, 128), v0.color);
                    else
                        Assert.AreEqual(new Color32(255, 255, 255, 255), v0.color);
                }
            }

            // Control 1: Outline disabled does not add shadow quads.
            outline.enabled = false;
            using (var vhDisabled = new VertexHelper())
            {
                onPopulateMesh.Invoke(img, new object[] { vhDisabled });
                outline.ModifyMesh(vhDisabled);
                Assert.AreEqual(4, vhDisabled.currentVertCount, "Disabled Outline must leave Filled image with 4 vertices.");
            }

            // Control 2: fillAmount below threshold emits 0 vertices even with Outline enabled.
            outline.enabled = true;
            img.fillAmount = 0f;
            using (var vhEmpty = new VertexHelper())
            {
                onPopulateMesh.Invoke(img, new object[] { vhEmpty });
                outline.ModifyMesh(vhEmpty);
                Assert.AreEqual(0, vhEmpty.currentVertCount, "Zero fillAmount must produce 0 vertices.");
            }
        }

        [Test]
        public void TextMeshProUGUI_DestroyedComponent_SetTextAndDirtyCalls_MatchUnity6000()
        {
            var canvasGo = CreateCanvas();
            var font = CreateFixedMetricFont(out _, out _);

            var tmpGo = new GameObject("TmpDestroyTarget", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            tmpGo.transform.SetParent(canvasGo.transform, false);
            var tmp = tmpGo.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = "A";
            tmp.ForceMeshUpdate(true, true);

            // Control 1: live TextMeshProUGUI updates normally.
            Assert.AreEqual(1, tmp.textInfo.characterCount);

            // Unity 6000.0.71f1 contract: destroyed TextMeshProUGUI guards null in Set*Dirty(),
            // so .text, SetText, and Set*Dirty do not throw MissingReferenceException.
            UnityEngine.Object.DestroyImmediate(tmpGo);
            Assert.DoesNotThrow(() => tmp.text = "AB");
            Assert.DoesNotThrow(() => tmp.SetText("BA"));
            Assert.DoesNotThrow(() => tmp.SetText("P {0}", 50f));
            Assert.DoesNotThrow(() => tmp.SetVerticesDirty());
            Assert.DoesNotThrow(() => tmp.SetLayoutDirty());
            Assert.DoesNotThrow(() => tmp.SetMaterialDirty());
            Assert.DoesNotThrow(() => tmp.SetAllDirty());

            // Control 2 (Unity 6000.0.71f1): destroyed Graphic (Image) still throws MissingReferenceException.
            var imgGo = new GameObject("ImgDestroyControl", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var img = imgGo.GetComponent<Image>();
            UnityEngine.Object.DestroyImmediate(imgGo);
            Assert.Throws<MissingReferenceException>(() => img.SetVerticesDirty());

            // Control 3 (Unity 6000.0.71f1): destroyed 3D TextMeshPro still throws MissingReferenceException.
            var tmp3dGo = new GameObject("Tmp3DDestroyControl", typeof(TextMeshPro));
            var tmp3d = tmp3dGo.GetComponent<TextMeshPro>();
            UnityEngine.Object.DestroyImmediate(tmp3dGo);
            Assert.Throws<MissingReferenceException>(() => tmp3d.SetVerticesDirty());
        }

        [Test]
        public void TextMeshProUGUI_InlineSpriteTag_GeneratesSubMeshAndExactUnity6000Metrics()
        {
            var canvasGo = CreateCanvas();
            var font = CreateFixedMetricFont(out _, out _);
            var spriteAsset = CreateTestSpriteAsset("CoinSprites", "coin", out var sheet, out var spriteMat);

            var go = new GameObject("SpriteText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvasGo.transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 100f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = 60f;
            tmp.spriteAsset = spriteAsset;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.text = "A<sprite name=\"coin\">B";
            tmp.ForceMeshUpdate(true, true);

            // Exact Unity 6000.0.71f1 measurements for pointSize=90, ascentLine=80, fontSize=60, sprite (70x70, by=60, adv=70).
            Assert.AreEqual(3, tmp.textInfo.characterCount);
            Assert.AreEqual(2, tmp.textInfo.materialCount);
            Assert.AreEqual(128.01f, tmp.preferredWidth, 0.05f);
            Assert.AreEqual(66.67f, tmp.preferredHeight, 0.05f);

            var spriteCi = tmp.textInfo.characterInfo[1];
            Assert.AreEqual(TMP_TextElementType.Sprite, spriteCi.elementType);
            Assert.AreEqual('\uE000', spriteCi.character);
            Assert.IsTrue(spriteCi.isVisible);
            Assert.AreEqual(1, spriteCi.materialReferenceIndex);
            Assert.AreEqual(0.7619f, spriteCi.scale, 0.002f);
            Assert.AreEqual(53.333f, spriteCi.xAdvance - spriteCi.origin, 0.05f);
            Assert.AreEqual(-10.952f, spriteCi.bottomLeft.y, 0.05f);
            Assert.AreEqual(42.381f, spriteCi.topRight.y, 0.05f);
            Assert.AreEqual(new Color32(255, 255, 255, 255), spriteCi.color);

            // Verify TMP_SubMeshUI child preserves spriteAsset, mainTexture, material, and sprite UVs.
            var subMesh = go.GetComponentInChildren<TMP_SubMeshUI>();
            Assert.IsNotNull(subMesh, "TMP_SubMeshUI child must be created for inline <sprite>.");
            Assert.AreSame(spriteAsset, subMesh.spriteAsset);
            Assert.AreSame(sheet, subMesh.mainTexture);
            Assert.AreSame(spriteMat, subMesh.sharedMaterial);
            Assert.AreEqual(4, tmp.textInfo.meshInfo[1].vertexCount);

            var uvs = tmp.textInfo.meshInfo[1].uvs0;
            Assert.AreEqual(10f / 128f, uvs[0].x, 0.001f);
            Assert.AreEqual(52f / 128f, uvs[0].y, 0.001f);
            Assert.AreEqual(80f / 128f, uvs[2].x, 0.001f);
            Assert.AreEqual(122f / 128f, uvs[2].y, 0.001f);

            // Verify spriteCharacter.scale multiplier matches Unity 6000.0.71f1 (scale=1.5 -> 1.1429, advance=80).
            spriteAsset.spriteCharacterTable[0].scale = 1.5f;
            tmp.ForceMeshUpdate(true, true);
            var scaledCi = tmp.textInfo.characterInfo[1];
            Assert.AreEqual(1.1429f, scaledCi.scale, 0.002f);
            Assert.AreEqual(80f, scaledCi.xAdvance - scaledCi.origin, 0.05f);
            spriteAsset.spriteCharacterTable[0].scale = 1f;

            // Verify tint=1, explicit color=, direct index <sprite=0>, and named asset via MaterialReferenceManager.
            tmp.color = new Color32(20, 180, 90, 200);
            tmp.text = "<sprite=0 tint=1><sprite index=0 color=#FF000080>";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.characterCount);
            Assert.AreEqual(new Color32(20, 180, 90, 200), tmp.textInfo.characterInfo[0].color);
            Assert.AreEqual(new Color32(255, 0, 0, 128), tmp.textInfo.characterInfo[1].color);

            var altAsset = CreateTestSpriteAsset("AltIconSheet", "gem", out var altSheet, out _);
            MaterialReferenceManager.AddSpriteAsset(altAsset);
            tmp.text = "<sprite=\"AltIconSheet\" name=\"gem\">";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, tmp.textInfo.characterCount);
            Assert.AreEqual(TMP_TextElementType.Sprite, tmp.textInfo.characterInfo[0].elementType);
            Assert.AreSame(altSheet, go.GetComponentInChildren<TMP_SubMeshUI>().mainTexture);

            // Control: missing sprite tag is consumed cleanly without creating a sprite submesh.
            tmp.text = "A<sprite name=\"does_not_exist\">B";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.characterCount);
            Assert.AreEqual(1, tmp.textInfo.materialCount);

            // Control (P2 #2): explicit missing sprite sheet name must not fall back to defaultSpriteAsset.
            tmp.text = "<sprite=\"MissingSpriteSheet\" index=0>";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(0, tmp.textInfo.characterCount);
            Assert.AreEqual(1, tmp.textInfo.materialCount);

            // Control (P2 #3): enableVertexGradient must not discolor untinted sprites, while tint=1 receives gradient.
            tmp.color = Color.white;
            tmp.enableVertexGradient = true;
            tmp.colorGradient = new VertexGradient(Color.red, Color.green, Color.blue, Color.yellow);
            tmp.text = "<sprite name=\"coin\"><sprite name=\"coin\" tint=1>";
            tmp.ForceMeshUpdate(true, true);
            var spriteMeshColors = tmp.textInfo.meshInfo[1].colors32;
            Assert.AreEqual(new Color32(255, 255, 255, 255), spriteMeshColors[0], "Untinted sprite must ignore vertex gradient.");
            Assert.AreEqual(new Color32(255, 255, 255, 255), spriteMeshColors[1], "Untinted sprite must ignore vertex gradient.");
            Assert.AreEqual(new Color32(0, 0, 255, 255), spriteMeshColors[4], "Tinted sprite bottom-left must apply vertex gradient.");
            Assert.AreEqual(new Color32(255, 0, 0, 255), spriteMeshColors[5], "Tinted sprite top-left must apply vertex gradient.");
            tmp.enableVertexGradient = false;

            // Control (P2 #5): synthetic bold inside <b>...</b> must not add boldSpacing to inline sprite advance.
            font.boldSpacing = 25f;
            tmp.text = "<b>A<sprite name=\"coin\">B</b>";
            tmp.ForceMeshUpdate(true, true);
            var boldSpriteCi = tmp.textInfo.characterInfo[1];
            Assert.AreEqual(53.333f, boldSpriteCi.xAdvance - boldSpriteCi.origin, 0.05f,
                "Inline sprite inside <b> must not receive font.boldSpacing.");
            font.boldSpacing = 7f;

            // Control (P2 #4): Ellipsis truncation over an inline sprite clears IsSprite and renders text ellipsis.
            var ellipsisDotGlyph = new Glyph(4, new GlyphMetrics(20, 20, 2, 20, 24), new GlyphRect(80, 72, 20, 20), 1f, 0);
            font.glyphTable.Add(ellipsisDotGlyph);
            font.characterTable.Add(new TMP_Character('.', font, ellipsisDotGlyph));
            font.ReadFontAssetDefinition();
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(120f, 100f);
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.text = "A<sprite name=\"coin\">B";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, tmp.textInfo.characterCount);
            Assert.AreEqual(TMP_TextElementType.Character, tmp.textInfo.characterInfo[1].elementType,
                "Ellipsis replacement over a sprite must emit a Character glyph, not a Sprite.");
            Assert.AreEqual('.', tmp.textInfo.characterInfo[1].character);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 100f);
            tmp.overflowMode = TextOverflowModes.Overflow;

            // Steady-state 0 B GC guarantee for inline <sprite>, missing sheet negative cache, null-material fallback, and TMP_Settings.
            var nullMatAsset = CreateTestSpriteAsset("NullMatSheet", "star", out _, out _);
            nullMatAsset.material = null;
            MaterialReferenceManager.AddSpriteAsset(nullMatAsset);
            tmp.text = "A<sprite name=\"coin\">B<sprite=\"AltIconSheet\" name=\"gem\"><sprite=\"NullMatSheet\" name=\"star\"><sprite=\"MissingSpriteSheet\" index=0>";
            tmp.ForceMeshUpdate(true, true);
            tmp.ForceMeshUpdate(true, false);
            long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++)
                tmp.ForceMeshUpdate(true, false);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - beforeAlloc;
            Assert.AreEqual(0L, allocated, $"Steady-state inline <sprite> ForceMeshUpdate allocated {allocated} B (must be 0 B).");

            // 3D TextMeshPro inline <sprite> sub-mesh creation check.
            var tmp3dGo = new GameObject("SpriteText3D", typeof(MeshFilter), typeof(MeshRenderer), typeof(TextMeshPro));
            m_Created.Add(tmp3dGo);
            var tmp3d = tmp3dGo.GetComponent<TextMeshPro>();
            tmp3d.font = font;
            tmp3d.fontSize = 60f;
            tmp3d.spriteAsset = spriteAsset;
            tmp3d.text = "A<sprite name=\"coin\">";
            tmp3d.ForceMeshUpdate(true, true);
            var sub3d = tmp3dGo.GetComponentInChildren<TMP_SubMesh>();
            Assert.IsNotNull(sub3d, "3D TextMeshPro must create a TMP_SubMesh child for inline <sprite>.");
            Assert.AreSame(spriteAsset, sub3d.spriteAsset);
            Assert.AreSame(spriteMat, sub3d.sharedMaterial);
        }

        [Test]
        public void TmpFontAsset_LegacyKerningTable_ImportsIntoFontFeatureTableAndRespectsEnableKerningControl()
        {
            var canvasGo = CreateCanvas();
            var font = CreateFixedMetricFont(out _, out _);

            // Populate legacy kerningInfo (unicode 'A' -> 'V', xOffset = -12) plus an absent Unicode code point (1u)
            // whose numeric value collides with glyph index 1 ('A') — absent characters must NOT be misbound by glyph index.
            font.fontFeatureTable.glyphPairAdjustmentRecords.Clear();
#pragma warning disable 0618
            font.kerningInfo.AddKerningPair('A', 'V', -12f);
            font.kerningInfo.AddKerningPair(1u, 'V', -50f);
#pragma warning restore 0618
            font.ReadFontAssetDefinition();

            Assert.AreEqual(1, font.fontFeatureTable.glyphPairAdjustmentRecords.Count,
                "ReadFontAssetDefinition must import valid legacy kerningInfo pairs and ignore absent Unicode code points.");

            var go = new GameObject("LegacyKernText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvasGo.transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 100f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = 90f; // baseScale = 1.0
            tmp.enableKerning = true;
            tmp.text = "AV";
            tmp.ForceMeshUpdate(true, true);
            float kernedOriginV = tmp.textInfo.characterInfo[1].origin;

            // Control 1: disabling enableKerning removes the -12f kerning adjustment.
            tmp.enableKerning = false;
            tmp.ForceMeshUpdate(true, true);
            float unkernedOriginV = tmp.textInfo.characterInfo[1].origin;
            Assert.AreEqual(-12f, kernedOriginV - unkernedOriginV, 0.05f,
                "Legacy kerning pair must shift second glyph by -12 units when enableKerning is true.");

            // Control 2: modern fontFeatureTable entries are preserved and not overridden by legacy kerningInfo.
#pragma warning disable 0618
            font.kerningInfo.AddKerningPair('A', 'B', -20f);
#pragma warning restore 0618
            font.ReadFontAssetDefinition();
            Assert.AreEqual(1, font.fontFeatureTable.glyphPairAdjustmentRecords.Count,
                "Legacy kerningInfo must not overwrite an already-populated fontFeatureTable.");
        }
    }
}
