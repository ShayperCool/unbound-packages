// Clean-room Unbound UGUI RectMask2D (MIT License)
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI.Collections;

namespace UnityEngine.UI
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public partial class RectMask2D : UIBehaviour, IClipper, ICanvasRaycastFilter
    {
        [NonSerialized] private readonly IndexedSet<MaskableGraphic> m_MaskableTargets = new IndexedSet<MaskableGraphic>();
        [NonSerialized] private readonly IndexedSet<IClippable> m_ClipTargets = new IndexedSet<IClippable>();
        [NonSerialized] private bool m_ShouldRecalculateClipRects;
        [NonSerialized] private readonly List<RectMask2D> m_Clippers = new List<RectMask2D>();
        [NonSerialized] private Rect m_LastClipRectCanvasSpace;
        [NonSerialized] private bool m_ForceClip;

        [SerializeField] private Vector4 m_Padding = Vector4.zero;
        [SerializeField] private Vector2Int m_Softness = Vector2Int.zero;

        [NonSerialized] private Canvas m_Canvas;
        [NonSerialized] private RectTransform m_RectTransform;
        private readonly Vector3[] m_Corners = new Vector3[4];

        protected RectMask2D() { }

        public Vector4 padding
        {
            get => m_Padding;
            set
            {
                m_Padding = value;
                MaskUtilities.Notify2DMaskStateChanged(this);
            }
        }

        public Vector2Int softness
        {
            get => m_Softness;
            set
            {
                m_Softness.x = Mathf.Max(0, value.x);
                m_Softness.y = Mathf.Max(0, value.y);
                MaskUtilities.Notify2DMaskStateChanged(this);
            }
        }

        internal Canvas Canvas
        {
            get
            {
                if (m_Canvas == null)
                {
                    var list = UguiListPool<Canvas>.Get();
                    gameObject.GetComponentsInParent(false, list);
                    m_Canvas = list.Count > 0 ? list[list.Count - 1] : null;
                    UguiListPool<Canvas>.Release(list);
                }
                return m_Canvas;
            }
        }

        public Rect canvasRect
        {
            get
            {
                if (Canvas == null)
                    return rectTransform.rect;
                rectTransform.GetWorldCorners(m_Corners);
                Matrix4x4 mat = Canvas.rootCanvas.transform.worldToLocalMatrix;
                for (int i = 0; i < 4; ++i)
                    m_Corners[i] = mat.MultiplyPoint(m_Corners[i]);
                Vector2 min = m_Corners[0];
                Vector2 max = m_Corners[0];
                for (int i = 1; i < 4; ++i)
                {
                    if (m_Corners[i].x < min.x) min.x = m_Corners[i].x;
                    if (m_Corners[i].y < min.y) min.y = m_Corners[i].y;
                    if (m_Corners[i].x > max.x) max.x = m_Corners[i].x;
                    if (m_Corners[i].y > max.y) max.y = m_Corners[i].y;
                }
                return new Rect(min.x, min.y, max.x - min.x, max.y - min.y);
            }
        }

        public RectTransform rectTransform => m_RectTransform ?? (m_RectTransform = GetComponent<RectTransform>());

        protected override void OnEnable()
        {
            base.OnEnable();
            m_ShouldRecalculateClipRects = true;
            ClipperRegistry.Register(this);
            MaskUtilities.Notify2DMaskStateChanged(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            m_ClipTargets.Clear();
            m_MaskableTargets.Clear();
            m_Clippers.Clear();
            ClipperRegistry.Unregister(this);
            MaskUtilities.Notify2DMaskStateChanged(this);
        }

        protected override void OnDestroy()
        {
            ClipperRegistry.Unregister(this);
            base.OnDestroy();
        }

        public virtual bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
        {
            if (!isActiveAndEnabled) return true;
            return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, sp, eventCamera, m_Padding);
        }

        public virtual void PerformClipping()
        {
            if (ReferenceEquals(Canvas, null))
                return;

            if (m_ShouldRecalculateClipRects)
            {
                MaskUtilities.GetRectMasksForClip(this, m_Clippers);
                m_ShouldRecalculateClipRects = false;
            }

            Rect clipRect = Clipping.FindCullAndClipWorldRect(m_Clippers, out bool validRect);

            if (clipRect != m_LastClipRectCanvasSpace || m_ForceClip)
            {
                for (int i = 0; i < m_ClipTargets.Count; i++)
                    m_ClipTargets[i].SetClipRect(clipRect, validRect);
                for (int i = 0; i < m_MaskableTargets.Count; i++)
                    m_MaskableTargets[i].SetClipRect(clipRect, validRect);
                m_LastClipRectCanvasSpace = clipRect;
                m_ForceClip = false;
            }

            for (int i = 0; i < m_ClipTargets.Count; i++)
            {
                var target = m_ClipTargets[i];
                target.SetClipSoftness(m_Softness);
                target.Cull(clipRect, validRect);
            }
            for (int i = 0; i < m_MaskableTargets.Count; i++)
            {
                var target = m_MaskableTargets[i];
                target.SetClipSoftness(m_Softness);
                target.Cull(clipRect, validRect);
            }
        }

        public virtual void UpdateClipSoftness()
        {
            if (ReferenceEquals(Canvas, null))
                return;
            for (int i = 0; i < m_ClipTargets.Count; i++)
                m_ClipTargets[i].SetClipSoftness(m_Softness);
            for (int i = 0; i < m_MaskableTargets.Count; i++)
                m_MaskableTargets[i].SetClipSoftness(m_Softness);
        }

        public void AddClippable(IClippable clippable)
        {
            if (clippable == null) return;
            m_ShouldRecalculateClipRects = true;
            if (clippable is MaskableGraphic mg)
                m_MaskableTargets.AddUnique(mg);
            else
                m_ClipTargets.AddUnique(clippable);
            m_ForceClip = true;
        }

        public void RemoveClippable(IClippable clippable)
        {
            if (clippable == null) return;
            m_ShouldRecalculateClipRects = true;
            clippable.SetClipRect(new Rect(), false);
            if (clippable is MaskableGraphic mg)
                m_MaskableTargets.Remove(mg);
            else
                m_ClipTargets.Remove(clippable);
            m_ForceClip = true;
        }

        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged();
            m_Canvas = null;
            m_ShouldRecalculateClipRects = true;
        }

        protected override void OnCanvasHierarchyChanged()
        {
            m_Canvas = null;
            base.OnCanvasHierarchyChanged();
            m_ShouldRecalculateClipRects = true;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            m_Softness.x = Mathf.Max(0, m_Softness.x);
            m_Softness.y = Mathf.Max(0, m_Softness.y);
            m_ShouldRecalculateClipRects = true;
            MaskUtilities.Notify2DMaskStateChanged(this);
        }
    }
}
