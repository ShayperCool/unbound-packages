// Clean-room Unbound UGUI GraphicRaycaster (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

namespace UnityEngine.UI
{
    [RequireComponent(typeof(Canvas))]
    public partial class GraphicRaycaster : BaseRaycaster
    {
        protected const int kNoEventMaskSet = -1;

        public enum BlockingObjects
        {
            None = 0,
            TwoD = 1,
            ThreeD = 2,
            All = 3
        }

        [FormerlySerializedAs("ignoreReversedGraphics")]
        [SerializeField]
        private bool m_IgnoreReversedGraphics = true;

        [FormerlySerializedAs("blockingObjects")]
        [SerializeField]
        private BlockingObjects m_BlockingObjects = BlockingObjects.None;

        [SerializeField]
        protected LayerMask m_BlockingMask = kNoEventMaskSet;

        private Canvas m_Canvas;
        [NonSerialized] private readonly List<Graphic> m_RaycastResults = new List<Graphic>(16);
        [NonSerialized] private static readonly List<Graphic> s_SortedGraphics = new List<Graphic>(16);
        private static readonly Comparison<Graphic> s_DepthComparer = CompareGraphicDepth;

        protected GraphicRaycaster() { }

        public bool ignoreReversedGraphics
        {
            get => m_IgnoreReversedGraphics;
            set => m_IgnoreReversedGraphics = value;
        }

        public BlockingObjects blockingObjects
        {
            get => m_BlockingObjects;
            set => m_BlockingObjects = value;
        }

        public LayerMask blockingMask
        {
            get => m_BlockingMask;
            set => m_BlockingMask = value;
        }

        private Canvas canvas
        {
            get
            {
                if (m_Canvas != null)
                    return m_Canvas;
                m_Canvas = GetComponent<Canvas>();
                return m_Canvas;
            }
        }

        public override int sortOrderPriority
        {
            get
            {
                if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    return canvas.sortingOrder;
                return base.sortOrderPriority;
            }
        }

        public override int renderOrderPriority
        {
            get
            {
                if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    return canvas.rootCanvas.renderOrder;
                return base.renderOrderPriority;
            }
        }

        public override Camera eventCamera
        {
            get
            {
                var myCanvas = canvas;
                if (myCanvas == null || myCanvas.renderMode == RenderMode.ScreenSpaceOverlay ||
                    (myCanvas.renderMode == RenderMode.ScreenSpaceCamera && myCanvas.worldCamera == null))
                    return null;
                return myCanvas.worldCamera != null ? myCanvas.worldCamera : Camera.main;
            }
        }

        private static int CompareGraphicDepth(Graphic g1, Graphic g2)
        {
            return g2.depth.CompareTo(g1.depth);
        }

        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
        {
            var myCanvas = canvas;
            if (myCanvas == null)
                return;

            var canvasGraphics = GraphicRegistry.GetRaycastableGraphicsForCanvas(myCanvas);
            if (canvasGraphics == null || canvasGraphics.Count == 0)
                return;

            Camera currentEventCamera = eventCamera;
            Vector2 pointerPos = eventData.position;
            Vector2 displayPos;
            int displayIndex = myCanvas.targetDisplay;

            if (myCanvas.renderMode == RenderMode.ScreenSpaceOverlay || currentEventCamera == null)
            {
                displayPos = pointerPos;
                float w = myCanvas.renderingDisplaySize.x;
                float h = myCanvas.renderingDisplaySize.y;
                if (w > 0f && h > 0f)
                {
                    if (displayPos.x < 0f || displayPos.x > w || displayPos.y < 0f || displayPos.y > h)
                        return;
                }
            }
            else
            {
                displayPos = pointerPos;
                Vector3 vp = currentEventCamera.ScreenToViewportPoint(displayPos);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f)
                    return;
            }

            float hitDistance = float.MaxValue;
            Ray ray = new Ray();

            if (currentEventCamera != null)
            {
                ray = currentEventCamera.ScreenPointToRay(displayPos);
            }

