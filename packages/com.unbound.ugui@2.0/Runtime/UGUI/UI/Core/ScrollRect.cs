// Clean-room Unbound UGUI ScrollRect implementation (MIT License)
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public partial class ScrollRect : UIBehaviour,
        IInitializePotentialDragHandler, IBeginDragHandler, IEndDragHandler, IDragHandler,
        IScrollHandler, ICanvasElement, ILayoutElement, ILayoutGroup
    {
        public enum MovementType
        {
            Unrestricted = 0,
            Elastic = 1,
            Clamped = 2
        }

        public enum ScrollbarVisibility
        {
            Permanent = 0,
            AutoHide = 1,
            AutoHideAndExpandViewport = 2
        }

        [Serializable]
        public partial class ScrollRectEvent : UnityEvent<Vector2> { }

        [SerializeField] private RectTransform m_Content;
        [SerializeField] private bool m_Horizontal = true;
        [SerializeField] private bool m_Vertical = true;
        [SerializeField] private MovementType m_MovementType = MovementType.Elastic;
        [SerializeField] private float m_Elasticity = 0.1f;
        [SerializeField] private bool m_Inertia = true;
        [SerializeField] private float m_DecelerationRate = 0.135f;
        [SerializeField] private float m_ScrollSensitivity = 1.0f;
        [SerializeField] private RectTransform m_Viewport;
        [SerializeField] private Scrollbar m_HorizontalScrollbar;
        [SerializeField] private Scrollbar m_VerticalScrollbar;
        [SerializeField] private ScrollbarVisibility m_HorizontalScrollbarVisibility;
        [SerializeField] private ScrollbarVisibility m_VerticalScrollbarVisibility;
        [SerializeField] private float m_HorizontalScrollbarSpacing;
        [SerializeField] private float m_VerticalScrollbarSpacing;
        [SerializeField] private ScrollRectEvent m_OnValueChanged = new ScrollRectEvent();

        private RectTransform m_Rect;
        private RectTransform m_ViewRect;
        private RectTransform m_HorizontalScrollbarRect;
        private RectTransform m_VerticalScrollbarRect;
        private bool m_HSliderExpand;
        private bool m_VSliderExpand;
        private float m_HSliderHeight;
        private float m_VSliderWidth;
        private bool m_HasRebuiltLayout;
        private Vector2 m_Velocity;
        private bool m_Dragging;
        private Vector2 m_DragStartCursor;
        protected Vector2 m_ContentStartPosition = Vector2.zero;
        protected Bounds m_ContentBounds;
        private Bounds m_ViewBounds;
        private Vector2 m_PrevPosition = Vector2.zero;
        private Bounds m_PrevContentBounds;
        private Bounds m_PrevViewBounds;
        private Vector2 m_PrevNormalizedPos = Vector2.zero;
        private bool m_PrevHScrollingNeeded;
        private bool m_PrevVScrollingNeeded;
        private readonly Vector3[] m_WorldCorners = new Vector3[4];
        private DrivenRectTransformTracker m_Tracker;

        protected ScrollRect() { }

        public RectTransform content
        {
            get => m_Content;
            set
            {
                if (m_Content == value) return;
                m_Content = value;
                SetDirtyCaching();
            }
        }
        public bool horizontal { get => m_Horizontal; set => m_Horizontal = value; }
        public bool vertical { get => m_Vertical; set => m_Vertical = value; }
        public MovementType movementType { get => m_MovementType; set => m_MovementType = value; }
        public float elasticity { get => m_Elasticity; set => m_Elasticity = value; }
        public bool inertia { get => m_Inertia; set => m_Inertia = value; }
        public float decelerationRate { get => m_DecelerationRate; set => m_DecelerationRate = value; }
        public float scrollSensitivity { get => m_ScrollSensitivity; set => m_ScrollSensitivity = value; }

        public RectTransform viewport
        {
            get => m_Viewport;
            set
            {
                m_Viewport = value;
                m_ViewRect = null;
                SetDirtyCaching();
            }
        }

        public Scrollbar horizontalScrollbar
        {
            get => m_HorizontalScrollbar;
            set
            {
                if (m_HorizontalScrollbar != null)
                    m_HorizontalScrollbar.onValueChanged.RemoveListener(SetHorizontalNormalizedPosition);
                m_HorizontalScrollbar = value;
                if (m_HorizontalScrollbar != null)
                    m_HorizontalScrollbar.onValueChanged.AddListener(SetHorizontalNormalizedPosition);
                SetDirtyCaching();
            }
        }

        public Scrollbar verticalScrollbar
        {
            get => m_VerticalScrollbar;
            set
            {
                if (m_VerticalScrollbar != null)
                    m_VerticalScrollbar.onValueChanged.RemoveListener(SetVerticalNormalizedPosition);
                m_VerticalScrollbar = value;
                if (m_VerticalScrollbar != null)
                    m_VerticalScrollbar.onValueChanged.AddListener(SetVerticalNormalizedPosition);
                SetDirtyCaching();
            }
        }

        public ScrollbarVisibility horizontalScrollbarVisibility
        {
            get => m_HorizontalScrollbarVisibility;
            set { m_HorizontalScrollbarVisibility = value; SetDirtyCaching(); }
        }

        public ScrollbarVisibility verticalScrollbarVisibility
        {
            get => m_VerticalScrollbarVisibility;
            set { m_VerticalScrollbarVisibility = value; SetDirtyCaching(); }
        }

        public float horizontalScrollbarSpacing
        {
            get => m_HorizontalScrollbarSpacing;
            set { m_HorizontalScrollbarSpacing = value; SetDirty(); }
        }

        public float verticalScrollbarSpacing
        {
            get => m_VerticalScrollbarSpacing;
            set { m_VerticalScrollbarSpacing = value; SetDirty(); }
        }

        public ScrollRectEvent onValueChanged
        {
            get => m_OnValueChanged;
            set => m_OnValueChanged = value;
        }

        protected RectTransform viewRect
        {
            get
            {
                if (m_ViewRect == null)
                    m_ViewRect = m_Viewport;
                if (m_ViewRect == null)
                    m_ViewRect = (RectTransform)transform;
                return m_ViewRect;
            }
        }

        private RectTransform rectTransform => m_Rect ?? (m_Rect = GetComponent<RectTransform>());

        public Vector2 velocity
        {
            get => m_Velocity;
            set => m_Velocity = value;
        }

        public Vector2 normalizedPosition
        {
            get => new Vector2(horizontalNormalizedPosition, verticalNormalizedPosition);
            set
            {
                SetNormalizedPosition(value.x, 0);
                SetNormalizedPosition(value.y, 1);
            }
        }

        private bool hScrollingNeeded => Application.isPlaying ? m_ContentBounds.size.x > m_ViewBounds.size.x + 0.01f : true;
        private bool vScrollingNeeded => Application.isPlaying ? m_ContentBounds.size.y > m_ViewBounds.size.y + 0.01f : true;

        private float GetNormalizedPositionNoUpdate(int axis)
        {
            float hidden = m_ContentBounds.size[axis] - m_ViewBounds.size[axis];
            if (hidden <= 0.01f)
                return m_ViewBounds.min[axis] > m_ContentBounds.min[axis] ? 1f : 0f;
            return (m_ViewBounds.min[axis] - m_ContentBounds.min[axis]) / hidden;
        }

        public float horizontalNormalizedPosition
        {
            get
            {
                UpdateBounds();
                return GetNormalizedPositionNoUpdate(0);
            }
            set => SetNormalizedPosition(value, 0);
        }

        public float verticalNormalizedPosition
        {
            get
            {
                UpdateBounds();
                return GetNormalizedPositionNoUpdate(1);
            }
            set => SetNormalizedPosition(value, 1);
        }

        private void SetHorizontalNormalizedPosition(float value) => SetNormalizedPosition(value, 0);
        private void SetVerticalNormalizedPosition(float value) => SetNormalizedPosition(value, 1);

        protected virtual void SetNormalizedPosition(float value, int axis)
        {
            if (m_Content == null) return;
            EnsureLayoutHasRun();
            UpdateBounds();

            float hiddenLength = m_ContentBounds.size[axis] - m_ViewBounds.size[axis];
            float desiredMin = m_ViewBounds.min[axis] - value * hiddenLength;
            float delta = desiredMin - m_ContentBounds.min[axis];

            if (Mathf.Abs(delta) > 0.0001f)
            {
                Vector3 localPos = m_Content.localPosition;
                localPos[axis] += delta;
                m_Content.localPosition = localPos;
                m_Velocity[axis] = 0f;
                UpdateBounds();
            }
        }

        public virtual void Rebuild(CanvasUpdate executing)
        {
            if (executing == CanvasUpdate.Prelayout)
                UpdateCachedData();

            if (executing == CanvasUpdate.PostLayout)
            {
                UpdateBounds();
                UpdateScrollbars(Vector2.zero);
                UpdatePrevData();
                m_HasRebuiltLayout = true;
            }
        }

        private void UpdateCachedData()
        {
            Transform tr = transform;
            m_HorizontalScrollbarRect = m_HorizontalScrollbar != null ? m_HorizontalScrollbar.transform as RectTransform : null;
            m_VerticalScrollbarRect = m_VerticalScrollbar != null ? m_VerticalScrollbar.transform as RectTransform : null;

            bool viewIsChild = viewRect.parent == tr;
            bool hScrollbarIsChild = m_HorizontalScrollbarRect == null || m_HorizontalScrollbarRect.parent == tr;
            bool vScrollbarIsChild = m_VerticalScrollbarRect == null || m_VerticalScrollbarRect.parent == tr;
            bool allAreChildren = viewIsChild && hScrollbarIsChild && vScrollbarIsChild;

            m_HSliderExpand = allAreChildren && m_HorizontalScrollbarRect != null && m_HorizontalScrollbarVisibility == ScrollbarVisibility.AutoHideAndExpandViewport;
            m_VSliderExpand = allAreChildren && m_VerticalScrollbarRect != null && m_VerticalScrollbarVisibility == ScrollbarVisibility.AutoHideAndExpandViewport;
            m_HSliderHeight = m_HorizontalScrollbarRect != null ? m_HorizontalScrollbarRect.rect.height : 0f;
            m_VSliderWidth = m_VerticalScrollbarRect != null ? m_VerticalScrollbarRect.rect.width : 0f;
        }

        private void EnsureLayoutHasRun()
        {
            if (!m_HasRebuiltLayout && !CanvasUpdateRegistry.IsRebuildingLayout())
                Canvas.ForceUpdateCanvases();
        }

        public virtual void LayoutComplete() { }
        public virtual void GraphicUpdateComplete() { }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (m_HorizontalScrollbar != null)
                m_HorizontalScrollbar.onValueChanged.AddListener(SetHorizontalNormalizedPosition);
            if (m_VerticalScrollbar != null)
                m_VerticalScrollbar.onValueChanged.AddListener(SetVerticalNormalizedPosition);
            CanvasUpdateRegistry.RegisterCanvasElementForLayoutRebuild(this);
            SetDirty();
        }

        protected override void OnDisable()
        {
            CanvasUpdateRegistry.UnRegisterCanvasElementForRebuild(this);
            if (m_HorizontalScrollbar != null)
                m_HorizontalScrollbar.onValueChanged.RemoveListener(SetHorizontalNormalizedPosition);
            if (m_VerticalScrollbar != null)
                m_VerticalScrollbar.onValueChanged.RemoveListener(SetVerticalNormalizedPosition);
            m_HasRebuiltLayout = false;
            m_HorizontalScrollbarRect = null;
            m_VerticalScrollbarRect = null;
            m_HSliderExpand = false;
            m_VSliderExpand = false;
            m_PrevHScrollingNeeded = false;
            m_PrevVScrollingNeeded = false;
            m_Tracker.Clear();
            m_Velocity = Vector2.zero;
            m_Dragging = false;
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
            base.OnDisable();
        }

        public override bool IsActive() => base.IsActive() && m_Content != null;

        public virtual void StopMovement()
        {
            m_Velocity = Vector2.zero;
        }

        public virtual void OnScroll(PointerEventData data)
        {
            if (!IsActive() || data == null) return;
            UpdateBounds();

            Vector2 delta = data.scrollDelta;
            delta.y *= -1f;
            if (m_Vertical && !m_Horizontal)
            {
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    delta.y = delta.x;
                delta.x = 0f;
            }
            else if (m_Horizontal && !m_Vertical)
            {
                if (Mathf.Abs(delta.y) > Mathf.Abs(delta.x))
                    delta.x = delta.y;
                delta.y = 0f;
            }

            Vector2 pos = m_Content.anchoredPosition + delta * m_ScrollSensitivity;
            if (m_MovementType == MovementType.Clamped)
                pos += CalculateOffset(pos - m_Content.anchoredPosition);
            SetContentAnchoredPosition(pos);
            UpdateBounds();
        }

        public virtual void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (eventData != null && eventData.button == PointerEventData.InputButton.Left)
                m_Velocity = Vector2.zero;
        }

        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left || !IsActive())
                return;
            UpdateBounds();
            m_DragStartCursor = Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewRect, eventData.position, eventData.pressEventCamera, out m_DragStartCursor);
            m_ContentStartPosition = m_Content.anchoredPosition;
            m_Dragging = true;
        }

        public virtual void OnEndDrag(PointerEventData eventData)
        {
            if (eventData != null && eventData.button == PointerEventData.InputButton.Left)
                m_Dragging = false;
        }

        public virtual void OnDrag(PointerEventData eventData)
        {
            if (!m_Dragging || eventData == null || eventData.button != PointerEventData.InputButton.Left || !IsActive())
                return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewRect, eventData.position, eventData.pressEventCamera, out Vector2 localCursor))
                return;

            UpdateBounds();
            Vector2 pointerDelta = localCursor - m_DragStartCursor;
            Vector2 desiredPos = m_ContentStartPosition + pointerDelta;
            Vector2 offset = CalculateOffset(desiredPos - m_Content.anchoredPosition);
            desiredPos += offset;

            if (m_MovementType == MovementType.Elastic)
            {
                if (offset.x != 0f) desiredPos.x -= ElasticRubberBand(offset.x, m_ViewBounds.size.x);
                if (offset.y != 0f) desiredPos.y -= ElasticRubberBand(offset.y, m_ViewBounds.size.y);
            }
            SetContentAnchoredPosition(desiredPos);
        }

        protected virtual void SetContentAnchoredPosition(Vector2 position)
        {
            if (m_Content == null) return;
            if (!m_Horizontal) position.x = m_Content.anchoredPosition.x;
            if (!m_Vertical) position.y = m_Content.anchoredPosition.y;
            if (position != m_Content.anchoredPosition)
            {
                m_Content.anchoredPosition = position;
                UpdateBounds();
            }
        }

        protected virtual void LateUpdate()
        {
            if (m_Content == null) return;

            EnsureLayoutHasRun();
            UpdateBounds();

            float dt = Time.unscaledDeltaTime;
            Vector2 offset = CalculateOffset(Vector2.zero);
            if (dt > 0f)
            {
                if (!m_Dragging && (offset != Vector2.zero || m_Velocity != Vector2.zero))
                {
                    Vector2 pos = m_Content.anchoredPosition;
                    for (int axis = 0; axis < 2; axis++)
                    {
                        if (m_MovementType == MovementType.Elastic && Mathf.Abs(offset[axis]) > 0.001f)
                        {
                            float speed = m_Velocity[axis];
                            pos[axis] = Mathf.SmoothDamp(pos[axis], pos[axis] + offset[axis], ref speed, m_Elasticity, Mathf.Infinity, dt);
                            if (Mathf.Abs(speed) < 1f) speed = 0f;
                            m_Velocity[axis] = speed;
                        }
                        else if (m_Inertia)
                        {
                            m_Velocity[axis] *= Mathf.Pow(m_DecelerationRate, dt);
                            if (Mathf.Abs(m_Velocity[axis]) < 1f) m_Velocity[axis] = 0f;
                            pos[axis] += m_Velocity[axis] * dt;
                        }
                        else
                        {
                            m_Velocity[axis] = 0f;
                        }
                    }

                    if (m_MovementType == MovementType.Clamped)
                    {
                        Vector2 clampOffset = CalculateOffset(pos - m_Content.anchoredPosition);
                        pos += clampOffset;
                        offset = Vector2.zero;
                    }

                    SetContentAnchoredPosition(pos);
                }

                if (m_Dragging && m_Inertia)
                {
                    Vector3 newVelocity = (m_Content.anchoredPosition - m_PrevPosition) / dt;
                    m_Velocity = Vector3.Lerp(m_Velocity, newVelocity, dt * 10f);
                }
            }

            if (m_ViewBounds != m_PrevViewBounds || m_ContentBounds != m_PrevContentBounds || m_Content.anchoredPosition != m_PrevPosition)
            {
                UpdateScrollbars(offset);
                Vector2 curNorm = new Vector2(GetNormalizedPositionNoUpdate(0), GetNormalizedPositionNoUpdate(1));
                bool normChanged = curNorm != m_PrevNormalizedPos;
                UpdatePrevData();
                if (normChanged)
                    m_OnValueChanged?.Invoke(curNorm);
            }

            UpdateScrollbarVisibility();
            if ((m_HSliderExpand && hScrollingNeeded != m_PrevHScrollingNeeded) ||
                (m_VSliderExpand && vScrollingNeeded != m_PrevVScrollingNeeded))
            {
                SetDirty();
            }
        }

        protected void UpdateBounds()
        {
            if (viewRect == null) return;
            m_ViewBounds = new Bounds(viewRect.rect.center, viewRect.rect.size);
            if (m_Content == null)
            {
                m_ContentBounds = new Bounds();
                return;
            }

            m_Content.GetWorldCorners(m_WorldCorners);
            Matrix4x4 toViewLocal = viewRect.worldToLocalMatrix;
            Vector3 vMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 vMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                Vector3 pt = toViewLocal.MultiplyPoint3x4(m_WorldCorners[i]);
                vMin = Vector3.Min(pt, vMin);
                vMax = Vector3.Max(pt, vMax);
            }
            var bounds = new Bounds(vMin, Vector3.zero);
            bounds.Encapsulate(vMax);

            Vector3 size = bounds.size;
            Vector3 center = bounds.center;
            Vector2 pivot = m_Content.pivot;
            Vector3 excess = m_ViewBounds.size - size;
            if (excess.x > 0f)
            {
                center.x -= excess.x * (pivot.x - 0.5f);
                size.x = m_ViewBounds.size.x;
            }
            if (excess.y > 0f)
            {
                center.y -= excess.y * (pivot.y - 0.5f);
                size.y = m_ViewBounds.size.y;
            }
            bounds.size = size;
            bounds.center = center;
            m_ContentBounds = bounds;
        }

        private Vector2 CalculateOffset(Vector2 delta)
        {
            Vector2 offset = Vector2.zero;
            if (m_MovementType == MovementType.Unrestricted)
                return offset;

            Vector2 min = m_ContentBounds.min;
            Vector2 max = m_ContentBounds.max;

            if (m_Horizontal)
            {
                min.x += delta.x;
                max.x += delta.x;
                float maxOff = m_ViewBounds.max.x - max.x;
                float minOff = m_ViewBounds.min.x - min.x;
                if (minOff < -0.001f) offset.x = minOff;
                else if (maxOff > 0.001f) offset.x = maxOff;
            }

            if (m_Vertical)
            {
                min.y += delta.y;
                max.y += delta.y;
                float maxOff = m_ViewBounds.max.y - max.y;
                float minOff = m_ViewBounds.min.y - min.y;
                if (maxOff > 0.001f) offset.y = maxOff;
                else if (minOff < -0.001f) offset.y = minOff;
            }

            return offset;
        }

        private static float ElasticRubberBand(float overStretching, float viewSize)
        {
            if (viewSize <= 0f) return 0f;
            return (1f - (1f / ((Mathf.Abs(overStretching) * 0.55f / viewSize) + 1f))) * viewSize * Mathf.Sign(overStretching);
        }

        private void UpdateScrollbars(Vector2 offset)
        {
            if (m_HorizontalScrollbar != null)
            {
                if (m_ContentBounds.size.x > 0f)
                    m_HorizontalScrollbar.size = Mathf.Clamp01((m_ViewBounds.size.x - Mathf.Abs(offset.x)) / m_ContentBounds.size.x);
                else
                    m_HorizontalScrollbar.size = 1f;
                m_HorizontalScrollbar.SetValueWithoutNotify(Mathf.Clamp01(GetNormalizedPositionNoUpdate(0)));
            }
            if (m_VerticalScrollbar != null)
            {
                if (m_ContentBounds.size.y > 0f)
                    m_VerticalScrollbar.size = Mathf.Clamp01((m_ViewBounds.size.y - Mathf.Abs(offset.y)) / m_ContentBounds.size.y);
                else
                    m_VerticalScrollbar.size = 1f;
                m_VerticalScrollbar.SetValueWithoutNotify(Mathf.Clamp01(GetNormalizedPositionNoUpdate(1)));
            }
        }

        private void UpdateScrollbarVisibility()
        {
            if (!Application.isPlaying)
                return;

            UpdateOneScrollbarVisibility(hScrollingNeeded, m_HorizontalScrollbarVisibility, m_HorizontalScrollbar);
            UpdateOneScrollbarVisibility(vScrollingNeeded, m_VerticalScrollbarVisibility, m_VerticalScrollbar);
        }

        private static void UpdateOneScrollbarVisibility(bool scrollingNeeded, ScrollbarVisibility visibility, Scrollbar scrollbar)
        {
            if (scrollbar == null)
                return;

            if (visibility == ScrollbarVisibility.AutoHide || visibility == ScrollbarVisibility.AutoHideAndExpandViewport)
            {
                if (scrollbar.gameObject.activeSelf != scrollingNeeded)
                    scrollbar.gameObject.SetActive(scrollingNeeded);
            }
        }

        private void UpdateScrollbarLayout()
        {
            if (m_VSliderExpand && m_HorizontalScrollbarRect != null)
            {
                m_Tracker.Add(this, m_HorizontalScrollbarRect,
                    DrivenTransformProperties.AnchorMinX |
                    DrivenTransformProperties.AnchorMaxX |
                    DrivenTransformProperties.SizeDeltaX |
                    DrivenTransformProperties.AnchoredPositionX);

                m_HorizontalScrollbarRect.anchorMin = new Vector2(0f, m_HorizontalScrollbarRect.anchorMin.y);
                m_HorizontalScrollbarRect.anchorMax = new Vector2(1f, m_HorizontalScrollbarRect.anchorMax.y);
                m_HorizontalScrollbarRect.anchoredPosition = new Vector2(0f, m_HorizontalScrollbarRect.anchoredPosition.y);
                if (vScrollingNeeded)
                    m_HorizontalScrollbarRect.sizeDelta = new Vector2(-(m_VSliderWidth + m_VerticalScrollbarSpacing), m_HorizontalScrollbarRect.sizeDelta.y);
                else
                    m_HorizontalScrollbarRect.sizeDelta = new Vector2(0f, m_HorizontalScrollbarRect.sizeDelta.y);
            }

            if (m_HSliderExpand && m_VerticalScrollbarRect != null)
            {
                m_Tracker.Add(this, m_VerticalScrollbarRect,
                    DrivenTransformProperties.AnchorMinY |
                    DrivenTransformProperties.AnchorMaxY |
                    DrivenTransformProperties.SizeDeltaY |
                    DrivenTransformProperties.AnchoredPositionY);

                m_VerticalScrollbarRect.anchorMin = new Vector2(m_VerticalScrollbarRect.anchorMin.x, 0f);
                m_VerticalScrollbarRect.anchorMax = new Vector2(m_VerticalScrollbarRect.anchorMax.x, 1f);
                m_VerticalScrollbarRect.anchoredPosition = new Vector2(m_VerticalScrollbarRect.anchoredPosition.x, 0f);
                if (hScrollingNeeded)
                    m_VerticalScrollbarRect.sizeDelta = new Vector2(m_VerticalScrollbarRect.sizeDelta.x, -(m_HSliderHeight + m_HorizontalScrollbarSpacing));
                else
                    m_VerticalScrollbarRect.sizeDelta = new Vector2(m_VerticalScrollbarRect.sizeDelta.x, 0f);
            }
        }

        protected void UpdatePrevData()
        {
            m_PrevPosition = m_Content != null ? m_Content.anchoredPosition : Vector2.zero;
            m_PrevViewBounds = m_ViewBounds;
            m_PrevContentBounds = m_ContentBounds;
            m_PrevNormalizedPos = new Vector2(GetNormalizedPositionNoUpdate(0), GetNormalizedPositionNoUpdate(1));
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            SetDirty();
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            SetDirtyCaching();
        }

        protected void SetDirty()
        {
            if (!IsActive()) return;
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
        }

        protected void SetDirtyCaching()
        {
            if (!IsActive()) return;
            CanvasUpdateRegistry.RegisterCanvasElementForLayoutRebuild(this);
            LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
            m_ViewRect = null;
        }

        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth => -1f;
        public virtual float preferredWidth => -1f;
        public virtual float flexibleWidth => -1f;
        public virtual float minHeight => -1f;
        public virtual float preferredHeight => -1f;
        public virtual float flexibleHeight => -1f;
        public virtual int layoutPriority => -1;

        public virtual void SetLayoutHorizontal()
        {
            m_Tracker.Clear();
            UpdateCachedData();
            m_PrevHScrollingNeeded = false;
            m_PrevVScrollingNeeded = false;

            if (m_HSliderExpand || m_VSliderExpand)
            {
                m_Tracker.Add(this, viewRect,
                    DrivenTransformProperties.Anchors |
                    DrivenTransformProperties.SizeDelta |
                    DrivenTransformProperties.AnchoredPosition);

                viewRect.anchorMin = Vector2.zero;
                viewRect.anchorMax = Vector2.one;
                viewRect.sizeDelta = Vector2.zero;
                viewRect.anchoredPosition = Vector2.zero;

                if (m_Content != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(m_Content);
                UpdateBounds();

                if (m_HSliderExpand && hScrollingNeeded)
                {
                    viewRect.sizeDelta = new Vector2(viewRect.sizeDelta.x, -(m_HSliderHeight + m_HorizontalScrollbarSpacing));
                    m_PrevHScrollingNeeded = true;
                    if (m_Content != null)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(m_Content);
                    UpdateBounds();
                }

                if (m_VSliderExpand && vScrollingNeeded)
                {
                    viewRect.sizeDelta = new Vector2(-(m_VSliderWidth + m_VerticalScrollbarSpacing), viewRect.sizeDelta.y);
                    m_PrevVScrollingNeeded = true;
                    if (m_Content != null)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(m_Content);
                    UpdateBounds();
                }

                if (m_HSliderExpand && hScrollingNeeded && !m_PrevHScrollingNeeded)
                {
                    viewRect.sizeDelta = new Vector2(viewRect.sizeDelta.x, -(m_HSliderHeight + m_HorizontalScrollbarSpacing));
                    m_PrevHScrollingNeeded = true;
                    if (m_Content != null)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(m_Content);
                    UpdateBounds();
                }
            }
            else
            {
                UpdateBounds();
            }
        }

        public virtual void SetLayoutVertical()
        {
            UpdateScrollbarLayout();
            UpdateBounds();
            UpdateScrollbars(Vector2.zero);
        }
    }
}
