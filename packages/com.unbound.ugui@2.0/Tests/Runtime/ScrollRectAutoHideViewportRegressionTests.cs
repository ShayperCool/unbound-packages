// Clean-room Unbound UGUI ScrollRect AutoHideAndExpandViewport, Mask, and dynamic
// ContentSizeFitter regression tests (PlayMode + GPU readback) (MIT License)
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TMPro.Tests
{
    public class ScrollRectAutoHideViewportRegressionTests
    {
        private readonly List<UnityEngine.Object> m_Created = new List<UnityEngine.Object>();
        private Font m_Font;
        private Sprite m_WhiteSprite;

        [SetUp]
        public void SetUp()
        {
            m_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (m_Font == null)
                m_Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (m_Font == null)
                m_Font = Font.CreateDynamicFontFromOSFont("Liberation Sans", 18);
            Assert.IsNotNull(m_Font, "A built-in or OS Font must be available.");

            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, false);
            m_Created.Add(tex);
            m_WhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            m_Created.Add(m_WhiteSprite);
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
            m_Font = null;
            m_WhiteSprite = null;
        }

        private GameObject CreateScreenSpaceOverlayCanvas(float w = 640f, float h = 480f)
        {
            var go = new GameObject("ScrollRectTestCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            return go;
        }

        [UnityTest]
        public IEnumerator Gpu_AutoHideAndExpandViewport_ZeroSerializedViewport_WithMaskAndPooledText_RendersVisibleText()
        {
            const int width = 512;
            const int height = 320;

            var camGo = new GameObject("ScrollRectMaskCam", typeof(Camera));
            m_Created.Add(camGo);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            m_Created.Add(rt);
            cam.targetTexture = rt;

            var canvasGo = new GameObject("ScrollRectGpuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            m_Created.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;

            // Scroll View occupying top/center portion (inset 32px on all sides so we can also verify mask clipping outside)
            var svGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect));
            svGo.transform.SetParent(canvasGo.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero;
            svRt.anchorMax = Vector2.one;
            svRt.offsetMin = new Vector2(32f, 32f);
            svRt.offsetMax = new Vector2(-32f, -32f);

            // Viewport serialized with zero anchors/sizeDelta (standard driven-property prefab state)
            var vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Mask));
            vpGo.transform.SetParent(svRt, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.zero;
            vpRt.anchoredPosition = Vector2.zero;
            vpRt.sizeDelta = Vector2.zero;
            vpRt.pivot = new Vector2(0f, 1f);
            var vpImg = vpGo.GetComponent<Image>();
            vpImg.sprite = m_WhiteSprite;
            vpImg.type = Image.Type.Sliced;
            vpImg.color = Color.white;
            var mask = vpGo.GetComponent<Mask>();
            mask.showMaskGraphic = false;

            // Content with VerticalLayoutGroup (childControlWidth=true, childControlHeight=false) + ContentSizeFitter (vertical=PreferredSize)
            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(vpRt, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;
            contentRt.pivot = new Vector2(0f, 1f);

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childAlignment = TextAnchor.UpperLeft;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Vertical Scrollbar (thickness 20, spacing -3 => viewport inset -17)
            var sbGo = new GameObject("ScrollbarVertical", typeof(RectTransform), typeof(Scrollbar));
            sbGo.transform.SetParent(svRt, false);
            var sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 1f);
            sbRt.anchoredPosition = Vector2.zero;
            sbRt.sizeDelta = new Vector2(20f, -17f);
            var sb = sbGo.GetComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt;
            sr.content = contentRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.verticalScrollbar = sb;
            sr.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            sr.horizontalScrollbarSpacing = -3f;
            sr.verticalScrollbarSpacing = -3f;

            // Pre-instantiate inactive pooled Text + ContentSizeFitter children, then activate with SetAsLastSibling
            var pool = new List<Text>();
            for (int i = 0; i < 16; i++)
            {
                var entryGo = new GameObject($"Entry_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(ContentSizeFitter));
                entryGo.transform.SetParent(contentRt, false);
                var ert = entryGo.GetComponent<RectTransform>();
                ert.anchorMin = new Vector2(0f, 1f);
                ert.anchorMax = new Vector2(0f, 1f);
                ert.sizeDelta = new Vector2(400f, 36f);
                ert.pivot = new Vector2(0.5f, 0.5f);

                var txt = entryGo.GetComponent<Text>();
                txt.font = m_Font;
                txt.fontSize = 20;
                txt.color = Color.white;
                txt.alignment = TextAnchor.UpperLeft;
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                txt.text = string.Empty;

                var ecsf = entryGo.GetComponent<ContentSizeFitter>();
                ecsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                ecsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                entryGo.SetActive(false);
                pool.Add(txt);
            }

            for (int i = 0; i < 12; i++)
            {
                var t = pool[i];
                t.text = $"\n[INFO] Entry {i:D2} visible inside masked scroll viewport";
                t.color = Color.white;
                t.transform.SetAsLastSibling();
                t.gameObject.SetActive(true);
            }

            // Allow layout + ContentSizeFitter + LateUpdate to converge across frames
            yield return null;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual(Vector2.zero, vpRt.anchorMin, "AutoHideAndExpandViewport must set viewport anchorMin to (0,0).");
            Assert.AreEqual(Vector2.one, vpRt.anchorMax, "AutoHideAndExpandViewport must set viewport anchorMax to (1,1).");
            Assert.AreEqual(-17f, vpRt.sizeDelta.x, 0.5f, "Viewport width delta must account for vertical scrollbar width + spacing.");
            Assert.AreEqual(0f, vpRt.sizeDelta.y, 0.5f, "Viewport height delta must expand to full height when horizontal scrollbar is null.");
            Assert.Greater(vpRt.rect.width, 300f, "Viewport rect.width must expand instead of staying 0.");
            Assert.Greater(vpRt.rect.height, 200f, "Viewport rect.height must expand instead of staying 0.");
            Assert.Greater(contentRt.rect.height, vpRt.rect.height, "Content must overflow viewport vertically.");
            Assert.IsTrue(sb.gameObject.activeSelf, "Vertical scrollbar must stay active when content overflows.");

            float expectedSbSize = Mathf.Clamp01(vpRt.rect.height / contentRt.rect.height);
            Assert.AreEqual(expectedSbSize, sb.size, 0.03f,
                "Vertical scrollbar handle size must converge to viewportHeight / contentHeight after ContentSizeFitter resize.");

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            m_Created.Add(tex);
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            cam.targetTexture = null;
            Color32[] pixels = tex.GetPixels32();
            int insideInk = 0;
            int outsideBottomInk = 0;
            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    Color32 c = pixels[row + x];
                    bool isBrightText = c.r > 180 && c.g > 180 && c.b > 180;
                    if (!isBrightText) continue;

                    if (x >= 32 && x < width - 52 && y >= 32 && y < height - 32)
                        insideInk++;
                    else if (y < 24)
                        outsideBottomInk++;
                }
            }

            Assert.Greater(insideInk, 200,
                $"Expected visible masked text pixels inside AutoHideAndExpandViewport ScrollRect, got {insideInk}.");
            Assert.AreEqual(0, outsideBottomInk,
                "Stencil Mask on Viewport must clip overflowing content outside the viewport bottom edge.");
        }

        [UnityTest]
        public IEnumerator PlayMode_AutoHideAndExpandViewport_OracleMatrix_MatchesUnity6000()
        {
            var canvasGo = CreateScreenSpaceOverlayCanvas();

            // Unity 6000.0.71f1 measured PlayMode black-box oracle cases
            yield return VerifyOracleCase(canvasGo.transform, "A_BothFit", 400, 300, 200, 200, true, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                -3, -3, new Vector2(0, 1), true,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: Vector2.zero,
                expHAct: false, expHSD: new Vector2(0, 20), expVAct: false, expVSD: new Vector2(20, 0));

            yield return VerifyOracleCase(canvasGo.transform, "B_TallOnly", 400, 300, 200, 600, true, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                -3, -3, new Vector2(0, 1), true,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: new Vector2(-17, 0),
                expHAct: false, expHSD: new Vector2(-17, 20), expVAct: true, expVSD: new Vector2(20, 0));

            yield return VerifyOracleCase(canvasGo.transform, "C_WideOnly", 400, 300, 700, 200, true, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                -3, -3, new Vector2(0, 1), true,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: new Vector2(0, -17),
                expHAct: true, expHSD: new Vector2(0, 20), expVAct: false, expVSD: new Vector2(20, -17));

            yield return VerifyOracleCase(canvasGo.transform, "D_BothOverflow", 400, 300, 700, 600, true, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                -3, -3, new Vector2(0, 1), true,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: new Vector2(-17, -17),
                expHAct: true, expHSD: new Vector2(-17, 20), expVAct: true, expVSD: new Vector2(20, -17));

            yield return VerifyOracleCase(canvasGo.transform, "E1_VertOnly_Fit", 400, 300, 400, 200, false, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                -3, -3, new Vector2(0, 1), false,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: Vector2.zero,
                expHAct: false, expHSD: Vector2.zero, expVAct: false, expVSD: new Vector2(20, -17));

            yield return VerifyOracleCase(canvasGo.transform, "E2_VertOnly_Overflow", 400, 300, 400, 600, false, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                -3, -3, new Vector2(0, 1), false,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: new Vector2(-17, 0),
                expHAct: false, expHSD: Vector2.zero, expVAct: true, expVSD: new Vector2(20, -17));

            yield return VerifyOracleCase(canvasGo.transform, "E3_DisabledAxisOverflow", 400, 300, 700, 600, false, false,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                -3, -3, new Vector2(0, 1), true,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: new Vector2(-17, -17),
                expHAct: true, expHSD: new Vector2(-17, 20), expVAct: true, expVSD: new Vector2(20, -17));

            yield return VerifyOracleCase(canvasGo.transform, "F1_AutoHide_Fit", 400, 300, 200, 200, true, true,
                ScrollRect.ScrollbarVisibility.AutoHide, ScrollRect.ScrollbarVisibility.AutoHide,
                -3, -3, new Vector2(0, 1), true,
                expVpAMin: new Vector2(0.1f, 0.1f), expVpAMax: new Vector2(0.9f, 0.9f), expVpSD: Vector2.zero,
                expHAct: false, expHSD: new Vector2(-20, 20), expVAct: false, expVSD: new Vector2(20, -17));

            yield return VerifyOracleCase(canvasGo.transform, "F2_AutoHide_Overflow", 400, 300, 700, 600, true, true,
                ScrollRect.ScrollbarVisibility.AutoHide, ScrollRect.ScrollbarVisibility.AutoHide,
                -3, -3, new Vector2(0, 1), true,
                expVpAMin: new Vector2(0.1f, 0.1f), expVpAMax: new Vector2(0.9f, 0.9f), expVpSD: Vector2.zero,
                expHAct: true, expHSD: new Vector2(-20, 20), expVAct: true, expVSD: new Vector2(20, -17));

            yield return VerifyOracleCase(canvasGo.transform, "G_Permanent_Fit", 400, 300, 200, 200, true, true,
                ScrollRect.ScrollbarVisibility.Permanent, ScrollRect.ScrollbarVisibility.Permanent,
                -3, -3, new Vector2(0, 1), true,
                expVpAMin: new Vector2(0.1f, 0.1f), expVpAMax: new Vector2(0.9f, 0.9f), expVpSD: Vector2.zero,
                expHAct: true, expHSD: new Vector2(-20, 20), expVAct: true, expVSD: new Vector2(20, -17));

            yield return VerifyOracleCase(canvasGo.transform, "I2_PivotBR", 400, 300, 700, 600, true, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                5, 5, new Vector2(1f, 0f), true,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: new Vector2(-25, -25),
                expHAct: true, expHSD: new Vector2(-25, 20), expVAct: true, expVSD: new Vector2(20, -25));

            yield return VerifyOracleCase(canvasGo.transform, "J_Cascade2Pass", 400, 300, 390, 500, true, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                0, 0, new Vector2(0, 1), true,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: new Vector2(-20, -20),
                expHAct: true, expHSD: new Vector2(-20, 20), expVAct: true, expVSD: new Vector2(20, -20));

            yield return VerifyOracleCase(canvasGo.transform, "K_PosSpacing", 400, 300, 700, 600, true, true,
                ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport, ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport,
                10, 10, new Vector2(0, 1), true,
                expVpAMin: Vector2.zero, expVpAMax: Vector2.one, expVpSD: new Vector2(-30, -30),
                expHAct: true, expHSD: new Vector2(-30, 20), expVAct: true, expVSD: new Vector2(20, -30));
        }

        private IEnumerator VerifyOracleCase(Transform canvas, string name, float svW, float svH, float cW, float cH,
            bool horiz, bool vert,
            ScrollRect.ScrollbarVisibility hVis, ScrollRect.ScrollbarVisibility vVis,
            float hSpace, float vSpace, Vector2 vpPivot, bool includeHSb,
            Vector2 expVpAMin, Vector2 expVpAMax, Vector2 expVpSD,
            bool expHAct, Vector2 expHSD, bool expVAct, Vector2 expVSD)
        {
            var svGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
            svGo.transform.SetParent(canvas, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.anchorMin = new Vector2(0, 1); svRt.anchorMax = new Vector2(0, 1); svRt.pivot = new Vector2(0, 1);
            svRt.sizeDelta = new Vector2(svW, svH);

            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(svRt, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            bool expand = hVis == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport
                          || vVis == ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            vpRt.anchorMin = expand ? Vector2.zero : new Vector2(0.1f, 0.1f);
            vpRt.anchorMax = expand ? Vector2.zero : new Vector2(0.9f, 0.9f);
            vpRt.anchoredPosition = Vector2.zero;
            vpRt.sizeDelta = Vector2.zero;
            vpRt.pivot = vpPivot;

            var cGo = new GameObject("Content", typeof(RectTransform));
            cGo.transform.SetParent(vpRt, false);
            var cRt = cGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0, 1); cRt.anchorMax = new Vector2(0, 1); cRt.pivot = new Vector2(0, 1);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(cW, cH);

            Scrollbar hSb = null;
            RectTransform hRt = null;
            if (includeHSb)
            {
                var hGo = new GameObject("HScroll", typeof(RectTransform), typeof(Scrollbar));
                hGo.transform.SetParent(svRt, false);
                hRt = hGo.GetComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0, 0); hRt.anchorMax = new Vector2(1, 0); hRt.pivot = new Vector2(0, 0);
                hRt.sizeDelta = new Vector2(-20, 20);
                hSb = hGo.GetComponent<Scrollbar>();
            }

            var vGo = new GameObject("VScroll", typeof(RectTransform), typeof(Scrollbar));
            vGo.transform.SetParent(svRt, false);
            var vRt = vGo.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(1, 0); vRt.anchorMax = new Vector2(1, 1); vRt.pivot = new Vector2(1, 1);
            vRt.sizeDelta = new Vector2(20, -17);
            var vSb = vGo.GetComponent<Scrollbar>();

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt; sr.content = cRt; sr.horizontal = horiz; sr.vertical = vert;
            sr.horizontalScrollbar = hSb; sr.verticalScrollbar = vSb;
            sr.horizontalScrollbarVisibility = hVis; sr.verticalScrollbarVisibility = vVis;
            sr.horizontalScrollbarSpacing = hSpace; sr.verticalScrollbarSpacing = vSpace;

            yield return null;
            yield return null;

            Assert.AreEqual(expVpAMin.x, vpRt.anchorMin.x, 0.01f, $"{name}: vp.anchorMin.x");
            Assert.AreEqual(expVpAMin.y, vpRt.anchorMin.y, 0.01f, $"{name}: vp.anchorMin.y");
            Assert.AreEqual(expVpAMax.x, vpRt.anchorMax.x, 0.01f, $"{name}: vp.anchorMax.x");
            Assert.AreEqual(expVpAMax.y, vpRt.anchorMax.y, 0.01f, $"{name}: vp.anchorMax.y");
            Assert.AreEqual(expVpSD.x, vpRt.sizeDelta.x, 0.1f, $"{name}: vp.sizeDelta.x");
            Assert.AreEqual(expVpSD.y, vpRt.sizeDelta.y, 0.1f, $"{name}: vp.sizeDelta.y");
            Assert.AreEqual(expVAct, vSb.gameObject.activeSelf, $"{name}: vSb.activeSelf");
            Assert.AreEqual(expVSD.x, vRt.sizeDelta.x, 0.1f, $"{name}: vRt.sizeDelta.x");
            Assert.AreEqual(expVSD.y, vRt.sizeDelta.y, 0.1f, $"{name}: vRt.sizeDelta.y");
            if (includeHSb)
            {
                Assert.AreEqual(expHAct, hSb.gameObject.activeSelf, $"{name}: hSb.activeSelf");
                Assert.AreEqual(expHSD.x, hRt.sizeDelta.x, 0.1f, $"{name}: hRt.sizeDelta.x");
                Assert.AreEqual(expHSD.y, hRt.sizeDelta.y, 0.1f, $"{name}: hRt.sizeDelta.y");
            }

            UnityEngine.Object.DestroyImmediate(svGo);
        }

        [UnityTest]
        public IEnumerator PlayMode_AutoHideAndExpandViewport_DynamicGrowAndShrink_UpdatesViewportAndScrollbarSize()
        {
            var canvasGo = CreateScreenSpaceOverlayCanvas();
            var svGo = new GameObject("DynamicSR", typeof(RectTransform), typeof(ScrollRect));
            svGo.transform.SetParent(canvasGo.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.sizeDelta = new Vector2(400f, 300f);

            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(svRt, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.zero;
            vpRt.sizeDelta = Vector2.zero; vpRt.pivot = new Vector2(0f, 1f);

            var cGo = new GameObject("Content", typeof(RectTransform));
            cGo.transform.SetParent(vpRt, false);
            var cRt = cGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0f, 1f); cRt.sizeDelta = new Vector2(0f, 100f);

            var vGo = new GameObject("VScroll", typeof(RectTransform), typeof(Scrollbar));
            vGo.transform.SetParent(svRt, false);
            var vRt = vGo.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(1f, 0f); vRt.anchorMax = new Vector2(1f, 1f);
            vRt.pivot = new Vector2(1f, 1f); vRt.sizeDelta = new Vector2(20f, 0f);
            var vSb = vGo.GetComponent<Scrollbar>();

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt; sr.content = cRt; sr.horizontal = false; sr.vertical = true;
            sr.verticalScrollbar = vSb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            sr.verticalScrollbarSpacing = -3f;

            yield return null;
            yield return null;
            Assert.AreEqual(400f, vpRt.rect.width, 0.5f, "Small content: viewport expands to full width.");
            Assert.IsFalse(vSb.gameObject.activeSelf, "Small content: vertical scrollbar hidden.");
            Assert.AreEqual(1f, vSb.size, 0.01f);

            cRt.sizeDelta = new Vector2(0f, 600f);
            yield return null;
            yield return null;
            Assert.AreEqual(383f, vpRt.rect.width, 0.5f, "Grown content: viewport reserves vertical scrollbar + spacing.");
            Assert.IsTrue(vSb.gameObject.activeSelf, "Grown content: vertical scrollbar visible.");
            Assert.AreEqual(0.5f, vSb.size, 0.02f, "Grown content: scrollbar handle size = 300 / 600.");

            // Grow again while normalizedPosition stays at top (1.0): scrollbar size MUST still update!
            cRt.sizeDelta = new Vector2(0f, 1200f);
            yield return null;
            yield return null;
            Assert.AreEqual(0.25f, vSb.size, 0.02f, "Further content growth must update scrollbar size even when normalizedPosition is unchanged.");

            cRt.sizeDelta = new Vector2(0f, 150f);
            yield return null;
            yield return null;
            Assert.AreEqual(400f, vpRt.rect.width, 0.5f, "Shrunk content: viewport expands back to full width.");
            Assert.IsFalse(vSb.gameObject.activeSelf, "Shrunk content: vertical scrollbar hidden again.");
            Assert.AreEqual(1f, vSb.size, 0.01f);
        }

        [UnityTest]
        public IEnumerator PlayMode_AutoHideAndExpandViewport_NonChildOrNullViewport_DoesNotCorruptScrollRect()
        {
            var canvasGo = CreateScreenSpaceOverlayCanvas();
            var svGo = new GameObject("NullViewportSR", typeof(RectTransform), typeof(ScrollRect));
            svGo.transform.SetParent(canvasGo.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.anchorMin = new Vector2(0.2f, 0.2f);
            svRt.anchorMax = new Vector2(0.8f, 0.8f);
            svRt.sizeDelta = new Vector2(-10f, -10f);

            var cGo = new GameObject("Content", typeof(RectTransform));
            cGo.transform.SetParent(svRt, false);
            var cRt = cGo.GetComponent<RectTransform>();
            cRt.sizeDelta = new Vector2(200f, 800f);

            var vGo = new GameObject("VScroll", typeof(RectTransform), typeof(Scrollbar));
            vGo.transform.SetParent(svRt, false);
            var vSb = vGo.GetComponent<Scrollbar>();

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = null; // viewRect falls back to svRt (not a child of transform)
            sr.content = cRt;
            sr.verticalScrollbar = vSb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

            yield return null;
            yield return null;

            Assert.AreEqual(0.2f, svRt.anchorMin.x, 0.001f, "ScrollRect must never overwrite its own anchorMin when viewport is null.");
            Assert.AreEqual(0.8f, svRt.anchorMax.x, 0.001f, "ScrollRect must never overwrite its own anchorMax when viewport is null.");
            Assert.AreEqual(-10f, svRt.sizeDelta.x, 0.01f, "ScrollRect must never overwrite its own sizeDelta when viewport is null.");
        }

        [UnityTest]
        public IEnumerator PlayMode_ScrollRect_SteadyState_ZeroAllocations()
        {
            var canvasGo = CreateScreenSpaceOverlayCanvas();
            var svGo = new GameObject("AllocSR", typeof(RectTransform), typeof(ScrollRect));
            svGo.transform.SetParent(canvasGo.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.sizeDelta = new Vector2(400f, 300f);

            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(svRt, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.zero; vpRt.sizeDelta = Vector2.zero; vpRt.pivot = new Vector2(0, 1);

            var cGo = new GameObject("Content", typeof(RectTransform));
            cGo.transform.SetParent(vpRt, false);
            var cRt = cGo.GetComponent<RectTransform>();
            cRt.sizeDelta = new Vector2(380f, 900f);

            var vGo = new GameObject("VScroll", typeof(RectTransform), typeof(Scrollbar));
            vGo.transform.SetParent(svRt, false);
            var vRt = vGo.GetComponent<RectTransform>();
            vRt.sizeDelta = new Vector2(20f, 0f);
            var vSb = vGo.GetComponent<Scrollbar>();

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt; sr.content = cRt; sr.verticalScrollbar = vSb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

            // Warm up layout & JIT
            yield return null;
            yield return null;
            sr.SetLayoutHorizontal();
            sr.SetLayoutVertical();
            Canvas.ForceUpdateCanvases();

            GC.Collect();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++)
            {
                sr.SetLayoutHorizontal();
                sr.SetLayoutVertical();
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0L, after - before, "Steady-state ScrollRect layout must allocate 0 bytes on GC heap.");
        }

        [UnityTest]
        public IEnumerator PlayMode_ClampedInertia_HittingBoundary_PreservesScrollbarHandleSize()
        {
            var canvasGo = CreateScreenSpaceOverlayCanvas();
            var svGo = new GameObject("ClampedInertiaSR", typeof(RectTransform), typeof(ScrollRect));
            svGo.transform.SetParent(canvasGo.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.sizeDelta = new Vector2(400f, 300f);

            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(svRt, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
            vpRt.sizeDelta = new Vector2(-20f, 0f); vpRt.pivot = new Vector2(0f, 1f);

            var cGo = new GameObject("Content", typeof(RectTransform));
            cGo.transform.SetParent(vpRt, false);
            var cRt = cGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0f, 1f); cRt.sizeDelta = new Vector2(0f, 600f);

            var vGo = new GameObject("VScroll", typeof(RectTransform), typeof(Scrollbar));
            vGo.transform.SetParent(svRt, false);
            var vRt = vGo.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(1f, 0f); vRt.anchorMax = new Vector2(1f, 1f);
            vRt.pivot = new Vector2(1f, 1f); vRt.sizeDelta = new Vector2(20f, 0f);
            var vSb = vGo.GetComponent<Scrollbar>();

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt;
            sr.content = cRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.inertia = true;
            sr.verticalScrollbar = vSb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            yield return null;
            yield return null;

            // Start away from the top boundary so the clamping frame moves m_Content.anchoredPosition
            // (ensuring LateUpdate's change guard runs UpdateScrollbars on the clamping frame).
            sr.verticalNormalizedPosition = 0.95f;
            yield return null;
            Assert.Greater(cRt.anchoredPosition.y, 5f, "Content must start displaced from the top boundary before the flick.");

            // Flick hard into the top boundary while clamped so it overshoots and clamps in one frame.
            sr.velocity = new Vector2(0f, -20000f);
            yield return null;
            yield return null;
            yield return null;

            Assert.AreEqual(0f, cRt.anchoredPosition.y, 0.5f, "Clamped inertia flick must reach and clamp at the top boundary.");
            Assert.AreEqual(0.5f, vSb.size, 0.01f,
                "Clamped mode hitting a boundary with inertia must not shrink scrollbar handle size.");
        }
    }
}
