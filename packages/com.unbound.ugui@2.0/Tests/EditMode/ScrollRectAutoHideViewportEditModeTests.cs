// Clean-room Unbound UGUI ScrollRect AutoHideAndExpandViewport EditMode regression tests (MIT License)
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TMPro.EditModeTests
{
    public class ScrollRectAutoHideViewportEditModeTests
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

        [Test]
        public void EditMode_AutoHideAndExpandViewport_KeepsScrollbarsActiveAndExpandsViewport()
        {
            var canvasGo = new GameObject("EditSRCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var svGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect));
            svGo.transform.SetParent(canvasGo.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.sizeDelta = new Vector2(400f, 300f);

            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(svRt, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.zero;
            vpRt.anchoredPosition = Vector2.zero; vpRt.sizeDelta = Vector2.zero;
            vpRt.pivot = new Vector2(0f, 1f);

            var cGo = new GameObject("Content", typeof(RectTransform));
            cGo.transform.SetParent(vpRt, false);
            var cRt = cGo.GetComponent<RectTransform>();
            cRt.sizeDelta = new Vector2(200f, 150f); // smaller than viewport

            var vGo = new GameObject("VScroll", typeof(RectTransform), typeof(Scrollbar));
            vGo.transform.SetParent(svRt, false);
            var vRt = vGo.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(1f, 0f); vRt.anchorMax = new Vector2(1f, 1f);
            vRt.pivot = new Vector2(1f, 1f); vRt.sizeDelta = new Vector2(20f, -17f);
            var vSb = vGo.GetComponent<Scrollbar>();

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt;
            sr.content = cRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.verticalScrollbar = vSb;
            sr.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            sr.horizontalScrollbarSpacing = -3f;
            sr.verticalScrollbarSpacing = -3f;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(svRt);

            Assert.AreEqual(Vector2.zero, vpRt.anchorMin);
            Assert.AreEqual(Vector2.one, vpRt.anchorMax);
            Assert.AreEqual(-17f, vpRt.sizeDelta.x, 0.1f, "EditMode treats vertical scrollbar as needed so viewport reserves width.");
            Assert.AreEqual(0f, vpRt.sizeDelta.y, 0.1f);
            Assert.AreEqual(383f, vpRt.rect.width, 0.5f);
            Assert.AreEqual(300f, vpRt.rect.height, 0.5f);
            Assert.IsTrue(vSb.gameObject.activeSelf, "EditMode must keep AutoHideAndExpandViewport scrollbars active.");
        }

        [Test]
        public void EditMode_AutoHideAndPermanent_DoNotModifyViewportAnchors()
        {
            var canvasGo = new GameObject("EditSRControlCanvas", typeof(RectTransform), typeof(Canvas));
            m_Created.Add(canvasGo);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var svGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect));
            svGo.transform.SetParent(canvasGo.transform, false);
            var svRt = svGo.GetComponent<RectTransform>();
            svRt.sizeDelta = new Vector2(400f, 300f);

            var vpGo = new GameObject("Viewport", typeof(RectTransform));
            vpGo.transform.SetParent(svRt, false);
            var vpRt = vpGo.GetComponent<RectTransform>();
            vpRt.anchorMin = new Vector2(0.1f, 0.1f);
            vpRt.anchorMax = new Vector2(0.9f, 0.9f);
            vpRt.sizeDelta = Vector2.zero;

            var cGo = new GameObject("Content", typeof(RectTransform));
            cGo.transform.SetParent(vpRt, false);
            var cRt = cGo.GetComponent<RectTransform>();
            cRt.sizeDelta = new Vector2(200f, 600f);

            var vGo = new GameObject("VScroll", typeof(RectTransform), typeof(Scrollbar));
            vGo.transform.SetParent(svRt, false);
            var vSb = vGo.GetComponent<Scrollbar>();

            var sr = svGo.GetComponent<ScrollRect>();
            sr.viewport = vpRt;
            sr.content = cRt;
            sr.verticalScrollbar = vSb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(svRt);

            Assert.AreEqual(0.1f, vpRt.anchorMin.x, 0.001f);
            Assert.AreEqual(0.9f, vpRt.anchorMax.x, 0.001f);
            Assert.AreEqual(320f, vpRt.rect.width, 0.5f);

            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(svRt);

            Assert.AreEqual(0.1f, vpRt.anchorMin.x, 0.001f);
            Assert.AreEqual(0.9f, vpRt.anchorMax.x, 0.001f);
            Assert.AreEqual(320f, vpRt.rect.width, 0.5f);
            Assert.IsTrue(vSb.gameObject.activeSelf);
        }
    }
}
