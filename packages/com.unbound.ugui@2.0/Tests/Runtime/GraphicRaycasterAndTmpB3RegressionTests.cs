// Clean-room Unbound UGUI/TMP regression tests for GraphicRaycaster null-CanvasRenderer safety,
// static baked SDF TEXCOORD1 (uv2) scale rendering, and 3D TextMeshPro 0.1x world-unit scaling (MIT License)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class GraphicRaycasterAndTmpB3RegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();
        private TMP_FontAsset m_DynamicFont;

        [SetUp]
        public void SetUp()
        {
            ShaderUtilities.GetShaderPropertyIDs();
            Font sourceFont = Resources.Load<Font>("TestFont")
                              ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                              ?? Font.CreateDynamicFontFromOSFont("Liberation Sans", 36);
            Assert.IsNotNull(sourceFont, "A test Font must be available.");

            m_DynamicFont = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                86,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);
            Assert.IsNotNull(m_DynamicFont);
            m_DynamicFont.normalStyle = 0f;
            m_DynamicFont.boldStyle = 0.75f;
            m_Created.Add(m_DynamicFont);
            if (m_DynamicFont.atlasTexture != null)
                m_Created.Add(m_DynamicFont.atlasTexture);
            if (m_DynamicFont.material != null)
                m_Created.Add(m_DynamicFont.material);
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
        }

        private TMP_FontAsset CreateStaticBakedSdfFont(out Texture2D bakedAtlas)
        {
            const int atlasSize = 128;
            const int pad = 9;
            const int glyphX = 16;
            const int glyphY = 16;
            const int glyphW = 64;
            const int glyphH = 64;

            // Bake a clean synthetic SDF ring ('O'/'0' shape) into an Alpha8 texture:
            // distance inside ring stroke > 0.5 (up to 1.0), exterior & center hole < 0.5 (down to 0.0).
            bakedAtlas = new Texture2D(atlasSize, atlasSize, TextureFormat.Alpha8, false);
            bakedAtlas.name = "StaticBakedSdfAtlas";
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
                    // Signed distance to annulus [innerR, outerR]: positive inside stroke, negative outside
                    float sdOuter = outerR - dist;
                    float sdInner = dist - innerR;
                    float sd = Mathf.Min(sdOuter, sdInner);
                    float alpha01 = Mathf.Clamp01(0.5f + sd / (2f * spread));
                    byte a = (byte)Mathf.RoundToInt(alpha01 * 255f);
                    pixels[y * atlasSize + x] = new Color32(255, 255, 255, a);
                }
            }
            bakedAtlas.SetPixels32(pixels);
            bakedAtlas.Apply(false, false);
            m_Created.Add(bakedAtlas);

            var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fa.name = "StaticBakedSdfFont";
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            var fi = new FaceInfo
            {
                familyName = "StaticBaked",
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
            fa.faceInfo = fi;
            SetFontField(fa, "m_AtlasWidth", atlasSize);
            SetFontField(fa, "m_AtlasHeight", atlasSize);
            SetFontField(fa, "m_AtlasPadding", pad);
            SetFontField(fa, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
            // Match Unity serialized static baked SDF assets where m_AtlasTextures[0] holds the atlas and legacy `atlas` is null.
            fa.atlasTextures = new[] { bakedAtlas };
            fa.atlas = null;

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

        private sealed class NoCanvasRendererGraphic : Graphic { }

        // ------------------------------------------------------------------
        // Defect #1: GraphicRaycaster.Raycast with missing CanvasRenderer
        // ------------------------------------------------------------------
        [UnityTest]
        public IEnumerator GraphicRaycaster_MissingCanvasRenderer_And_3DTextMeshPro_ZeroExceptions_And_ZeroGC()
        {
            var esGo = new GameObject("RegEventSystem", typeof(EventSystem));
            m_Created.Add(esGo);
            var eventSystem = esGo.GetComponent<EventSystem>();

            var canvasGo = new GameObject("RegRaycastCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            m_Created.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var raycaster = canvasGo.GetComponent<GraphicRaycaster>();

            // Control: valid UI graphic with CanvasRenderer MUST still be hit.
            var validImgGo = new GameObject("ValidHitImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            validImgGo.transform.SetParent(canvasGo.transform, false);
            var validRt = validImgGo.GetComponent<RectTransform>();
            validRt.anchorMin = Vector2.zero;
            validRt.anchorMax = Vector2.one;
            validRt.offsetMin = Vector2.zero;
            validRt.offsetMax = Vector2.zero;
            var validImg = validImgGo.GetComponent<Image>();
            validImg.raycastTarget = true;

            // Case 1: 3D TextMeshPro placed under a Canvas (no CanvasRenderer, raycastTarget = true).
            var tmp3dGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            tmp3dGo.transform.SetParent(canvasGo.transform, false);
            var tmp3d = tmp3dGo.AddComponent<TextMeshPro>();
            tmp3d.raycastTarget = true;
            tmp3d.font = m_DynamicFont;
            tmp3d.text = "Tap";
            Assert.IsTrue(tmp3dGo.GetComponent<CanvasRenderer>() == null, "3D TextMeshPro must not have a CanvasRenderer.");

            // Case 2: Graphic subclass registered in GraphicRegistry without a CanvasRenderer attached.
            var noCrGo = new GameObject("NoCanvasRendererGraphicGo", typeof(RectTransform));
            noCrGo.transform.SetParent(canvasGo.transform, false);
            var noCrRt = noCrGo.GetComponent<RectTransform>();
            noCrRt.anchorMin = Vector2.zero;
            noCrRt.anchorMax = Vector2.one;
            noCrRt.offsetMin = Vector2.zero;
            noCrRt.offsetMax = Vector2.zero;
            var noCrGraphic = noCrGo.AddComponent<NoCanvasRendererGraphic>();
            noCrGraphic.raycastTarget = true;
            Assert.IsTrue(noCrGraphic.canvasRenderer == null, "NoCanvasRendererGraphic must report null canvasRenderer.");

            yield return null;
            Canvas.ForceUpdateCanvases();

            Vector2 center = new Vector2(canvas.renderingDisplaySize.x * 0.5f, canvas.renderingDisplaySize.y * 0.5f);
            var pointerData = new PointerEventData(eventSystem)
            {
                position = center
            };
            var results = new List<RaycastResult>(8);

            // Must not throw MissingComponentException or NullReferenceException, and must still hit ValidHitImage.
            Assert.DoesNotThrow(() => raycaster.Raycast(pointerData, results));
            Assert.AreEqual(1, results.Count, "ValidHitImage should be hit while missing-CanvasRenderer graphics are skipped.");
            Assert.AreEqual(validImgGo, results[0].gameObject);

            // Warm up and verify 0 B GC across 100 steady-state Raycast calls.
            results.Clear();
            raycaster.Raycast(pointerData, results);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                results.Clear();
                raycaster.Raycast(pointerData, results);
            }
            long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, alloc, $"GraphicRaycaster.Raycast with missing CanvasRenderer allocated {alloc} B (must be 0 B).");

            // Control: 3D TextMeshPro must never register into Canvas GraphicRegistry (initially,
            // after canvas hierarchy toggle, or after raycastTarget toggle), while valid Image stays registered.
            Assert.IsTrue(GraphicRegistry.GetGraphicsForCanvas(canvas).Contains(validImg),
                "ValidHitImage must be registered in GraphicRegistry.GetGraphicsForCanvas.");
            Assert.IsFalse(GraphicRegistry.GetGraphicsForCanvas(canvas).Contains(tmp3d),
                "3D TextMeshPro must not register in GraphicRegistry.GetGraphicsForCanvas.");
            Assert.IsFalse(GraphicRegistry.GetRaycastableGraphicsForCanvas(canvas).Contains(tmp3d),
                "3D TextMeshPro must not register in GraphicRegistry.GetRaycastableGraphicsForCanvas.");

            canvas.enabled = false;
            canvas.enabled = true;
            Assert.IsTrue(GraphicRegistry.GetGraphicsForCanvas(canvas).Contains(validImg),
                "ValidHitImage must re-register in GraphicRegistry after Canvas hierarchy change.");
            Assert.IsFalse(GraphicRegistry.GetGraphicsForCanvas(canvas).Contains(tmp3d),
                "3D TextMeshPro must remain excluded from GraphicRegistry after Canvas hierarchy change.");
            Assert.IsFalse(GraphicRegistry.GetRaycastableGraphicsForCanvas(canvas).Contains(tmp3d),
                "3D TextMeshPro must remain excluded from raycastable GraphicRegistry after Canvas hierarchy change.");

            tmp3d.raycastTarget = false;
            tmp3d.raycastTarget = true;
            Assert.IsFalse(GraphicRegistry.GetGraphicsForCanvas(canvas).Contains(tmp3d),
                "3D TextMeshPro must remain excluded from GraphicRegistry after raycastTarget toggle.");
            Assert.IsFalse(GraphicRegistry.GetRaycastableGraphicsForCanvas(canvas).Contains(tmp3d),
                "3D TextMeshPro must remain excluded from raycastable GraphicRegistry after raycastTarget toggle.");

            // Control: attaching a CanvasRenderer later must be picked up by canvasRenderer accessor (no stale placeholder cache),
            // and destroying it must revert safely to null without throwing in GraphicRaycaster.Raycast.
            var newCr = noCrGo.AddComponent<CanvasRenderer>();
            Assert.AreEqual(newCr, noCrGraphic.canvasRenderer,
                "Graphic.canvasRenderer must pick up a newly attached CanvasRenderer.");
            UnityEngine.Object.DestroyImmediate(newCr);
            Assert.IsTrue(noCrGraphic.canvasRenderer == null,
                "Graphic.canvasRenderer must return null after CanvasRenderer is destroyed.");
            yield return null;
            Canvas.ForceUpdateCanvases();
            results.Clear();
            Assert.DoesNotThrow(() => raycaster.Raycast(pointerData, results));
            Assert.AreEqual(1, results.Count, "ValidHitImage should remain hit after sibling CanvasRenderer is destroyed.");
            Assert.AreEqual(validImgGo, results[0].gameObject);
        }

        // ------------------------------------------------------------------
        // Defect #2a: Static baked SDF TMP uv2 (TEXCOORD1) signed scale contract
        // ------------------------------------------------------------------
        [Test]
        public void StaticBakedSdfFont_PopulatesUv2SignedScale_ForNormalAndSyntheticBold()
        {
            var staticFont = CreateStaticBakedSdfFont(out Texture2D bakedAtlas);
            Shader legacySdfShader = Shader.Find("Hidden/Unbound/Tests/LegacyTmpSdfMobileUv2");
            Assert.IsNotNull(legacySdfShader, "Clean-room legacy uv2 SDF test shader must be found.");

            var mat = new Material(legacySdfShader);
            mat.SetTexture(ShaderUtilities.ID_MainTex, bakedAtlas);
            mat.SetFloat(ShaderUtilities.ID_GradientScale, 10f);
            mat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 0.9f);
            mat.SetFloat(ShaderUtilities.ID_WeightNormal, 0f);
            mat.SetFloat(ShaderUtilities.ID_WeightBold, 0.75f);
            staticFont.material = mat;
            m_Created.Add(mat);

            var canvasGo = new GameObject("StaticSdfUv2Canvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var tmpGo = new GameObject("StaticSdfUv2Label", typeof(RectTransform), typeof(CanvasRenderer));
            tmpGo.transform.SetParent(canvasGo.transform, false);
            tmpGo.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);
            var tmp = tmpGo.AddComponent<TextMeshProUGUI>();
            tmp.font = staticFont;
            tmp.fontSharedMaterial = mat;
            tmp.fontSize = 96f;
            tmp.color = Color.white;
            tmp.text = "0";
            tmp.ForceMeshUpdate(true, true);

            var uvs0 = tmp.textInfo.meshInfo[0].uvs0;
            var uvs2 = tmp.textInfo.meshInfo[0].uvs2;
            var meshUv2 = tmp.mesh.uv2;
            Assert.AreEqual(4, tmp.textInfo.meshInfo[0].vertexCount);
            Assert.IsNotNull(meshUv2);
            Assert.GreaterOrEqual(meshUv2.Length, 4);
            for (int v = 0; v < 4; v++)
            {
                Assert.Greater(uvs0[v].w, 0.1f, $"Normal vertex {v} must have positive uv0.w.");
                Assert.AreEqual(uvs0[v].w, uvs2[v].y, 1e-4f, $"Normal vertex {v} must mirror SDF scale into uvs2.y.");
                Assert.AreEqual(uvs0[v].w, meshUv2[v].y, 1e-4f, $"Uploaded mesh.uv2[{v}].y must contain SDF scale.");
            }

            // Control: synthetic bold must negate uv2.y just like uv0.w.
            tmp.fontStyle = FontStyles.Bold;
            tmp.ForceMeshUpdate(true, true);
            var boldMeshUv2 = tmp.mesh.uv2;
            for (int v = 0; v < 4; v++)
            {
                Assert.Less(boldMeshUv2[v].y, -0.1f, $"Bold vertex {v} must have negative mesh.uv2.y.");
                Assert.AreEqual(tmp.textInfo.meshInfo[0].uvs0[v].w, boldMeshUv2[v].y, 1e-4f);
            }
        }

        // ------------------------------------------------------------------
        // Defect #2b: Vulkan GPU pixel-readback on static baked SDF glyph
        // ------------------------------------------------------------------
        [Test]
        public void StaticBakedSdfFont_GpuPixelReadback_RendersCrispAlphaCutoutInsteadOfSolidGreyBox()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            var staticFont = CreateStaticBakedSdfFont(out Texture2D bakedAtlas);
            Shader legacySdfShader = Shader.Find("Hidden/Unbound/Tests/LegacyTmpSdfMobileUv2");
            Assert.IsNotNull(legacySdfShader, "Clean-room legacy uv2 SDF test shader must be found.");

            var mat = new Material(legacySdfShader);
            mat.SetTexture(ShaderUtilities.ID_MainTex, bakedAtlas);
            mat.SetFloat(ShaderUtilities.ID_GradientScale, 10f);
            mat.SetFloat(ShaderUtilities.ID_ScaleRatio_A, 0.9f);
            mat.SetFloat(ShaderUtilities.ID_WeightNormal, 0f);
            mat.SetFloat(ShaderUtilities.ID_WeightBold, 0.75f);
            mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
            staticFont.material = mat;
            m_Created.Add(mat);

            var camGo = new GameObject("StaticSdfCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 64f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var canvasGo = new GameObject("StaticSdfCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvasGo.transform.position = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);

            var tmpGo = new GameObject("StaticSdfLabel", typeof(RectTransform), typeof(CanvasRenderer));
            tmpGo.transform.SetParent(canvasGo.transform, false);
            tmpGo.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 128f);
            var tmp = tmpGo.AddComponent<TextMeshProUGUI>();
            tmp.font = staticFont;
            tmp.fontSharedMaterial = mat;
            tmp.fontSize = 96f;
            tmp.color = Color.white;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.text = "0";
            tmp.ForceMeshUpdate(true, true);

            var rt = new RenderTexture(128, 128, 16, RenderTextureFormat.ARGB32);
            var readback = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            m_Created.Add(rt);
            m_Created.Add(readback);

            Canvas.ForceUpdateCanvases();
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            readback.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
            readback.Apply(false, false);
            RenderTexture.active = prev;
            cam.targetTexture = null;

            Color32[] px = readback.GetPixels32();
            int brightWhitePixels = 0;
            int midGreyPixels = 0;
            int darkHolePixels = 0;
            int minX = 128, maxX = -1, minY = 128, maxY = -1;

            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    Color32 c = px[y * 128 + x];
                    int luma = (c.r + c.g + c.b) / 3;
                    if (luma > 20)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                    if (luma >= 220) brightWhitePixels++;
                    else if (luma >= 90 && luma <= 165) midGreyPixels++;
                }
            }

            Assert.Greater(brightWhitePixels, 200,
                $"Static baked SDF glyph must render bright white stroke pixels (>=220 luma), got bright={brightWhitePixels}, midGrey={midGreyPixels}.");
            Assert.Greater(maxX - minX, 20, "Rendered glyph bounding box should span >20 px horizontally.");
            Assert.Greater(maxY - minY, 20, "Rendered glyph bounding box should span >20 px vertically.");

            // Inside the glyph's bounding box center (the hole of the '0' ring), pixels must be dark background (<40 luma),
            // proving alpha cutout rather than a solid filled rectangle.
            int centerX = (minX + maxX) / 2;
            int centerY = (minY + maxY) / 2;
            for (int dy = -3; dy <= 3; dy++)
            {
                for (int dx = -3; dx <= 3; dx++)
                {
                    Color32 c = px[(centerY + dy) * 128 + (centerX + dx)];
                    if ((c.r + c.g + c.b) / 3 < 40)
                        darkHolePixels++;
                }
            }
            Assert.Greater(darkHolePixels, 25,
                $"Center hole of baked SDF '0' glyph must show dark background cutout (<40 luma), got {darkHolePixels}/49 dark pixels (midGrey={midGreyPixels}).");
        }

        // ------------------------------------------------------------------
        // Defect #3: 3D TextMeshPro 0.1x world-unit scaling, AutoSize ("Tap") & Truncate ("0" badge)
        // ------------------------------------------------------------------
        [Test]
        public void TextMeshPro3D_UsesOneTenthWorldUnitScale_AutoSizeAndTruncateBadgeMatchUnity()
        {
            // 1. Direct 1:10 scale control comparing 3D TextMeshPro vs UI TextMeshProUGUI at identical fontSize.
            var canvasGo = new GameObject("ScaleControlCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var uguiGo = new GameObject("UguiScaleControl", typeof(RectTransform), typeof(CanvasRenderer));
            uguiGo.transform.SetParent(canvasGo.transform, false);
            uguiGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 200f);
            var ugui = uguiGo.AddComponent<TextMeshProUGUI>();
            ugui.font = m_DynamicFont;
            ugui.fontSharedMaterial = m_DynamicFont.material;
            ugui.fontSize = 36f;
            ugui.enableAutoSizing = false;
            ugui.textWrappingMode = TextWrappingModes.NoWrap;
            ugui.text = "Tap";
            ugui.ForceMeshUpdate(true, true);

            var tmp3dGo = new GameObject("Tmp3dScaleControl", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(tmp3dGo);
            tmp3dGo.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 200f);
            var tmp3d = tmp3dGo.AddComponent<TextMeshPro>();
            tmp3d.font = m_DynamicFont;
            tmp3d.fontSharedMaterial = m_DynamicFont.material;
            tmp3d.fontSize = 36f;
            tmp3d.enableAutoSizing = false;
            tmp3d.textWrappingMode = TextWrappingModes.NoWrap;
            tmp3d.text = "Tap";
            tmp3d.ForceMeshUpdate(true, true);

            Assert.AreEqual(ugui.textInfo.lineInfo[0].width * 0.1f, tmp3d.textInfo.lineInfo[0].width, 1e-3f,
                "3D TextMeshPro line width must be exactly 0.1x of TextMeshProUGUI at the same point size.");
            Assert.AreEqual(ugui.textInfo.lineInfo[0].lineHeight * 0.1f, tmp3d.textInfo.lineInfo[0].lineHeight, 1e-3f,
                "3D TextMeshPro line height must be exactly 0.1x of TextMeshProUGUI at the same point size.");
            Assert.AreEqual(ugui.textInfo.characterInfo[0].scale * 0.1f, tmp3d.textInfo.characterInfo[0].scale, 1e-4f,
                "3D TextMeshPro characterInfo.scale must be 0.1x of TextMeshProUGUI.");
            Assert.AreEqual(36f, tmp3d.textInfo.characterInfo[0].pointSize, 1e-4f,
                "3D TextMeshPro characterInfo.pointSize must remain in points (36).");
            // Both UGUI and 3D TMP round GetPreferredValues() up to the next 0.01 step in Unity 6000.0.71f1,
            // so tmp3d.GetPreferredValues().x can exceed ugui.GetPreferredValues().x * 0.1f by up to 0.01.
            Assert.AreEqual(ugui.GetPreferredValues().x * 0.1f, tmp3d.GetPreferredValues().x, 0.011f,
                "3D TextMeshPro preferred width must be 0.1x of TextMeshProUGUI (within 0.01 preferred-value rounding).");

            // 2. AutoSize "Tap" regression (240x101 box, fontSizeMin=72, fontSizeMax=500):
            // With 0.1x world-unit scaling, 500 pt (~58 units tall) fits inside 240x101 (NOT oversized ~86 units!).
            var tapGo = new GameObject("TutorialTap3D", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(tapGo);
            tapGo.GetComponent<RectTransform>().sizeDelta = new Vector2(240.3f, 101.0f);
            var tapTmp = tapGo.AddComponent<TextMeshPro>();
            tapTmp.font = m_DynamicFont;
            tapTmp.fontSharedMaterial = m_DynamicFont.material;
            tapTmp.enableAutoSizing = true;
            tapTmp.fontSizeMin = 72f;
            tapTmp.fontSizeMax = 500f;
            tapTmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tapTmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tapTmp.overflowMode = TextOverflowModes.Overflow;
            tapTmp.text = "Tap";
            tapTmp.ForceMeshUpdate(true, true);

            Assert.AreEqual(500f, tapTmp.fontSize, 0.1f,
                "3D TextMeshPro 'Tap' in 240x101 box with max=500 should resolve to 500 pt (~50 world units), not clamp to ~86.");
            Assert.Less(tapTmp.textBounds.size.y, 75f,
                "3D TextMeshPro 'Tap' rendered height must stay proportional (~58 units), not 1.6x oversized (~100 units).");

            // 3. Single-char "0" badge with Truncate regression (35x35 box, fontSizeMin=100, fontSizeMax=260, Truncate):
            // With 0.1x world-unit scaling, 260 pt (~30 units tall) fits inside 35x35 and renders all 4 quad vertices!
            var badgeGo = new GameObject("LabelLevel3D", typeof(RectTransform), typeof(MeshFilter), typeof(MeshRenderer));
            m_Created.Add(badgeGo);
            badgeGo.GetComponent<RectTransform>().sizeDelta = new Vector2(35f, 35f);
            var badgeTmp = badgeGo.AddComponent<TextMeshPro>();
            badgeTmp.font = m_DynamicFont;
            badgeTmp.fontSharedMaterial = m_DynamicFont.material;
            badgeTmp.enableAutoSizing = true;
            badgeTmp.fontSizeMin = 100f;
            badgeTmp.fontSizeMax = 260f;
            badgeTmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            badgeTmp.verticalAlignment = VerticalAlignmentOptions.Geometry;
            badgeTmp.overflowMode = TextOverflowModes.Truncate;
            badgeTmp.text = "0";
            badgeTmp.ForceMeshUpdate(true, true);

            Assert.IsFalse(badgeTmp.isTextTruncated,
                "3D TextMeshPro '0' badge in 35x35 box (min=100, max=260) must NOT be truncated away.");
            Assert.AreEqual(1, badgeTmp.textInfo.characterCount, "Expected 1 character for '0' badge.");
            Assert.AreEqual(4, badgeTmp.textInfo.meshInfo[0].vertexCount,
                "Expected 4 quad vertices for '0' badge (was 0 before 0.1x 3D scaling fix).");
            Assert.GreaterOrEqual(badgeTmp.fontSize, 200f,
                "3D TextMeshPro '0' badge fontSize should fit near max (260 pt -> ~30 units <= 35).");
            Assert.LessOrEqual(badgeTmp.textBounds.size.x, 35.1f);
            Assert.LessOrEqual(badgeTmp.textBounds.size.y, 35.1f);
        }
    }
}
