// Clean-room Unbound UGUI Scrollbar (MIT License)
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public partial class Scrollbar : Selectable, IBeginDragHandler, IDragHandler, IInitializePotentialDragHandler, ICanvasElement
    {
        public enum Direction
        {
            LeftToRight = 0,
            RightToLeft = 1,
            BottomToTop = 2,
            TopToBottom = 3
        }

        [Serializable]
        public partial class ScrollEvent : UnityEvent<float> { }

        [SerializeField] private RectTransform m_HandleRect;
        [SerializeField] private Direction m_Direction = Direction.LeftToRight;
        [Range(0f, 1f)] [SerializeField] private float m_Value;
        [Range(0f, 1f)] [SerializeField] private float m_Size = 0.2f;
        [Range(0, 11)] [SerializeField] private int m_NumberOfSteps = 0;
        [SerializeField] private ScrollEvent m_OnValueChanged = new ScrollEvent();

        private RectTransform m_ContainerRect;
        private Vector2 m_Offset = Vector2.zero;
        private DrivenRectTransformTracker m_Tracker;
        private Coroutine m_PointerDownRepeat;
        private bool m_IsPointerDownAndNotDragging = false;
        private bool m_DelayedUpdateVisuals = false;

        protected Scrollbar() { }

        public RectTransform handleRect
        {
            get => m_HandleRect;
            set { if (SetPropertyUtility.SetClass(ref m_HandleRect, value)) { UpdateCachedReferences(); UpdateVisuals(); } }
        }

        public Direction direction
        {
            get => m_Direction;
            set { if (SetPropertyUtility.SetStruct(ref m_Direction, value)) UpdateVisuals(); }
        }

        public float value
        {
            get
            {
                float val = m_Value;
                if (m_NumberOfSteps > 1)
                    val = Mathf.Round(val * (m_NumberOfSteps - 1)) / (m_NumberOfSteps - 1);
                return val;
            }
            set => Set(value);
        }

        public virtual void SetValueWithoutNotify(float input) => Set(input, false);

        public float size
        {
            get => m_Size;
            set { if (SetPropertyUtility.SetStruct(ref m_Size, Mathf.Clamp01(value))) UpdateVisuals(); }
        }

        public int numberOfSteps
        {
            get => m_NumberOfSteps;
            set
            {
                if (SetPropertyUtility.SetStruct(ref m_NumberOfSteps, value))
                {
                    Set(m_Value);
                    UpdateVisuals();
                }
            }
        }

        public ScrollEvent onValueChanged
        {
            get => m_OnValueChanged;
            set => m_OnValueChanged = value;
        }

        private float stepSize => (m_NumberOfSteps > 1) ? 1f / (m_NumberOfSteps - 1) : 0.1f;
        private enum Axis { Horizontal = 0, Vertical = 1 }
        private Axis axis => (m_Direction == Direction.LeftToRight || m_Direction == Direction.RightToLeft) ? Axis.Horizontal : Axis.Vertical;
        private bool reverseValue => m_Direction == Direction.RightToLeft || m_Direction == Direction.TopToBottom;

        public virtual void Rebuild(CanvasUpdate executing) { }
        public virtual void LayoutComplete() { }
        public virtual void GraphicUpdateComplete() { }

        protected override void OnEnable()
        {
            base.OnEnable();
            UpdateCachedReferences();
            Set(m_Value, false);
            UpdateVisuals();
        }

        protected override void OnDisable()
        {
            if (m_PointerDownRepeat != null)
            {
                StopCoroutine(m_PointerDownRepeat);
                m_PointerDownRepeat = null;
            }
            m_IsPointerDownAndNotDragging = false;
            m_Tracker.Clear();
            base.OnDisable();
        }

        protected virtual void Update()
        {
            if (m_DelayedUpdateVisuals)
            {
                m_DelayedUpdateVisuals = false;
                UpdateVisuals();
            }
        }

        private void UpdateCachedReferences()
        {
            if (m_HandleRect != null && m_HandleRect.parent != null)
                m_ContainerRect = m_HandleRect.parent.GetComponent<RectTransform>();
            else
                m_ContainerRect = null;
        }

        private void Set(float input, bool sendCallback = true)
        {
            float currentValue = value;
            m_Value = Mathf.Clamp01(input);
            if (currentValue == value)
                return;
            UpdateVisuals();
            if (sendCallback)
                m_OnValueChanged?.Invoke(value);
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (!IsActive()) return;
            UpdateVisuals();
        }

        private void UpdateVisuals()
        {
            m_Tracker.Clear();
            if (m_ContainerRect != null)
            {
                m_Tracker.Add(this, m_HandleRect, DrivenTransformProperties.Anchors);
                Vector2 anchorMin = Vector2.zero;
                Vector2 anchorMax = Vector2.one;
                float movement = Mathf.Clamp01(value) * (1f - size);
                if (reverseValue)
                {
                    anchorMin[(int)axis] = 1f - movement - size;
                    anchorMax[(int)axis] = 1f - movement;
                }
                else
                {
                    anchorMin[(int)axis] = movement;
                    anchorMax[(int)axis] = movement + size;
                }
                m_HandleRect.anchorMin = anchorMin;
                m_HandleRect.anchorMax = anchorMax;
            }
        }

        private void UpdateDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || m_ContainerRect == null)
                return;
            Vector2 position = eventData.position;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(m_ContainerRect, position, eventData.pressEventCamera, out Vector2 localCursor))
                return;

            Vector2 handleCenterRelativeToContainerCorner = localCursor - m_Offset - m_ContainerRect.rect.position;
            Vector2 handleCorner = handleCenterRelativeToContainerCorner - (m_HandleRect.rect.size - m_HandleRect.sizeDelta) * 0.5f;
            float parentSize = axis == 0 ? m_ContainerRect.rect.width : m_ContainerRect.rect.height;
            float remainingSize = parentSize * (1f - size);
            if (remainingSize <= 0f) return;

            float val = (axis == 0 ? handleCorner.x : handleCorner.y) / remainingSize;
            Set(reverseValue ? 1f - val : val);
        }

        private bool MayDrag(PointerEventData eventData) => IsActive() && IsInteractable() && eventData.button == PointerEventData.InputButton.Left;

        public virtual void OnBeginDrag(PointerEventData eventData)
        {
            m_IsPointerDownAndNotDragging = false;
            if (!MayDrag(eventData) || m_ContainerRect == null) return;
            m_Offset = Vector2.zero;
            if (RectTransformUtility.RectangleContainsScreenPoint(m_HandleRect, eventData.pointerPressRaycast.screenPosition, eventData.enterEventCamera))
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(m_HandleRect, eventData.pointerPressRaycast.screenPosition, eventData.pressEventCamera, out Vector2 localMousePos))
                    m_Offset = localMousePos - m_HandleRect.rect.center;
            }
        }

        public virtual void OnDrag(PointerEventData eventData)
        {
            if (!MayDrag(eventData)) return;
            if (m_ContainerRect != null)
                UpdateDrag(eventData);
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (!MayDrag(eventData)) return;
            base.OnPointerDown(eventData);
            m_IsPointerDownAndNotDragging = true;
            if (Application.isPlaying)
                m_PointerDownRepeat = StartCoroutine(ClickRepeat(eventData.pointerPressRaycast.screenPosition, eventData.enterEventCamera));
        }

        protected IEnumerator ClickRepeat(PointerEventData eventData) => ClickRepeat(eventData.pointerPressRaycast.screenPosition, eventData.enterEventCamera);

        protected IEnumerator ClickRepeat(Vector2 screenPosition, Camera camera)
        {
            while (m_IsPointerDownAndNotDragging)
            {
                if (m_HandleRect != null && !RectTransformUtility.RectangleContainsScreenPoint(m_HandleRect, screenPosition, camera))
                {
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(m_HandleRect, screenPosition, camera, out Vector2 localMousePos))
                    {
                        float axisCoord = axis == 0 ? localMousePos.x : localMousePos.y;
                        float change = axisCoord < 0 ? size : -size;
                        value += reverseValue ? change : -change;
                    }
                }
                yield return new WaitForEndOfFrame();
            }
            StopCoroutine(m_PointerDownRepeat);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            m_IsPointerDownAndNotDragging = false;
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (!IsActive() || !IsInteractable()) { base.OnMove(eventData); return; }
            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    if (axis == Axis.Horizontal && FindSelectableOnLeft() == null) Set(Mathf.Clamp01(reverseValue ? value + stepSize : value - stepSize));
                    else base.OnMove(eventData);
                    break;
                case MoveDirection.Right:
                    if (axis == Axis.Horizontal && FindSelectableOnRight() == null) Set(Mathf.Clamp01(reverseValue ? value - stepSize : value + stepSize));
                    else base.OnMove(eventData);
                    break;
                case MoveDirection.Up:
                    if (axis == Axis.Vertical && FindSelectableOnUp() == null) Set(Mathf.Clamp01(reverseValue ? value - stepSize : value + stepSize));
                    else base.OnMove(eventData);
                    break;
                case MoveDirection.Down:
                    if (axis == Axis.Vertical && FindSelectableOnDown() == null) Set(Mathf.Clamp01(reverseValue ? value + stepSize : value - stepSize));
                    else base.OnMove(eventData);
                    break;
            }
        }

        public override Selectable FindSelectableOnLeft() => (navigation.mode == Navigation.Mode.Automatic && axis == Axis.Horizontal) ? null : base.FindSelectableOnLeft();
        public override Selectable FindSelectableOnRight() => (navigation.mode == Navigation.Mode.Automatic && axis == Axis.Horizontal) ? null : base.FindSelectableOnRight();
        public override Selectable FindSelectableOnUp() => (navigation.mode == Navigation.Mode.Automatic && axis == Axis.Vertical) ? null : base.FindSelectableOnUp();
        public override Selectable FindSelectableOnDown() => (navigation.mode == Navigation.Mode.Automatic && axis == Axis.Vertical) ? null : base.FindSelectableOnDown();

        public virtual void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void SetDirection(Direction direction, bool includeRectLayouts)
        {
            Axis oldAxis = axis;
            bool oldReverse = reverseValue;
            this.direction = direction;
            if (!includeRectLayouts) return;
            if (axis != oldAxis) RectTransformUtility.FlipLayoutAxes(transform as RectTransform, true, true);
            if (reverseValue != oldReverse) RectTransformUtility.FlipLayoutOnAxis(transform as RectTransform, (int)axis, true, true);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            m_Size = Mathf.Clamp01(m_Size);
            if (IsActive())
            {
                UpdateCachedReferences();
                m_DelayedUpdateVisuals = true;
            }
        }
    }
}
