// Clean-room Unbound UGUI/TMP regression tests for dynamic Transform.lossyScale SDF uv2/uv0.w tracking
// across TextMeshProUGUI, 3D TextMeshPro, TMP_SubMeshUI, TMP_SubMesh, synthetic bold sign preservation,
// Vulkan GPU pixel readback, and 0 B GC steady-state allocation (MIT License)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
    public class TextMeshProSdfScaleTrackingRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();
        private TMP_FontAsset m_DynamicFont;
        private TMP_FontAsset m_FallbackBoldFont;

        [SetUp]
        public void SetUp()
        {
            ShaderUtilities.GetShaderPropertyIDs();
            Font sourceFont = Resources.Load<Font>("TestFont")
                              ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                              ?? Font.CreateDynamicFontFromOSFont("Liberation Sans", 36);
            Assert.IsNotNull(sourceFont, "A test Font must be available.");

            m_DynamicFont = TMP_FontAsset.CreateFontAsset(
                sourceFont, 86, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            Assert.IsNotNull(m_DynamicFont);
            m_DynamicFont.name = "ScaleTestPrimary";
            m_DynamicFont.normalStyle = 0f;
            m_DynamicFont.boldStyle = 0.75f;
            m_DynamicFont.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 ", false);
            m_Created.Add(m_DynamicFont);
            if (m_DynamicFont.atlasTexture != null) m_Created.Add(m_DynamicFont.atlasTexture);
            if (m_DynamicFont.material != null) m_Created.Add(m_DynamicFont.material);

            m_FallbackBoldFont = TMP_FontAsset.CreateFontAsset(
                sourceFont, 74, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            Assert.IsNotNull(m_FallbackBoldFont);
            m_FallbackBoldFont.name = "ScaleTestWeightBold";
            m_FallbackBoldFont.normalStyle = 0f;
            m_FallbackBoldFont.boldStyle = 0.75f;
            m_FallbackBoldFont.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 ", false);
            m_Created.Add(m_FallbackBoldFont);
            if (m_FallbackBoldFont.atlasTexture != null) m_Created.Add(m_FallbackBoldFont.atlasTexture);
            if (m_FallbackBoldFont.material != null) m_Created.Add(m_FallbackBoldFont.material);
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
            m_DynamicFont = null;
            m_FallbackBoldFont = null;
        }

        private TMP_FontAsset CreateStaticBakedSdfFont(out Texture2D bakedAtlas, out Material mat)
        {
            const int atlasSize = 128;
            const int pad = 9;
            const int glyphX = 16;
            const int glyphY = 16;
            const int glyphW = 64;
            const int glyphH = 64;

            bakedAtlas = new Texture2D(atlasSize, atlasSize, TextureFormat.Alpha8, false);
            bakedAtlas.name = "ScaleBakedSdfAtlas";
            var pixels = new Color32[atlasSize * atlasSize];
            float cx = glyphX + glyphW * 0.5f;
            float cy = glyphY + glyphH * 0.5f;
            float outerR = 26f;
            float innerR = 13f;
            float spread = pad + 1f;

            for (int y = 0; y < atlasSize; y++)
            {
                for (int x = 0; x < atlasSize; x++)
                {
                    float dx = (x + 0.5f) - cx;
                    float dy = (y + 0.5f) - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float sd = Mathf.Min(outerR - dist, dist - innerR);
                    float alpha01 = Mathf.Clamp01(0.5f + sd / (2f * spread));
                    pixels[y * atlasSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha01 * 255f));
                }
            }
            bakedAtlas.SetPixels32(pixels);
            bakedAtlas.Apply(false, false);
            m_Created.Add(bakedAtlas);

            Shader legacySdfShader = Shader.Find("Hidden/Unbound/Tests/LegacyTmpSdfMobileUv2");
            Assert.IsNotNull(legacySdfShader, "Clean-room legacy uv2 SDF test shader must be found.");

            mat = new Material(legacySdfShader);
            mat.SetTexture(ShaderUtilities.ID_MainTex, bakedAtlas);
            mat.SetFloat(ShaderUtilities.ID_GradientScale, 10f);
            mat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 0.9f);
            mat.SetFloat(ShaderUtilities.ID_WeightNormal, 0f);
            mat.SetFloat(ShaderUtilities.ID_WeightBold, 0.75f);
            mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
            m_Created.Add(mat);

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = "ScaleBakedSdfFont";
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            fa.faceInfo = new FaceInfo
            {
                familyName = "ScaleBaked",
                styleName = "Regular",
                pointSize = 86,
                scale = 1f,
                lineHeight = 100f,
                ascentLine = 80f,
                capLine = 64f,
                meanLine = 46f,
                baseline = 0f,
                descentLine = -20f
            };
            SetFontField(fa, "m_AtlasWidth", atlasSize);
            SetFontField(fa, "m_AtlasHeight", atlasSize);
            SetFontField(fa, "m_AtlasPadding", pad);
            SetFontField(fa, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
            fa.atlasTextures = new[] { bakedAtlas };
            fa.atlas = null;
            fa.material = mat;

            var glyph = new Glyph(1u, new GlyphMetrics(glyphW, glyphH, 4f, 64f, 72f), new GlyphRect(glyphX, glyphY, glyphW, glyphH), 1f, 0);
            fa.glyphTable.Add(glyph);
            fa.characterTable.Add(new TMP_Character('0', fa, glyph));
            fa.ReadFontAssetDefinition();
            m_Created.Add(fa);
            return fa;
        }

        private static void SetFontField(TMP_FontAsset target, string fieldName, object value)
        {
            var fi = typeof(TMP_FontAsset).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Expected field {fieldName} on TMP_FontAsset");
            fi.SetValue(target, value);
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

        private static void AnalyzeGlyphRingPixels(Color32[] px, int w, int h, out int brightWhite, out int darkHole)
        {
            brightWhite = 0;
            darkHole = 0;
            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 c = px[y * w + x];
                    int luma = (c.r + c.g + c.b) / 3;
                    if (luma > 20)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                    if (luma >= 220) brightWhite++;
                }
            }
            if (maxX > minX + 6 && maxY > minY + 6)
            {
                int cx = (minX + maxX) / 2;
                int cy = (minY + maxY) / 2;
                for (int dy = -3; dy <= 3; dy++)
                {
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        Color32 c = px[(cy + dy) * w + (cx + dx)];
                        if ((c.r + c.g + c.b) / 3 < 40)
                            darkHole++;
                    }
                }
            }
        }

        private static double ComputeMae(Color32[] a, Color32[] b, out int maxDiff)
        {
            Assert.AreEqual(a.Length, b.Length);
            double sum = 0.0;
            maxDiff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int dr = Math.Abs(a[i].r - b[i].r);
                int dg = Math.Abs(a[i].g - b[i].g);
                int db = Math.Abs(a[i].b - b[i].b);
                int d = Math.Max(dr, Math.Max(dg, db));
                if (d > maxDiff) maxDiff = d;
                sum += (dr + dg + db) / 3.0;
            }
            return sum / a.Length;
        }

        // ------------------------------------------------------------------
        // Test 1: TextMeshProUGUI parent scale 0 -> 0.04 -> 1.0 updates uv2.y & uv0.w,
        // preserving synthetic bold sign, and respects isTextObjectScaleStatic.
        // ------------------------------------------------------------------
        [Test]
        public void TextMeshProUGUI_ParentScaleZeroToTinyToOne_UpdatesUv2AndUv0W_PreservingBoldSign()
        {
            var canvasGo = new GameObject("ScaleUguiCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            // Control spawned directly at (1, 1, 1)
            var ctrlParent = new GameObject("CtrlParent", typeof(RectTransform));
            ctrlParent.transform.SetParent(canvasGo.transform, false);
            ctrlParent.transform.localScale = Vector3.one;
            var ctrlGo = new GameObject("CtrlText", typeof(RectTransform), typeof(CanvasRenderer));
            ctrlGo.transform.SetParent(ctrlParent.transform, false);
            ctrlGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var ctrlTmp = ctrlGo.AddComponent<TextMeshProUGUI>();
            ctrlTmp.font = m_DynamicFont;
            ctrlTmp.fontSharedMaterial = m_DynamicFont.material;
            ctrlTmp.fontSize = 64f;
            ctrlTmp.text = "A<b>B</b>";
            ctrlTmp.ForceMeshUpdate(true, true);

            // Animated target: starts at (0,0,0) -> steps to (0.04,0.04,0.04) -> tweens to (1,1,1)
            var animParent = new GameObject("AnimParent", typeof(RectTransform));
            animParent.transform.SetParent(canvasGo.transform, false);
            animParent.transform.localScale = Vector3.zero;
            var animGo = new GameObject("AnimText", typeof(RectTransform), typeof(CanvasRenderer));
            animGo.transform.SetParent(animParent.transform, false);
            animGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var animTmp = animGo.AddComponent<TextMeshProUGUI>();
            animTmp.font = m_DynamicFont;
            animTmp.fontSharedMaterial = m_DynamicFont.material;
            animTmp.fontSize = 64f;
            animTmp.text = "A<b>B</b>";

            // Static-scale control: isTextObjectScaleStatic = true must remain at 1.0 regardless of parent scale
            var staticGo = new GameObject("StaticScaleText", typeof(RectTransform), typeof(CanvasRenderer));
            staticGo.transform.SetParent(animParent.transform, false);
            staticGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var staticTmp = staticGo.AddComponent<TextMeshProUGUI>();
            staticTmp.font = m_DynamicFont;
            staticTmp.fontSharedMaterial = m_DynamicFont.material;
            staticTmp.fontSize = 64f;
            staticTmp.isTextObjectScaleStatic = true;
            staticTmp.text = "A<b>B</b>";

            // Frame 0: localScale = (0, 0, 0)
            animTmp.ForceMeshUpdate(true, true);
            staticTmp.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();

            // Frame 1: localScale = (0.04, 0.04, 0.04) — simulates initial mesh build at tiny transient scale
            animParent.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);
            animTmp.ForceMeshUpdate(true, true);
            staticTmp.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();

            float ctrlNormalUv2 = ctrlTmp.mesh.uv2[0].y;
            float ctrlBoldUv2 = ctrlTmp.mesh.uv2[4].y;
            Assert.Greater(ctrlNormalUv2, 0.1f, "Control normal glyph must have positive uv2.y.");
            Assert.Less(ctrlBoldUv2, -0.1f, "Control synthetic bold glyph must have negative uv2.y.");
            Assert.AreEqual(ctrlNormalUv2 * 0.04f, animTmp.mesh.uv2[0].y, 1e-4f, "Transient 0.04 scale should bake 0.04x uv2.y.");
            Assert.AreEqual(ctrlNormalUv2, staticTmp.mesh.uv2[0].y, 1e-4f, "Static-scale text must ignore parent 0.04 scale.");

            // Frames 2..N: tween parent scale WITHOUT calling ForceMeshUpdate or changing .text
            float[] scaleSteps = { 0.15f, 0.45f, 0.85f, 1.2f, 1.0f };
            for (int s = 0; s < scaleSteps.Length; s++)
            {
                float sc = scaleSteps[s];
                animParent.transform.localScale = new Vector3(sc, sc, sc);
                Canvas.ForceUpdateCanvases();
                Assert.AreEqual(ctrlNormalUv2 * sc, animTmp.mesh.uv2[0].y, 1e-3f,
                    $"Step {s} (scale={sc}): normal mesh.uv2[0].y must track parent lossyScale.");
                Assert.AreEqual(ctrlBoldUv2 * sc, animTmp.mesh.uv2[4].y, 1e-3f,
                    $"Step {s} (scale={sc}): synthetic-bold mesh.uv2[4].y must track parent lossyScale and stay negative.");
            }

            // Final exact verification at (1, 1, 1) across all 8 vertices (normal 'A' + synthetic bold 'B')
            var ctrlUv2 = ctrlTmp.mesh.uv2;
            var animUv2 = animTmp.mesh.uv2;
            var ctrlUv0 = ctrlTmp.textInfo.meshInfo[0].uvs0;
            var animUv0 = animTmp.textInfo.meshInfo[0].uvs0;
            Assert.AreEqual(8, animTmp.textInfo.meshInfo[0].vertexCount);
            for (int v = 0; v < 8; v++)
            {
                Assert.AreEqual(ctrlUv2[v].y, animUv2[v].y, 1e-4f, $"Final vertex {v} mesh.uv2.y must match (1,1,1) control.");
                Assert.AreEqual(ctrlUv0[v].w, animUv0[v].w, 1e-4f, $"Final vertex {v} uvs0.w must match (1,1,1) control.");
                Assert.AreEqual(Math.Sign(ctrlUv2[v].y), Math.Sign(animUv2[v].y), $"Final vertex {v} must preserve bold sign.");
            }
            Assert.AreEqual(ctrlNormalUv2, staticTmp.mesh.uv2[0].y, 1e-4f, "Static-scale text must remain unchanged at 1.0.");

            // Steady-state 0 B GC allocation assertion when scale is unchanged
            Canvas.ForceUpdateCanvases();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
                Canvas.ForceUpdateCanvases();
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, alloc, $"Steady-state Canvas.ForceUpdateCanvases() allocated {alloc} B (must be 0 B).");
        }

        // ------------------------------------------------------------------
        // Test 2: 3D TextMeshPro parent scale 0 -> 0.04 -> 1.0 updates uv2.y & uv0.w,
        // preserving synthetic bold sign.
        // ------------------------------------------------------------------
        [Test]
        public void TextMeshPro3D_ParentScaleZeroToTinyToOne_UpdatesUv2AndUv0W_PreservingBoldSign()
        {
            var ctrlParent = new GameObject("Ctrl3DParent");
            m_Created.Add(ctrlParent);
            ctrlParent.transform.localScale = Vector3.one;
            var ctrlGo = new GameObject("Ctrl3DText", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            ctrlGo.transform.SetParent(ctrlParent.transform, false);
            ctrlGo.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 12f);
            var ctrlTmp = ctrlGo.AddComponent<TextMeshPro>();
            ctrlTmp.font = m_DynamicFont;
            ctrlTmp.fontSharedMaterial = m_DynamicFont.material;
            ctrlTmp.fontSize = 64f;
            ctrlTmp.text = "A<b>B</b>";
            ctrlTmp.ForceMeshUpdate(true, true);

            var animParent = new GameObject("Anim3DParent");
            m_Created.Add(animParent);
            animParent.transform.localScale = Vector3.zero;
            var animGo = new GameObject("Anim3DText", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            animGo.transform.SetParent(animParent.transform, false);
            animGo.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 12f);
            var animTmp = animGo.AddComponent<TextMeshPro>();
            animTmp.font = m_DynamicFont;
            animTmp.fontSharedMaterial = m_DynamicFont.material;
            animTmp.fontSize = 64f;
            animTmp.text = "A<b>B</b>";

            // Initial build at 0 -> tiny transient 0.04
            animTmp.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();

            animParent.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);
            animTmp.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();

            float ctrlNormalUv2 = ctrlTmp.mesh.uv2[0].y;
            float ctrlBoldUv2 = ctrlTmp.mesh.uv2[4].y;
            Assert.Greater(ctrlNormalUv2, 0.01f);
            Assert.Less(ctrlBoldUv2, -0.01f);
            Assert.AreEqual(ctrlNormalUv2 * 0.04f, animTmp.mesh.uv2[0].y, 1e-4f);

            // Scale ancestor up to (1, 1, 1) without calling ForceMeshUpdate
            animParent.transform.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();

            var ctrlUv2 = ctrlTmp.mesh.uv2;
            var animUv2 = animTmp.mesh.uv2;
            var ctrlUv0 = ctrlTmp.textInfo.meshInfo[0].uvs0;
            var animUv0 = animTmp.textInfo.meshInfo[0].uvs0;
            Assert.AreEqual(8, animTmp.textInfo.meshInfo[0].vertexCount);
            for (int v = 0; v < 8; v++)
            {
                Assert.AreEqual(ctrlUv2[v].y, animUv2[v].y, 1e-4f, $"3D vertex {v} mesh.uv2.y must match (1,1,1) control.");
                Assert.AreEqual(ctrlUv0[v].w, animUv0[v].w, 1e-4f, $"3D vertex {v} uvs0.w must match (1,1,1) control.");
                Assert.AreEqual(Math.Sign(ctrlUv2[v].y), Math.Sign(animUv2[v].y), $"3D vertex {v} must preserve bold sign.");
            }
        }

        // ------------------------------------------------------------------
        // Test 3: Fallback / weight-table sub-meshes (TMP_SubMeshUI & TMP_SubMesh)
        // update uv2.y & uv0.w in lockstep with parent scale changes.
        // ------------------------------------------------------------------
        [Test]
        public void SubMeshUI_And_SubMesh3D_UpdateUv2InLockstep_WhenParentScales()
        {
            m_DynamicFont.fontWeightTable[7].regularTypeface = m_FallbackBoldFont;

            // --- UI SubMeshUI ---
            var canvasGo = new GameObject("SubMeshScaleCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var uiCtrlParent = new GameObject("UiCtrlParent", typeof(RectTransform));
            uiCtrlParent.transform.SetParent(canvasGo.transform, false);
            var uiCtrlGo = new GameObject("UiCtrl", typeof(RectTransform), typeof(CanvasRenderer));
            uiCtrlGo.transform.SetParent(uiCtrlParent.transform, false);
            uiCtrlGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var uiCtrl = uiCtrlGo.AddComponent<TextMeshProUGUI>();
            uiCtrl.font = m_DynamicFont;
            uiCtrl.fontSharedMaterial = m_DynamicFont.material;
            uiCtrl.fontSize = 64f;
            uiCtrl.text = "A<b>B</b>";
            uiCtrl.ForceMeshUpdate(true, true);

            var uiAnimParent = new GameObject("UiAnimParent", typeof(RectTransform));
            uiAnimParent.transform.SetParent(canvasGo.transform, false);
            uiAnimParent.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);
            var uiAnimGo = new GameObject("UiAnim", typeof(RectTransform), typeof(CanvasRenderer));
            uiAnimGo.transform.SetParent(uiAnimParent.transform, false);
            uiAnimGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            var uiAnim = uiAnimGo.AddComponent<TextMeshProUGUI>();
            uiAnim.font = m_DynamicFont;
            uiAnim.fontSharedMaterial = m_DynamicFont.material;
            uiAnim.fontSize = 64f;
            uiAnim.text = "A<b>B</b>";
            uiAnim.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual(2, uiAnim.textInfo.materialCount, "UI text should have primary + weight-table submesh.");
            var uiSub = uiAnim.GetComponentInChildren<TMP_SubMeshUI>();
            Assert.IsNotNull(uiSub, "TMP_SubMeshUI child must exist.");
            var uiCtrlSub = uiCtrl.GetComponentInChildren<TMP_SubMeshUI>();
            Assert.IsNotNull(uiCtrlSub);

            uiAnimParent.transform.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();

            for (int v = 0; v < 4; v++)
            {
                Assert.AreEqual(uiCtrl.mesh.uv2[v].y, uiAnim.mesh.uv2[v].y, 1e-4f,
                    $"UI primary slot vertex {v} uv2.y must update to 1.0 scale.");
                Assert.AreEqual(uiCtrlSub.mesh.uv2[v].y, uiSub.mesh.uv2[v].y, 1e-4f,
                    $"TMP_SubMeshUI slot 1 vertex {v} uv2.y must update in lockstep to 1.0 scale.");
                Assert.AreEqual(uiCtrl.textInfo.meshInfo[1].uvs0[v].w, uiAnim.textInfo.meshInfo[1].uvs0[v].w, 1e-4f,
                    $"TMP_SubMeshUI slot 1 vertex {v} uvs0.w must update in lockstep.");
            }

            // --- 3D SubMesh ---
            var parent3dCtrl = new GameObject("Ctrl3DSubParent");
            m_Created.Add(parent3dCtrl);
            var go3dCtrl = new GameObject("Ctrl3DSub", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            go3dCtrl.transform.SetParent(parent3dCtrl.transform, false);
            go3dCtrl.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 12f);
            var tmp3dCtrl = go3dCtrl.AddComponent<TextMeshPro>();
            tmp3dCtrl.font = m_DynamicFont;
            tmp3dCtrl.fontSharedMaterial = m_DynamicFont.material;
            tmp3dCtrl.fontSize = 64f;
            tmp3dCtrl.text = "A<b>B</b>";
            tmp3dCtrl.ForceMeshUpdate(true, true);

            var parent3dAnim = new GameObject("Anim3DSubParent");
            m_Created.Add(parent3dAnim);
            parent3dAnim.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);
            var go3dAnim = new GameObject("Anim3DSub", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            go3dAnim.transform.SetParent(parent3dAnim.transform, false);
            go3dAnim.GetComponent<RectTransform>().sizeDelta = new Vector2(40f, 12f);
            var tmp3dAnim = go3dAnim.AddComponent<TextMeshPro>();
            tmp3dAnim.font = m_DynamicFont;
            tmp3dAnim.fontSharedMaterial = m_DynamicFont.material;
            tmp3dAnim.fontSize = 64f;
            tmp3dAnim.text = "A<b>B</b>";
            tmp3dAnim.ForceMeshUpdate(true, true);
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual(2, tmp3dAnim.textInfo.materialCount, "3D text should have primary + weight-table submesh.");
            var sub3d = tmp3dAnim.GetComponentInChildren<TMP_SubMesh>();
            Assert.IsNotNull(sub3d, "TMP_SubMesh child must exist.");
            var sub3dCtrl = tmp3dCtrl.GetComponentInChildren<TMP_SubMesh>();
            Assert.IsNotNull(sub3dCtrl);

            parent3dAnim.transform.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();

            for (int v = 0; v < 4; v++)
            {
                Assert.AreEqual(tmp3dCtrl.mesh.uv2[v].y, tmp3dAnim.mesh.uv2[v].y, 1e-4f,
                    $"3D primary slot vertex {v} uv2.y must update to 1.0 scale.");
                Assert.AreEqual(sub3dCtrl.mesh.uv2[v].y, sub3d.mesh.uv2[v].y, 1e-4f,
                    $"TMP_SubMesh slot 1 vertex {v} uv2.y must update in lockstep to 1.0 scale.");
                Assert.AreEqual(tmp3dCtrl.textInfo.meshInfo[1].uvs0[v].w, tmp3dAnim.textInfo.meshInfo[1].uvs0[v].w, 1e-4f,
                    $"TMP_SubMesh slot 1 vertex {v} uvs0.w must update in lockstep.");
            }
        }

        // ------------------------------------------------------------------
        // Test 4: PlayMode Vulkan GPU pixel-readback verifying scale-animated
        // TextMeshProUGUI and 3D TextMeshPro (0 -> 0.04 -> 1.0) render crisp
        // SDF glyphs matching a (1,1,1) control (NOT faint grey boxes!),
        // plus 0 B GC steady-state allocation assertion.
        // ------------------------------------------------------------------
        [UnityTest]
        public IEnumerator ScaleAnimatedSdfText_PlayMode_GpuPixelReadback_MatchesControlAndZeroSteadyStateGC()
        {
            var staticFont = CreateStaticBakedSdfFont(out _, out Material mat);

            var camGo = new GameObject("ScaleReadbackCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 64f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            // --- Part A: WorldSpace Canvas TextMeshProUGUI ---
            var canvasGo = new GameObject("ScaleReadbackCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);

            // 1. Capture (1, 1, 1) control
            var ctrlParent = new GameObject("UiCtrlRoot", typeof(RectTransform));
            ctrlParent.transform.SetParent(canvasGo.transform, false);
            ctrlParent.transform.localScale = Vector3.one;
            var ctrlGo = new GameObject("UiCtrlLabel", typeof(RectTransform), typeof(CanvasRenderer));
            ctrlGo.transform.SetParent(ctrlParent.transform, false);
            ctrlGo.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);
            var ctrlTmp = ctrlGo.AddComponent<TextMeshProUGUI>();
            ctrlTmp.font = staticFont;
            ctrlTmp.fontSharedMaterial = mat;
            ctrlTmp.fontSize = 96f;
            ctrlTmp.color = Color.white;
            ctrlTmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            ctrlTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            ctrlTmp.textWrappingMode = TextWrappingModes.NoWrap;
            ctrlTmp.text = "0";

            yield return null;
            Canvas.ForceUpdateCanvases();

            float expectedUiUv2 = ctrlTmp.mesh.uv2[0].y;
            Assert.Greater(expectedUiUv2, 0.5f, "Control UI uv2.y must be full scale.");
            Color32[] ctrlUiPx = null;
            bool hasGpu = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            if (hasGpu)
                ctrlUiPx = RenderToPixels(cam, 128, 128, m_Created);

            ctrlParent.SetActive(false);

            // 2. Spawn animated TextMeshProUGUI at (0,0,0) -> (0.04,0.04,0.04) -> tween to (1,1,1)
            var animParent = new GameObject("UiAnimRoot", typeof(RectTransform));
            animParent.transform.SetParent(canvasGo.transform, false);
            animParent.transform.localScale = Vector3.zero;
            var animGo = new GameObject("UiAnimLabel", typeof(RectTransform), typeof(CanvasRenderer));
            animGo.transform.SetParent(animParent.transform, false);
            animGo.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);
            var animTmp = animGo.AddComponent<TextMeshProUGUI>();
            animTmp.font = staticFont;
            animTmp.fontSharedMaterial = mat;
            animTmp.fontSize = 96f;
            animTmp.color = Color.white;
            animTmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            animTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            animTmp.textWrappingMode = TextWrappingModes.NoWrap;
            animTmp.text = "0";

            // Frame 0 at (0,0,0) -> step to (0.04,0.04,0.04) so initial mesh builds at tiny scale
            yield return null;
            animParent.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);
            animTmp.ForceMeshUpdate(true, true);
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(expectedUiUv2 * 0.04f, animTmp.mesh.uv2[0].y, 1e-3f,
                "Initial tiny-scale frame must bake ~0.04x uv2.y.");

            // Tween parent scale to (1,1,1) across frames without touching .text or calling ForceMeshUpdate
            float[] uiTween = { 0.2f, 0.6f, 1.2f, 1.0f };
            for (int i = 0; i < uiTween.Length; i++)
            {
                float s = uiTween[i];
                animParent.transform.localScale = new Vector3(s, s, s);
                yield return null;
            }
            Canvas.ForceUpdateCanvases();

            for (int v = 0; v < 4; v++)
            {
                Assert.AreEqual(expectedUiUv2, animTmp.mesh.uv2[v].y, 1e-4f,
                    $"Animated UI vertex {v} uv2.y must recover to full (1,1,1) scale.");
            }

            if (hasGpu)
            {
                Color32[] animUiPx = RenderToPixels(cam, 128, 128, m_Created);
                AnalyzeGlyphRingPixels(animUiPx, 128, 128, out int brightWhite, out int darkHole);
                double mae = ComputeMae(ctrlUiPx, animUiPx, out int maxDiff);
                Assert.Greater(brightWhite, 200,
                    $"Animated TextMeshProUGUI must render crisp bright SDF stroke (>=220 luma), got bright={brightWhite}, mae={mae:F2}, maxDiff={maxDiff}.");
                Assert.Greater(darkHole, 25,
                    $"Animated TextMeshProUGUI center hole must stay dark cutout (<40 luma), got darkHole={darkHole}/49.");
                Assert.Less(mae, 1.0,
                    $"Animated TextMeshProUGUI GPU output must match (1,1,1) control (MAE={mae:F3}, maxDiff={maxDiff}).");
                Assert.LessOrEqual(maxDiff, 4,
                    $"Animated TextMeshProUGUI max per-pixel channel diff vs control must be <=4, got {maxDiff}.");
            }

            // Steady-state 0 B GC check in PlayMode
            Canvas.ForceUpdateCanvases();
            long gcBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
                Canvas.ForceUpdateCanvases();
            long gcAlloc = GC.GetAllocatedBytesForCurrentThread() - gcBefore;
            Assert.AreEqual(0L, gcAlloc, $"PlayMode steady-state Canvas.ForceUpdateCanvases() allocated {gcAlloc} B (must be 0 B).");

            canvasGo.SetActive(false);

            // --- Part B: 3D TextMeshPro GPU pixel-readback control ---
            // Scale camera to match 3D TextMeshPro 0.1x world-unit scale (12.8x12.8 world units)
            cam.orthographicSize = 6.4f;

            var ctrl3dParent = new GameObject("Ctrl3DReadbackParent");
            m_Created.Add(ctrl3dParent);
            ctrl3dParent.transform.localScale = Vector3.one;
            var ctrl3dGo = new GameObject("Ctrl3DReadbackLabel", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            ctrl3dGo.transform.SetParent(ctrl3dParent.transform, false);
            ctrl3dGo.GetComponent<RectTransform>().sizeDelta = new Vector2(12.8f, 12.8f);
            var ctrl3d = ctrl3dGo.AddComponent<TextMeshPro>();
            ctrl3d.font = staticFont;
            ctrl3d.fontSharedMaterial = mat;
            ctrl3d.fontSize = 96f;
            ctrl3d.color = Color.white;
            ctrl3d.horizontalAlignment = HorizontalAlignmentOptions.Center;
            ctrl3d.verticalAlignment = VerticalAlignmentOptions.Middle;
            ctrl3d.textWrappingMode = TextWrappingModes.NoWrap;
            ctrl3d.text = "0";

            yield return null;
            Canvas.ForceUpdateCanvases();

            float expected3dUv2 = ctrl3d.mesh.uv2[0].y;
            Assert.Greater(expected3dUv2, 0.05f, "Control 3D uv2.y must be full scale.");
            Color32[] ctrl3dPx = null;
            if (hasGpu)
                ctrl3dPx = RenderToPixels(cam, 128, 128, m_Created);

            ctrl3dParent.SetActive(false);

            var anim3dParent = new GameObject("Anim3DReadbackParent");
            m_Created.Add(anim3dParent);
            anim3dParent.transform.localScale = Vector3.zero;
            var anim3dGo = new GameObject("Anim3DReadbackLabel", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            anim3dGo.transform.SetParent(anim3dParent.transform, false);
            anim3dGo.GetComponent<RectTransform>().sizeDelta = new Vector2(12.8f, 12.8f);
            var anim3d = anim3dGo.AddComponent<TextMeshPro>();
            anim3d.font = staticFont;
            anim3d.fontSharedMaterial = mat;
            anim3d.fontSize = 96f;
            anim3d.color = Color.white;
            anim3d.horizontalAlignment = HorizontalAlignmentOptions.Center;
            anim3d.verticalAlignment = VerticalAlignmentOptions.Middle;
            anim3d.textWrappingMode = TextWrappingModes.NoWrap;
            anim3d.text = "0";

            yield return null;
            anim3dParent.transform.localScale = new Vector3(0.04f, 0.04f, 0.04f);
            anim3d.ForceMeshUpdate(true, true);
            yield return null;
            Canvas.ForceUpdateCanvases();

            anim3dParent.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
            yield return null;
            anim3dParent.transform.localScale = Vector3.one;
            yield return null;
            Canvas.ForceUpdateCanvases();

            for (int v = 0; v < 4; v++)
            {
                Assert.AreEqual(expected3dUv2, anim3d.mesh.uv2[v].y, 1e-4f,
                    $"Animated 3D TextMeshPro vertex {v} uv2.y must recover to full (1,1,1) scale.");
            }

            if (hasGpu)
            {
                Color32[] anim3dPx = RenderToPixels(cam, 128, 128, m_Created);
                AnalyzeGlyphRingPixels(anim3dPx, 128, 128, out int brightWhite3d, out int darkHole3d);
                double mae3d = ComputeMae(ctrl3dPx, anim3dPx, out int maxDiff3d);
                Assert.Greater(brightWhite3d, 200,
                    $"Animated 3D TextMeshPro must render crisp bright SDF stroke (>=220 luma), got bright={brightWhite3d}, mae={mae3d:F2}, maxDiff={maxDiff3d}.");
                Assert.Greater(darkHole3d, 25,
                    $"Animated 3D TextMeshPro center hole must stay dark cutout (<40 luma), got darkHole={darkHole3d}/49.");
                Assert.Less(mae3d, 1.0,
                    $"Animated 3D TextMeshPro GPU output must match (1,1,1) control (MAE={mae3d:F3}, maxDiff={maxDiff3d}).");
                Assert.LessOrEqual(maxDiff3d, 4,
                    $"Animated 3D TextMeshPro max per-pixel diff vs control must be <=4, got {maxDiff3d}.");
            }
        }
    }
}
