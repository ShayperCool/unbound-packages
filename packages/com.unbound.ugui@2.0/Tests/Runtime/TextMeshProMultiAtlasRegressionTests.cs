// Clean-room Unbound UGUI/TMP multi-atlas TMP_FontAsset, per-atlas submesh splitting,
// GPU pixel readback, dynamic lossyScale tracking & 0 B GC regression tests (MIT License)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class TextMeshProMultiAtlasRegressionTests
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

        private static void SetFontField(TMP_FontAsset target, string fieldName, object value)
        {
            var fi = typeof(TMP_FontAsset).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Expected field {fieldName} on TMP_FontAsset");
            fi.SetValue(target, value);
        }

        private static Texture2D CreateBakedSdfAtlas(string name, int atlasSize, int pad, int glyphX, int glyphY, int glyphW, int glyphH, bool solidDisc = true)
        {
            var tex = new Texture2D(atlasSize, atlasSize, TextureFormat.Alpha8, false);
            tex.name = name;
            var pixels = new Color32[atlasSize * atlasSize];
            float cx = glyphX + glyphW * 0.5f;
            float cy = glyphY + glyphH * 0.5f;
            float outerR = Mathf.Min(glyphW, glyphH) * 0.42f;
            float innerR = solidDisc ? -1f : outerR * 0.45f;
            float spread = pad + 1f;

            for (int y = 0; y < atlasSize; y++)
            {
                for (int x = 0; x < atlasSize; x++)
                {
                    // Leave outside the glyph's padded bounding box strictly 0 so cross-atlas
                    // sampling of an empty region produces guaranteed zero alpha.
                    if (x < glyphX - pad || x >= glyphX + glyphW + pad ||
                        y < glyphY - pad || y >= glyphY + glyphH + pad)
                    {
                        pixels[y * atlasSize + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    float dx = (x + 0.5f) - cx;
                    float dy = (y + 0.5f) - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float sd = solidDisc ? (outerR - dist) : Mathf.Min(outerR - dist, dist - innerR);
                    float alpha01 = Mathf.Clamp01(0.5f + sd / (2f * spread));
                    pixels[y * atlasSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha01 * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>
        /// Builds a 3-atlas TMP_FontAsset mirroring multi-atlas dynamic fonts whose m_AtlasTextureIndex == 2:
        /// - Atlas 0 has glyph 'A' in top-left (x=12..52, y=72..112); empty elsewhere.
        /// - Atlas 1 has glyph '1' in top-right (x=72..112, y=72..112); empty elsewhere.
        /// - Atlas 2 has glyph '+' in bottom-left (x=12..52, y=12..52); top half (y >= 64) is completely empty.
        /// </summary>
        private TMP_FontAsset CreateThreeAtlasFont(
            out Texture2D atlas0,
            out Texture2D atlas1,
            out Texture2D atlas2,
            out Material baseMat,
            bool useLegacyUv2Shader = false)
        {
            const int atlasSize = 128;
            const int pad = 9;
            const int gw = 40;
            const int gh = 40;

            atlas0 = CreateBakedSdfAtlas("MultiAtlas_0", atlasSize, pad, 12, 72, gw, gh, true);
            atlas1 = CreateBakedSdfAtlas("MultiAtlas_1", atlasSize, pad, 72, 72, gw, gh, true);
            atlas2 = CreateBakedSdfAtlas("MultiAtlas_2", atlasSize, pad, 12, 12, gw, gh, true);
            m_Created.Add(atlas0);
            m_Created.Add(atlas1);
            m_Created.Add(atlas2);

            Shader shader = useLegacyUv2Shader
                ? Shader.Find("Hidden/Unbound/Tests/LegacyTmpSdfMobileUv2")
                : (Shader.Find("TextMeshPro/Mobile/Distance Field")
                   ?? Shader.Find("TextMeshPro/Distance Field")
                   ?? Shader.Find("Hidden/Unbound/Tests/LegacyTmpSdfMobileUv2"));
            Assert.IsNotNull(shader, "An SDF TMP shader must be available.");

            baseMat = new Material(shader);
            baseMat.name = "MultiAtlas_BaseMat";
            baseMat.SetTexture(ShaderUtilities.ID_MainTex, atlas0);
            if (baseMat.HasProperty(ShaderUtilities.ID_TextureWidth)) baseMat.SetFloat(ShaderUtilities.ID_TextureWidth, atlasSize);
            if (baseMat.HasProperty(ShaderUtilities.ID_TextureHeight)) baseMat.SetFloat(ShaderUtilities.ID_TextureHeight, atlasSize);
            if (baseMat.HasProperty(ShaderUtilities.ID_GradientScale)) baseMat.SetFloat(ShaderUtilities.ID_GradientScale, pad + 1f);
            if (baseMat.HasProperty(ShaderUtilities.ID_ScaleRatio_A)) baseMat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 0.9f);
            if (baseMat.HasProperty(ShaderUtilities.ID_WeightNormal)) baseMat.SetFloat(ShaderUtilities.ID_WeightNormal, 0f);
            if (baseMat.HasProperty(ShaderUtilities.ID_WeightBold)) baseMat.SetFloat(ShaderUtilities.ID_WeightBold, 0.75f);
            if (baseMat.HasProperty(ShaderUtilities.ID_FaceColor)) baseMat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            if (baseMat.HasProperty(ShaderUtilities.ID_FaceDilate)) baseMat.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
            m_Created.Add(baseMat);

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = "MultiAtlasTestSDF";
            fa.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fa.isMultiAtlasTexturesEnabled = true;
            fa.faceInfo = new FaceInfo
            {
                familyName = "MultiAtlasTest",
                styleName = "Regular",
                pointSize = 64,
                scale = 1f,
                lineHeight = 76f,
                ascentLine = 56f,
                capLine = 48f,
                meanLine = 36f,
                baseline = 0f,
                descentLine = -16f
            };
            SetFontField(fa, "m_AtlasWidth", atlasSize);
            SetFontField(fa, "m_AtlasHeight", atlasSize);
            SetFontField(fa, "m_AtlasPadding", pad);
            SetFontField(fa, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
            fa.atlasTextures = new[] { atlas0, atlas1, atlas2 };
            fa.atlas = null;
            SetFontField(fa, "m_AtlasTextureIndex", 2);
            fa.material = baseMat;

            var glyphA = new Glyph(1u, new GlyphMetrics(gw, gh, 4f, 44f, 52f), new GlyphRect(12, 72, gw, gh), 1f, 0);
            var glyph1 = new Glyph(2u, new GlyphMetrics(gw, gh, 4f, 44f, 52f), new GlyphRect(72, 72, gw, gh), 1f, 1);
            var glyphPlus = new Glyph(3u, new GlyphMetrics(gw, gh, 4f, 44f, 52f), new GlyphRect(12, 12, gw, gh), 1f, 2);

            fa.glyphTable.Add(glyphA);
            fa.glyphTable.Add(glyph1);
            fa.glyphTable.Add(glyphPlus);

            fa.characterTable.Add(new TMP_Character('A', fa, glyphA));
            fa.characterTable.Add(new TMP_Character('1', fa, glyph1));
            fa.characterTable.Add(new TMP_Character('+', fa, glyphPlus));
            fa.ReadFontAssetDefinition();
            m_Created.Add(fa);
            return fa;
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

        private static int CountBrightPixelsInBand(Color32[] px, int w, int h, int xMin, int xMax, int lumaThreshold = 180)
        {
            int count = 0;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = xMin; x < xMax; x++)
                {
                    Color32 c = px[row + x];
                    int luma = (c.r + c.g + c.b) / 3;
                    if (luma >= lumaThreshold)
                        count++;
                }
            }
            return count;
        }

        [Test]
        public void MultiAtlasFontAsset_AtlasTexture_ReturnsPrimaryAtlas0_NotActivePackingIndex()
        {
            var font = CreateThreeAtlasFont(out var atlas0, out var atlas1, out var atlas2, out _);

            Assert.AreEqual(3, font.atlasTextureCount);
            Assert.AreSame(atlas0, font.atlasTextures[0]);
            Assert.AreSame(atlas1, font.atlasTextures[1]);
            Assert.AreSame(atlas2, font.atlasTextures[2]);
            Assert.AreSame(atlas0, font.atlasTexture,
                "TMP_FontAsset.atlasTexture must always return m_AtlasTextures[0], not m_AtlasTextures[m_AtlasTextureIndex].");
        }

        [Test]
        public void TextMeshProUGUI_MultiAtlas_SplitsSubMeshesPerAtlasIndex_AndBindsDistinctAtlasTextures()
        {
            var font = CreateThreeAtlasFont(out var atlas0, out var atlas1, out var atlas2, out var baseMat);

            var canvasGo = new GameObject("MultiAtlasUguiCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var go = new GameObject("MultiAtlasUguiText", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(canvasGo.transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = baseMat;
            tmp.fontSize = 64f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.text = "A1+";
            tmp.ForceMeshUpdate(true, true);

            var ti = tmp.textInfo;
            Assert.AreEqual(3, ti.materialCount, "Glyphs spanning Atlas 0, 1, and 2 must split into 3 material slots.");
            Assert.AreEqual(0, ti.characterInfo[0].materialReferenceIndex, "'A' (atlasIndex 0) must use slot 0.");
            Assert.AreEqual(1, ti.characterInfo[1].materialReferenceIndex, "'1' (atlasIndex 1) must use slot 1.");
            Assert.AreEqual(2, ti.characterInfo[2].materialReferenceIndex, "'+' (atlasIndex 2) must use slot 2.");
            Assert.AreEqual(4, ti.meshInfo[0].vertexCount);
            Assert.AreEqual(4, ti.meshInfo[1].vertexCount);
            Assert.AreEqual(4, ti.meshInfo[2].vertexCount);

            Assert.AreEqual(2, tmp.transform.childCount, "Two TMP_SubMeshUI children must be spawned for Atlas 1 and Atlas 2.");
            var sub1 = tmp.transform.GetChild(0).GetComponent<TMP_SubMeshUI>();
            var sub2 = tmp.transform.GetChild(1).GetComponent<TMP_SubMeshUI>();
            Assert.IsNotNull(sub1);
            Assert.IsNotNull(sub2);

            Assert.AreSame(atlas1, sub1.mainTexture, "SubMeshUI slot 1 must bind Atlas 1.");
            Assert.AreSame(atlas2, sub2.mainTexture, "SubMeshUI slot 2 must bind Atlas 2.");
            Assert.AreSame(atlas1, sub1.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex),
                "SubMeshUI slot 1 material _MainTex must be Atlas 1.");
            Assert.AreSame(atlas2, sub2.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex),
                "SubMeshUI slot 2 material _MainTex must be Atlas 2.");
            Assert.AreNotSame(baseMat, sub1.sharedMaterial, "SubMeshUI slot 1 must not mutate shared base material.");
            Assert.AreNotSame(baseMat, sub2.sharedMaterial, "SubMeshUI slot 2 must not mutate shared base material.");
            Assert.AreSame(atlas0, baseMat.GetTexture(ShaderUtilities.ID_MainTex),
                "Base font material _MainTex must remain Atlas 0 (never mutated in-place).");

            // Shrink to Atlas 0 + Atlas 2 only: slot 1 rebinds cleanly to Atlas 2 without duplicating submeshes
            tmp.text = "A+";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(2, ti.materialCount);
            Assert.AreEqual(2, tmp.transform.childCount, "Existing submesh children must be reused without duplication.");
            Assert.AreSame(atlas2, sub1.mainTexture, "Reused submesh slot 1 must now bind Atlas 2.");
            Assert.AreEqual(0, ti.meshInfo[2].vertexCount, "Inactive slot 2 must have 0 vertices.");

            // Non-primary atlases only ("1+"): slot 0 empty, slots 1 & 2 populated, bounds valid
            tmp.text = "1+";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(3, ti.materialCount);
            Assert.AreEqual(0, ti.meshInfo[0].vertexCount);
            Assert.AreEqual(4, ti.meshInfo[1].vertexCount);
            Assert.AreEqual(4, ti.meshInfo[2].vertexCount);
            Assert.AreSame(atlas1, sub1.mainTexture);
            Assert.AreSame(atlas2, sub2.mainTexture);
            Assert.Greater(tmp.textBounds.size.x, 50f, "textBounds must remain valid when slot 0 has 0 vertices.");
        }

        [Test]
        public void TextMeshPro3D_MultiAtlas_SplitsSubMeshesPerAtlasIndex_AndBindsDistinctMaterialsWithoutMutatingSource()
        {
            var font = CreateThreeAtlasFont(out var atlas0, out var atlas1, out var atlas2, out var baseMat);

            var go = new GameObject("MultiAtlas3DText", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(go);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.fontSharedMaterial = baseMat;
            tmp.fontSize = 64f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.text = "A1+";
            tmp.ForceMeshUpdate(true, true);

            var ti = tmp.textInfo;
            Assert.AreEqual(3, ti.materialCount, "3D TextMeshPro must split Atlas 0, 1, 2 into 3 material slots.");
            Assert.AreEqual(2, tmp.transform.childCount, "3D TextMeshPro must spawn 2 TMP_SubMesh children.");

            var sub1 = tmp.transform.GetChild(0).GetComponent<TMP_SubMesh>();
            var sub2 = tmp.transform.GetChild(1).GetComponent<TMP_SubMesh>();
            Assert.IsNotNull(sub1);
            Assert.IsNotNull(sub2);

            Assert.AreSame(atlas0, tmp.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex),
                "Primary 3D MeshRenderer must bind Atlas 0.");
            Assert.AreSame(atlas1, sub1.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex),
                "3D TMP_SubMesh slot 1 must bind Atlas 1.");
            Assert.AreSame(atlas2, sub2.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex),
                "3D TMP_SubMesh slot 2 must bind Atlas 2.");
            Assert.AreSame(atlas0, baseMat.GetTexture(ShaderUtilities.ID_MainTex),
                "Base font material _MainTex must remain Atlas 0 (never mutated in-place).");
        }

        [UnityTest]
        public IEnumerator GpuPixelReadback_TextMeshProUGUI_MultiAtlas_RendersCrispGlyphsFromAllThreeAtlases()
        {
            var font = CreateThreeAtlasFont(out _, out _, out _, out var baseMat, useLegacyUv2Shader: true);

            const int width = 300;
            const int height = 120;

            var camGo = new GameObject("MultiAtlasUguiCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = height * 0.5f;
            cam.aspect = (float)width / height;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = new GameObject("MultiAtlasGpuCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            var textGo = new GameObject("MultiAtlasGpuText", typeof(RectTransform), typeof(CanvasRenderer));
            textGo.transform.SetParent(canvasGo.transform, false);
            var rt = textGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = baseMat;
            tmp.fontSize = 96f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.text = "A1+";
            tmp.ForceMeshUpdate(true, true);

            yield return null;
            Canvas.ForceUpdateCanvases();

            Color32[] pixels = RenderToPixels(cam, width, height, m_Created);

            int band0 = CountBrightPixelsInBand(pixels, width, height, 0, width / 3);
            int band1 = CountBrightPixelsInBand(pixels, width, height, width / 3, (2 * width) / 3);
            int band2 = CountBrightPixelsInBand(pixels, width, height, (2 * width) / 3, width);

            Assert.Greater(band0, 100, $"UI glyph 'A' (Atlas 0) must render crisp non-empty pixels (got {band0}).");
            Assert.Greater(band1, 100, $"UI glyph '1' (Atlas 1) must render crisp non-empty pixels (got {band1}).");
            Assert.Greater(band2, 100, $"UI glyph '+' (Atlas 2) must render crisp non-empty pixels (got {band2}).");
        }

        [UnityTest]
        public IEnumerator GpuPixelReadback_TextMeshPro3D_MultiAtlas_RendersCrispGlyphsFromAllThreeAtlases()
        {
            var font = CreateThreeAtlasFont(out _, out _, out _, out var baseMat, useLegacyUv2Shader: true);

            const int width = 300;
            const int height = 120;

            var camGo = new GameObject("MultiAtlas3DCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.aspect = (float)width / height;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var textGo = new GameObject("MultiAtlasGpu3DText", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(textGo);
            var rt = textGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(30f, 12f);
            rt.position = Vector3.zero;

            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.fontSharedMaterial = baseMat;
            tmp.fontSize = 96f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.text = "A1+";
            tmp.ForceMeshUpdate(true, true);

            yield return null;

            Color32[] pixels = RenderToPixels(cam, width, height, m_Created);

            int band0 = CountBrightPixelsInBand(pixels, width, height, 0, width / 3);
            int band1 = CountBrightPixelsInBand(pixels, width, height, width / 3, (2 * width) / 3);
            int band2 = CountBrightPixelsInBand(pixels, width, height, (2 * width) / 3, width);

            Assert.Greater(band0, 100, $"3D glyph 'A' (Atlas 0) must render crisp non-empty pixels (got {band0}).");
            Assert.Greater(band1, 100, $"3D glyph '1' (Atlas 1) must render crisp non-empty pixels (got {band1}).");
            Assert.Greater(band2, 100, $"3D glyph '+' (Atlas 2) must render crisp non-empty pixels (got {band2}).");
        }

        [Test]
        public void MultiAtlas_DynamicLossyScaleTween_UpdatesAllSubMeshesInLockstep_ZeroBytesGC()
        {
            var font = CreateThreeAtlasFont(out _, out _, out _, out var baseMat);

            var canvasGo = new GameObject("MultiAtlasScaleCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var parentGo = new GameObject("TweenParent", typeof(RectTransform));
            parentGo.transform.SetParent(canvasGo.transform, false);
            parentGo.transform.localScale = Vector3.zero;

            var textGo = new GameObject("TweenMultiAtlasText", typeof(RectTransform), typeof(CanvasRenderer));
            textGo.transform.SetParent(parentGo.transform, false);
            textGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = baseMat;
            tmp.fontSize = 64f;
            tmp.text = "A1+";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(3, tmp.textInfo.materialCount);

            // Tween 0 -> 0.04 -> 1.0 and verify all 3 submesh slots update uv0.w and uv2.y in lockstep
            parentGo.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);
            Canvas.ForceUpdateCanvases();
            float s0Tiny = tmp.textInfo.meshInfo[0].uvs0[0].w;
            float s1Tiny = tmp.textInfo.meshInfo[1].uvs0[0].w;
            float s2Tiny = tmp.textInfo.meshInfo[2].uvs0[0].w;
            Assert.AreEqual(0.04f, s0Tiny, 1e-4f, "Slot 0 uv0.w must reflect 0.04 lossyScale.");
            Assert.AreEqual(s0Tiny, s1Tiny, 1e-5f, "Slot 1 uv0.w must track slot 0 in lockstep.");
            Assert.AreEqual(s0Tiny, s2Tiny, 1e-5f, "Slot 2 uv0.w must track slot 0 in lockstep.");
            Assert.AreEqual(s1Tiny, tmp.textInfo.meshInfo[1].uvs2[0].y, 1e-5f);
            Assert.AreEqual(s2Tiny, tmp.textInfo.meshInfo[2].uvs2[0].y, 1e-5f);

            parentGo.transform.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();
            for (int m = 0; m < 3; m++)
            {
                Assert.AreEqual(1.0f, tmp.textInfo.meshInfo[m].uvs0[0].w, 1e-4f, $"Slot {m} uv0.w must restore to 1.0.");
                Assert.AreEqual(1.0f, tmp.textInfo.meshInfo[m].uvs2[0].y, 1e-4f, $"Slot {m} uv2.y must restore to 1.0.");
            }

            // Warm up steady-state paths then assert 0 B GC for both ForceMeshUpdate and scale tracking
            tmp.ForceMeshUpdate(true, false);
            Canvas.ForceUpdateCanvases();

            long beforeForce = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++)
                tmp.ForceMeshUpdate(true, false);
            long forceAlloc = GC.GetAllocatedBytesForCurrentThread() - beforeForce;
            Assert.AreEqual(0L, forceAlloc, $"Multi-atlas steady-state ForceMeshUpdate allocated {forceAlloc} B (must be 0 B).");

            long beforeScale = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++)
            {
                float s = (i & 1) == 0 ? 0.5f : 1.0f;
                parentGo.transform.localScale = new Vector3(s, s, s);
                Canvas.ForceUpdateCanvases();
            }
            long scaleAlloc = GC.GetAllocatedBytesForCurrentThread() - beforeScale;
            Assert.AreEqual(0L, scaleAlloc, $"Multi-atlas steady-state scale update allocated {scaleAlloc} B (must be 0 B).");
        }

        [Test]
        public void SingleAtlasControl_AllocatesZeroExtraSubMeshes()
        {
            const int atlasSize = 128;
            var atlas0 = CreateBakedSdfAtlas("SingleAtlas_0", atlasSize, 9, 16, 16, 40, 40, true);
            m_Created.Add(atlas0);

            Shader shader = Shader.Find("TextMeshPro/Mobile/Distance Field")
                            ?? Shader.Find("TextMeshPro/Distance Field")
                            ?? Shader.Find("Hidden/Unbound/Tests/LegacyTmpSdfMobileUv2");
            var mat = new Material(shader);
            mat.SetTexture(ShaderUtilities.ID_MainTex, atlas0);
            m_Created.Add(mat);

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = "SingleAtlasControlSDF";
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            fa.isMultiAtlasTexturesEnabled = false;
            fa.faceInfo = new FaceInfo { pointSize = 64, scale = 1f, lineHeight = 76f, ascentLine = 56f, descentLine = -16f };
            SetFontField(fa, "m_AtlasWidth", atlasSize);
            SetFontField(fa, "m_AtlasHeight", atlasSize);
            SetFontField(fa, "m_AtlasPadding", 9);
            fa.atlasTextures = new[] { atlas0 };
            SetFontField(fa, "m_AtlasTextureIndex", 0);
            fa.material = mat;
            var gA = new Glyph(1u, new GlyphMetrics(40, 40, 4f, 44f, 52f), new GlyphRect(16, 16, 40, 40), 1f, 0);
            fa.glyphTable.Add(gA);
            fa.characterTable.Add(new TMP_Character('A', fa, gA));
            fa.ReadFontAssetDefinition();
            m_Created.Add(fa);

            var canvasGo = new GameObject("SingleAtlasCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var go = new GameObject("SingleAtlasText", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(canvasGo.transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 100f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = fa;
            tmp.fontSharedMaterial = mat;
            tmp.fontSize = 48f;
            tmp.text = "AAA";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreSame(atlas0, fa.atlasTexture);
            Assert.AreEqual(1, tmp.textInfo.materialCount, "Single-atlas font must stay on slot 0.");
            Assert.AreEqual(0, tmp.transform.childCount, "Single-atlas font must spawn 0 extra TMP_SubMeshUI children.");
        }

        [Test]
        public void DynamicMultiAtlas_TryAddCharacters_PacksIntoActiveAtlasIndex_NotAtlas0()
        {
            Font baseFont = Resources.Load<Font>("TestFont")
                            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                            ?? Font.CreateDynamicFontFromOSFont("Liberation Sans", 36);
            Assert.IsNotNull(baseFont, "A test Font must be available.");

            var fa = TMP_FontAsset.CreateFontAsset(baseFont, 48, 6, GlyphRenderMode.SDFAA, 256, 256, AtlasPopulationMode.Dynamic, true);
            Assert.IsNotNull(fa);
            m_Created.Add(fa);
            if (fa.material != null) m_Created.Add(fa.material);

            Texture2D atlas0 = fa.atlasTextures[0];
            var atlas1 = new Texture2D(256, 256, TextureFormat.Alpha8, false) { name = "DynamicAtlas_1" };
            m_Created.Add(atlas0);
            m_Created.Add(atlas1);

            Assert.IsTrue(fa.TryAddCharacters("A", false));
            Assert.AreEqual(0, fa.characterLookupTable['A'].glyph.atlasIndex, "Initial glyph 'A' must be in atlas 0.");

            // Advance to atlas 1 (simulating a multi-atlas font where atlas 0 is full and active packing atlas is 1)
            fa.atlasTextures = new[] { atlas0, atlas1 };
            SetFontField(fa, "m_AtlasTextureIndex", 1);
            SetFontField(fa, "m_FreeGlyphRects", new List<GlyphRect> { new GlyphRect(0, 0, 255, 255) });
            SetFontField(fa, "m_UsedGlyphRects", new List<GlyphRect>());

            Assert.AreSame(atlas0, fa.atlasTexture, "atlasTexture must still report primary atlas 0.");
            Assert.IsTrue(fa.TryAddCharacters("Z", false));
            Assert.AreEqual(1, fa.characterLookupTable['Z'].glyph.atlasIndex,
                "Dynamic packing when m_AtlasTextureIndex == 1 must pack into atlas 1 and set glyph.atlasIndex = 1.");
        }

        [UnityTest]
        public IEnumerator DynamicMultiAtlas_RealOverflow_AndClearFontAssetData_DoNotOverwriteOrLeakAtlases()
        {
            Font baseFont = Resources.Load<Font>("TestFont")
                            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                            ?? Font.CreateDynamicFontFromOSFont("Liberation Sans", 36);
            Assert.IsNotNull(baseFont, "A test Font must be available.");

            // Small 64x64 atlas with large 48pt glyphs guarantees atlas 0 fills quickly and triggers real overflow.
            var fa = TMP_FontAsset.CreateFontAsset(baseFont, 48, 4, GlyphRenderMode.SDFAA, 64, 64, AtlasPopulationMode.Dynamic, true);
            Assert.IsNotNull(fa);
            m_Created.Add(fa);
            if (fa.material != null) m_Created.Add(fa.material);
            Texture2D initialAtlas0 = fa.atlasTextures[0];
            m_Created.Add(initialAtlas0);

            const string sample = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            bool allAdded = fa.TryAddCharacters(sample, false);
            Assert.IsTrue(allAdded, "Dynamic multi-atlas font must pack all characters across overflow atlases.");
            Assert.GreaterOrEqual(fa.atlasTextureCount, 2, "Filling 64x64 atlas must trigger real overflow into atlas 1+.");
            Assert.AreSame(initialAtlas0, fa.atlasTexture, "Primary atlasTexture must remain atlasTextures[0] after overflow.");

            int atlas0Count = 0;
            int overflowCount = 0;
            for (int i = 0; i < sample.Length; i++)
            {
                int aIdx = fa.characterLookupTable[sample[i]].glyph.atlasIndex;
                if (aIdx == 0) atlas0Count++;
                else overflowCount++;
            }
            Assert.Greater(atlas0Count, 0, "At least one glyph must live in atlas 0.");
            Assert.Greater(overflowCount, 0, "Overflow glyphs must be assigned atlasIndex >= 1.");

            Texture2D firstOverflowTex = fa.atlasTextures[1];
            Assert.IsNotNull(firstOverflowTex);

            // ClearFontAssetData must reset m_AtlasTextureIndex to 0 and destroy/trim extra overflow atlases.
            fa.ClearFontAssetData();
            Assert.AreEqual(1, fa.atlasTextureCount, "ClearFontAssetData must trim m_AtlasTextures back to primary atlas 0.");
            Assert.AreSame(initialAtlas0, fa.atlasTextures[0]);
            yield return null;
            Assert.IsTrue(firstOverflowTex == null, "Overflow atlas Texture2D must be destroyed on ClearFontAssetData to prevent GPU leaks.");

            // Re-populating must overflow cleanly again starting from atlas 0 without orphaned gaps.
            Assert.IsTrue(fa.TryAddCharacters(sample, false));
            Assert.GreaterOrEqual(fa.atlasTextureCount, 2);
            Assert.IsNotNull(fa.atlasTextures[1]);
            for (int i = 1; i < fa.atlasTextures.Length; i++)
            {
                if (fa.atlasTextures[i] != null) m_Created.Add(fa.atlasTextures[i]);
            }
        }

        [Test]
        public void FallbackFont_Atlas0_BindsFallbackAtlasTexture_WhenMaterialNullOrStaleMainTex()
        {
            var primary = CreateThreeAtlasFont(out var pAtlas0, out _, out _, out var primaryMat);
            var fallback = CreateThreeAtlasFont(out var fAtlas0, out _, out var fAtlas2, out var fallbackMat);

            // Give fallback unique glyph 'Q' on atlas 0, while its material._MainTex points to stale atlas 2.
            var glyphQ = new Glyph(10u, new GlyphMetrics(40, 40, 4f, 44f, 52f), new GlyphRect(12, 72, 40, 40), 1f, 0);
            fallback.glyphTable.Add(glyphQ);
            fallback.characterTable.Add(new TMP_Character('Q', fallback, glyphQ));
            fallback.ReadFontAssetDefinition();
            fallbackMat.SetTexture(ShaderUtilities.ID_MainTex, fAtlas2);

            // Second fallback font with null material (inherits primaryMat template whose _MainTex is primary atlas 0)
            var fallbackNoMat = CreateThreeAtlasFont(out var f2Atlas0, out _, out _, out _);
            var glyphW = new Glyph(11u, new GlyphMetrics(40, 40, 4f, 44f, 52f), new GlyphRect(12, 72, 40, 40), 1f, 0);
            fallbackNoMat.glyphTable.Add(glyphW);
            fallbackNoMat.characterTable.Add(new TMP_Character('W', fallbackNoMat, glyphW));
            fallbackNoMat.material = null;
            fallbackNoMat.ReadFontAssetDefinition();

            primary.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback, fallbackNoMat };

            // UI TextMeshProUGUI check
            var canvasGo = new GameObject("FallbackAtlas0Canvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var uiGo = new GameObject("FallbackAtlas0UI", typeof(RectTransform), typeof(CanvasRenderer));
            uiGo.transform.SetParent(canvasGo.transform, false);
            uiGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var uiTmp = uiGo.AddComponent<TextMeshProUGUI>();
            uiTmp.font = primary;
            uiTmp.fontSharedMaterial = primaryMat;
            uiTmp.fontSize = 48f;
            uiTmp.text = "AQW";
            uiTmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(3, uiTmp.textInfo.materialCount);
            var uiSub1 = uiTmp.transform.GetChild(0).GetComponent<TMP_SubMeshUI>();
            var uiSub2 = uiTmp.transform.GetChild(1).GetComponent<TMP_SubMeshUI>();
            Assert.AreSame(fAtlas0, uiSub1.mainTexture, "Fallback font with stale _MainTex must bind fallback atlas 0.");
            Assert.AreSame(fAtlas0, uiSub1.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            Assert.AreSame(f2Atlas0, uiSub2.mainTexture, "Fallback font with null material must bind fallback atlas 0 (not primary atlas).");
            Assert.AreSame(f2Atlas0, uiSub2.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            Assert.AreSame(pAtlas0, primaryMat.GetTexture(ShaderUtilities.ID_MainTex));

            // 3D TextMeshPro check
            var go3d = new GameObject("FallbackAtlas0_3D", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(go3d);
            var tmp3d = go3d.AddComponent<TextMeshPro>();
            tmp3d.font = primary;
            tmp3d.fontSharedMaterial = primaryMat;
            tmp3d.fontSize = 48f;
            tmp3d.text = "AQW";
            tmp3d.ForceMeshUpdate(true, true);

            Assert.AreEqual(3, tmp3d.textInfo.materialCount);
            var sub3d1 = tmp3d.transform.GetChild(0).GetComponent<TMP_SubMesh>();
            var sub3d2 = tmp3d.transform.GetChild(1).GetComponent<TMP_SubMesh>();
            Assert.AreSame(fAtlas0, sub3d1.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            Assert.AreSame(f2Atlas0, sub3d2.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
        }

        [Test]
        public void RuntimeFontSharedMaterialSwap_UpdatesPrimaryMultiAtlasSubMeshes_UIAnd3D()
        {
            var font = CreateThreeAtlasFont(out var atlas0, out var atlas1, out var atlas2, out var baseMat);
            var presetMat = new Material(baseMat) { name = "MultiAtlas_RedPreset" };
            presetMat.SetColor(ShaderUtilities.ID_FaceColor, Color.red);
            m_Created.Add(presetMat);

            // UI TextMeshProUGUI
            var canvasGo = new GameObject("PresetSwapCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var uiGo = new GameObject("PresetSwapUI", typeof(RectTransform), typeof(CanvasRenderer));
            uiGo.transform.SetParent(canvasGo.transform, false);
            uiGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var uiTmp = uiGo.AddComponent<TextMeshProUGUI>();
            uiTmp.font = font;
            uiTmp.fontSharedMaterial = baseMat;
            uiTmp.fontSize = 64f;
            uiTmp.text = "A1+";
            uiTmp.ForceMeshUpdate(true, true);

            var uiSub1 = uiTmp.transform.GetChild(0).GetComponent<TMP_SubMeshUI>();
            var uiSub2 = uiTmp.transform.GetChild(1).GetComponent<TMP_SubMeshUI>();
            uiTmp.fontSharedMaterial = presetMat;
            Canvas.ForceUpdateCanvases();

            Assert.AreSame(atlas1, uiSub1.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            Assert.AreSame(atlas2, uiSub2.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            Assert.AreEqual(Color.red, uiSub1.sharedMaterial.GetColor(ShaderUtilities.ID_FaceColor),
                "Runtime fontSharedMaterial swap must propagate preset properties to UI atlas-1 submesh.");
            Assert.AreEqual(Color.red, uiSub2.sharedMaterial.GetColor(ShaderUtilities.ID_FaceColor),
                "Runtime fontSharedMaterial swap must propagate preset properties to UI atlas-2 submesh.");
            Assert.AreSame(atlas0, presetMat.GetTexture(ShaderUtilities.ID_MainTex));

            // 3D TextMeshPro
            var go3d = new GameObject("PresetSwap3D", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(go3d);
            var tmp3d = go3d.AddComponent<TextMeshPro>();
            tmp3d.font = font;
            tmp3d.fontSharedMaterial = baseMat;
            tmp3d.fontSize = 64f;
            tmp3d.text = "A1+";
            tmp3d.ForceMeshUpdate(true, true);

            var sub3d1 = tmp3d.transform.GetChild(0).GetComponent<TMP_SubMesh>();
            var sub3d2 = tmp3d.transform.GetChild(1).GetComponent<TMP_SubMesh>();
            tmp3d.fontSharedMaterial = presetMat;
            Canvas.ForceUpdateCanvases();

            Assert.AreSame(atlas1, sub3d1.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            Assert.AreSame(atlas2, sub3d2.renderer.sharedMaterial.GetTexture(ShaderUtilities.ID_MainTex));
            Assert.AreEqual(Color.red, sub3d1.renderer.sharedMaterial.GetColor(ShaderUtilities.ID_FaceColor),
                "Runtime fontSharedMaterial swap must propagate preset properties to 3D atlas-1 submesh.");
            Assert.AreEqual(Color.red, sub3d2.renderer.sharedMaterial.GetColor(ShaderUtilities.ID_FaceColor),
                "Runtime fontSharedMaterial swap must propagate preset properties to 3D atlas-2 submesh.");
        }

        [Test]
        public void OutOfRangeOrNullAtlasSlot_FallsBackToSlot0_WithoutSpawningSubMeshes()
        {
            var font = CreateThreeAtlasFont(out var atlas0, out _, out _, out var baseMat);
            // Null out slot 1 and give a glyph out-of-range atlasIndex = 5
            font.atlasTextures = new Texture2D[] { atlas0, null };
            font.characterLookupTable['1'].glyph.atlasIndex = 1;
            font.characterLookupTable['+'].glyph.atlasIndex = 5;

            var canvasGo = new GameObject("OorAtlasCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var go = new GameObject("OorAtlasUI", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(canvasGo.transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = baseMat;
            tmp.fontSize = 48f;
            tmp.text = "A1+";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(1, tmp.textInfo.materialCount, "Null/out-of-range atlas indices must collapse to slot 0.");
            Assert.AreEqual(0, tmp.transform.childCount, "No redundant submeshes should be spawned for null/out-of-range atlases.");
        }

        [UnityTest]
        public IEnumerator FallbackMaterialManager_CleanupAndRelease_AndClearFontAssetData_DoNotLeakMaterials()
        {
            Font baseFont = Resources.Load<Font>("TestFont")
                            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                            ?? Font.CreateDynamicFontFromOSFont("Liberation Sans", 36);
            Assert.IsNotNull(baseFont);

            var fa = TMP_FontAsset.CreateFontAsset(baseFont, 48, 4, GlyphRenderMode.SDFAA, 64, 64, AtlasPopulationMode.Dynamic, true);
            Assert.IsNotNull(fa);
            m_Created.Add(fa);
            if (fa.material != null) m_Created.Add(fa.material);
            m_Created.Add(fa.atlasTextures[0]);

            Assert.IsTrue(fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZ", false));
            Assert.GreaterOrEqual(fa.atlasTextureCount, 2);

            // Render across atlas 0 + atlas 1 to cache a fallback Material in TMP_MaterialManager
            var canvasGo = new GameObject("LeakCheckCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var uiGo = new GameObject("LeakCheckUI", typeof(RectTransform), typeof(CanvasRenderer));
            uiGo.transform.SetParent(canvasGo.transform, false);
            uiGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var uiTmp = uiGo.AddComponent<TextMeshProUGUI>();
            uiTmp.font = fa;
            uiTmp.fontSize = 36f;
            uiTmp.text = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            uiTmp.ForceMeshUpdate(true, true);

            Assert.GreaterOrEqual(uiTmp.textInfo.materialCount, 2);
            Material cachedAtlas1Mat = uiTmp.transform.GetChild(0).GetComponent<TMP_SubMeshUI>().sharedMaterial;
            Assert.IsNotNull(cachedAtlas1Mat);

            // ClearFontAssetData must release and destroy the cached fallback material for destroyed overflow atlases.
            fa.ClearFontAssetData();
            yield return null;
            Assert.IsTrue(cachedAtlas1Mat == null,
                "ClearFontAssetData must release and destroy cached fallback materials bound to destroyed overflow atlases.");

            // Verify explicit ReleaseFallbackMaterial and CleanupFallbackMaterials paths
            var font3 = CreateThreeAtlasFont(out _, out var a1, out var a2, out var baseMat);
            Material mat1 = TMP_MaterialManager.GetFallbackMaterial(font3, baseMat, 1);
            Material mat2 = TMP_MaterialManager.GetFallbackMaterial(font3, baseMat, 2);
            Assert.IsNotNull(mat1);
            Assert.IsNotNull(mat2);

            TMP_MaterialManager.ReleaseFallbackMaterial(mat1);
            yield return null;
            Assert.IsTrue(mat1 == null, "ReleaseFallbackMaterial must destroy and evict the released fallback material.");

            // Destroy backing atlas 2 texture and verify CleanupFallbackMaterials purges mat2
            UnityEngine.Object.Destroy(a2);
            yield return null;
            TMP_MaterialManager.CleanupFallbackMaterials();
            yield return null;
            Assert.IsTrue(mat2 == null, "CleanupFallbackMaterials must destroy and evict fallback materials whose atlas texture was destroyed.");
        }

        [Test]
        public void WhitespaceOnOverflowAtlas_DoesNotSpawnEmptySubMesh()
        {
            var font = CreateThreeAtlasFont(out _, out _, out _, out var baseMat);
            // Add a whitespace glyph (' ') with atlasIndex == 1
            var spaceGlyph = new Glyph(20u, new GlyphMetrics(0, 0, 0f, 0f, 20f), new GlyphRect(0, 0, 0, 0), 1f, 1);
            font.glyphTable.Add(spaceGlyph);
            font.characterTable.Add(new TMP_Character(' ', font, spaceGlyph));
            font.ReadFontAssetDefinition();

            var canvasGo = new GameObject("WsAtlasCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var go = new GameObject("WsAtlasUI", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(canvasGo.transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSharedMaterial = baseMat;
            tmp.fontSize = 48f;
            tmp.text = "A A";
            tmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(1, tmp.textInfo.materialCount, "Whitespace with atlasIndex >= 1 must not allocate a submesh slot.");
            Assert.AreEqual(0, tmp.transform.childCount, "No empty submesh child should be spawned for whitespace.");
        }
    }
}