            if (myCanvas.renderMode != RenderMode.ScreenSpaceOverlay && m_BlockingObjects != BlockingObjects.None && currentEventCamera != null)
            {
                float distanceToClipPlane = 100.0f;
                float dist = currentEventCamera.farClipPlane - currentEventCamera.nearClipPlane;
                if (dist > 0f)
                    distanceToClipPlane = dist;

#if PACKAGE_PHYSICS
                if (m_BlockingObjects == BlockingObjects.ThreeD || m_BlockingObjects == BlockingObjects.All)
                {
                    if (Physics.Raycast(ray, out RaycastHit hit, distanceToClipPlane, m_BlockingMask))
                        hitDistance = hit.distance;
                }
#endif
#if PACKAGE_PHYSICS2D
                if (m_BlockingObjects == BlockingObjects.TwoD || m_BlockingObjects == BlockingObjects.All)
                {
                    float rayDist = distanceToClipPlane;
                    var hit2D = Physics2D.GetRayIntersection(ray, rayDist, m_BlockingMask);
                    if (hit2D.collider != null)
                        hitDistance = Mathf.Min(hitDistance, hit2D.fraction * rayDist);
                }
#endif
            }

            m_RaycastResults.Clear();
            Raycast(myCanvas, currentEventCamera, displayPos, canvasGraphics, m_RaycastResults);

            int totalCount = m_RaycastResults.Count;
            for (int index = 0; index < totalCount; index++)
            {
                Graphic graphic = m_RaycastResults[index];
                GameObject go = graphic.gameObject;
                bool appendGraphic = true;

                if (m_IgnoreReversedGraphics)
                {
                    if (currentEventCamera == null)
                    {
                        var dir = go.transform.rotation * Vector3.forward;
                        appendGraphic = Vector3.Dot(Vector3.forward, dir) > 0f;
                    }
                    else
                    {
                        var cameraForward = currentEventCamera.transform.rotation * Vector3.forward * currentEventCamera.nearClipPlane;
                        appendGraphic = Vector3.Dot(go.transform.position - currentEventCamera.transform.position - cameraForward, go.transform.forward) >= 0f;
                    }
                }

                if (!appendGraphic)
                    continue;

                float distance = 0f;
                Transform trans = go.transform;
                Vector3 transForward = trans.forward;

                if (currentEventCamera == null || myCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    distance = 0f;
                }
                else
                {
                    distance = Vector3.Dot(transForward, trans.position - ray.origin) / Vector3.Dot(transForward, ray.direction);
                    if (distance < 0f)
                        continue;
                }

                if (distance >= hitDistance)
                    continue;

                var castResult = new RaycastResult
                {
                    gameObject = go,
                    module = this,
                    distance = distance,
                    screenPosition = displayPos,
                    displayIndex = displayIndex,
                    index = resultAppendList.Count,
                    depth = graphic.depth,
                    sortingLayer = myCanvas.sortingLayerID,
                    sortingOrder = myCanvas.sortingOrder,
                    worldPosition = currentEventCamera != null ? ray.origin + ray.direction * distance : Vector3.zero,
                    worldNormal = -transForward
                };
                resultAppendList.Add(castResult);
            }
        }

        private static void Raycast(Canvas canvas, Camera eventCamera, Vector2 pointerPosition, IList<Graphic> foundGraphics, List<Graphic> results)
        {
            int totalCount = foundGraphics.Count;
            s_SortedGraphics.Clear();
            for (int i = 0; i < totalCount; i++)
            {
                Graphic graphic = foundGraphics[i];
                if (graphic == null || !graphic.raycastTarget)
                    continue;
                CanvasRenderer cr = graphic.canvasRenderer;
                if (cr == null || cr.cull || cr.absoluteDepth == -1)
                    continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform, pointerPosition, eventCamera, graphic.raycastPadding))
                    continue;
                if (eventCamera != null && eventCamera.WorldToScreenPoint(graphic.rectTransform.position).z > eventCamera.farClipPlane)
                    continue;
                if (graphic.Raycast(pointerPosition, eventCamera))
                    s_SortedGraphics.Add(graphic);
            }

            s_SortedGraphics.Sort(s_DepthComparer);
            int sortedCount = s_SortedGraphics.Count;
            for (int i = 0; i < sortedCount; i++)
                results.Add(s_SortedGraphics[i]);
            s_SortedGraphics.Clear();
        }
    }
}
