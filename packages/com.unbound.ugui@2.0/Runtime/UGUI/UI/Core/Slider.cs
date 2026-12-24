// Clean-room Unbound UGUI Slider (MIT License)
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public partial class Slider : Selectable, IDragHandler, IInitializePotentialDragHandler, ICanvasElement
    {
        public enum Direction
        {
            LeftToRight = 0,
            RightToLeft = 1,
            BottomToTop = 2,
            TopToBottom = 3
        }

        [Serializable]
        public partial class SliderEvent : UnityEvent<float> { }

        [SerializeField] private RectTransform m_FillRect;
        [SerializeField] private RectTransform m_HandleRect;
        [SerializeField] private Direction m_Direction = Direction.LeftToRight;
        [SerializeField] private float m_MinValue = 0f;
        [SerializeField] private float m_MaxValue = 1f;
        [SerializeField] private bool m_WholeNumbers = false;
        [SerializeField] protected float m_Value;
        [SerializeField] private SliderEvent m_OnValueChanged = new SliderEvent();

        private Image m_FillImage;
        private Transform m_FillTransform;
        private RectTransform m_FillContainerRect;
        private Transform m_HandleTransform;
        private RectTransform m_HandleContainerRect;
        private Vector2 m_Offset = Vector2.zero;
        private DrivenRectTransformTracker m_Tracker;
        private bool m_DelayedUpdateVisuals = false;

        protected Slider() { }

        public RectTransform fillRect
        {
            get => m_FillRect;
            set { if (SetPropertyUtility.SetClass(ref m_FillRect, value)) { UpdateCachedReferences(); UpdateVisuals(); } }
        }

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

        public float minValue
        {
            get => m_MinValue;
            set { if (SetPropertyUtility.SetStruct(ref m_MinValue, value)) { Set(m_Value); UpdateVisuals(); } }
        }

        public float maxValue
        {
            get => m_MaxValue;
            set { if (SetPropertyUtility.SetStruct(ref m_MaxValue, value)) { Set(m_Value); UpdateVisuals(); } }
        }

        public bool wholeNumbers
        {
            get => m_WholeNumbers;
            set { if (SetPropertyUtility.SetStruct(ref m_WholeNumbers, value)) { Set(m_Value); UpdateVisuals(); } }
        }

        public virtual float value
        {
            get => wholeNumbers ? Mathf.Round(m_Value) : m_Value;
            set => Set(value);
        }

        public virtual void SetValueWithoutNotify(float input)
        {
            Set(input, false);
        }

        public float normalizedValue
        {
            get
            {
                if (Mathf.Approximately(minValue, maxValue))
                    return 0f;
                return Mathf.InverseLerp(minValue, maxValue, value);
            }
            set => this.value = Mathf.Lerp(minValue, maxValue, value);
        }

        public SliderEvent onValueChanged
        {
            get => m_OnValueChanged;
            set => m_OnValueChanged = value;
        }

        private float stepSize => wholeNumbers ? 1f : (maxValue - minValue) * 0.1f;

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
            m_Tracker.Clear();
            base.OnDisable();
        }

        protected virtual void Update()
        {
            if (m_DelayedUpdateVisuals)
            {
                m_DelayedUpdateVisuals = false;
                Set(m_Value, false);
                UpdateVisuals();
            }
        }

        protected override void OnDidApplyAnimationProperties()
        {
            m_Value = ClampValue(m_Value);
            float oldNormalizedValue = normalizedValue;
            if (m_FillContainerRect != null)
            {
                if (m_FillImage != null && m_FillImage.type == Image.Type.Filled)
                    oldNormalizedValue = m_FillImage.fillAmount;
                else
                    oldNormalizedValue = (reverseValue ? 1 - m_FillRect.anchorMin[(int)axis] : m_FillRect.anchorMax[(int)axis]);
            }
            else if (m_HandleContainerRect != null)
            {
                oldNormalizedValue = (reverseValue ? 1 - m_HandleRect.anchorMin[(int)axis] : m_HandleRect.anchorMin[(int)axis]);
            }

            UpdateVisuals();
            if (oldNormalizedValue != normalizedValue)
                onValueChanged?.Invoke(m_Value);
            base.OnDidApplyAnimationProperties();
        }

        private void UpdateCachedReferences()
        {
            if (m_FillRect != null && m_FillRect != (RectTransform)transform)
            {
                m_FillTransform = m_FillRect.transform;
                m_FillImage = m_FillRect.GetComponent<Image>();
                m_FillContainerRect = m_FillTransform.parent != null ? m_FillTransform.parent.GetComponent<RectTransform>() : null;
            }
            else
            {
                m_FillRect = null;
                m_FillContainerRect = null;
                m_FillImage = null;
            }

            if (m_HandleRect != null && m_HandleRect != (RectTransform)transform)
            {
                m_HandleTransform = m_HandleRect.transform;
                m_HandleContainerRect = m_HandleTransform.parent != null ? m_HandleTransform.parent.GetComponent<RectTransform>() : null;
            }
            else
            {
                m_HandleRect = null;
                m_HandleContainerRect = null;
            }
        }

        private float ClampValue(float input)
        {
            float newValue = Mathf.Clamp(input, minValue, maxValue);
            if (wholeNumbers)
                newValue = Mathf.Round(newValue);
            return newValue;
        }

        protected virtual void Set(float input, bool sendCallback = true)
        {
            float newValue = ClampValue(input);
            if (m_Value == newValue)
                return;
            m_Value = newValue;
            UpdateVisuals();
            if (sendCallback)
                m_OnValueChanged?.Invoke(newValue);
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
            if (m_FillContainerRect != null)
            {
                m_Tracker.Add(this, m_FillRect, DrivenTransformProperties.Anchors);
                Vector2 anchorMin = Vector2.zero;
                Vector2 anchorMax = Vector2.one;
                if (m_FillImage != null && m_FillImage.type == Image.Type.Filled)
                {
                    m_FillImage.fillAmount = normalizedValue;
                }
                else
                {
                    if (reverseValue)
                        anchorMin[(int)axis] = 1f - normalizedValue;
                    else
                        anchorMax[(int)axis] = normalizedValue;
                }
                m_FillRect.anchorMin = anchorMin;
                m_FillRect.anchorMax = anchorMax;
            }

            if (m_HandleContainerRect != null)
            {
                m_Tracker.Add(this, m_HandleRect, DrivenTransformProperties.Anchors);
                Vector2 anchorMin = Vector2.zero;
                Vector2 anchorMax = Vector2.one;
                anchorMin[(int)axis] = anchorMax[(int)axis] = (reverseValue ? (1f - normalizedValue) : normalizedValue);
                m_HandleRect.anchorMin = anchorMin;
                m_HandleRect.anchorMax = anchorMax;
            }
        }

        private void UpdateDrag(PointerEventData eventData, Camera cam)
        {
            RectTransform clickRect = m_HandleContainerRect ?? m_FillContainerRect;
            if (clickRect != null && clickRect.rect.size[(int)axis] > 0)
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(clickRect, eventData.position, cam, out Vector2 localCursor))
                    return;
                localCursor -= clickRect.rect.position;
                float val = Mathf.Clamp01((localCursor - m_Offset)[(int)axis] / clickRect.rect.size[(int)axis]);
                normalizedValue = reverseValue ? 1f - val : val;
            }
        }

        private bool MayDrag(PointerEventData eventData)
        {
            return IsActive() && IsInteractable() && eventData.button == PointerEventData.InputButton.Left;
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (!MayDrag(eventData)) return;
            base.OnPointerDown(eventData);
            m_Offset = Vector2.zero;
            if (m_HandleContainerRect != null && RectTransformUtility.RectangleContainsScreenPoint(m_HandleRect, eventData.position, eventData.pressEventCamera))
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(m_HandleRect, eventData.position, eventData.pressEventCamera, out Vector2 localMousePos))
                    m_Offset = localMousePos;
            }
            else
            {
                UpdateDrag(eventData, eventData.pressEventCamera);
            }
        }

        public virtual void OnDrag(PointerEventData eventData)
        {
            if (!MayDrag(eventData)) return;
            UpdateDrag(eventData, eventData.pressEventCamera);
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (!IsActive() || !IsInteractable())
            {
                base.OnMove(eventData);
                return;
            }

            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    if (axis == Axis.Horizontal && FindSelectableOnLeft() == null)
                        Set(reverseValue ? value + stepSize : value - stepSize);
                    else base.OnMove(eventData);
                    break;
                case MoveDirection.Right:
                    if (axis == Axis.Horizontal && FindSelectableOnRight() == null)
                        Set(reverseValue ? value - stepSize : value + stepSize);
                    else base.OnMove(eventData);
                    break;
                case MoveDirection.Up:
                    if (axis == Axis.Vertical && FindSelectableOnUp() == null)
                        Set(reverseValue ? value - stepSize : value + stepSize);
                    else base.OnMove(eventData);
                    break;
                case MoveDirection.Down:
                    if (axis == Axis.Vertical && FindSelectableOnDown() == null)
                        Set(reverseValue ? value + stepSize : value - stepSize);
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
            if (axis != oldAxis)
                RectTransformUtility.FlipLayoutAxes(transform as RectTransform, true, true);
            if (reverseValue != oldReverse)
                RectTransformUtility.FlipLayoutOnAxis(transform as RectTransform, (int)axis, true, true);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (wholeNumbers)
            {
                m_MinValue = Mathf.Round(m_MinValue);
                m_MaxValue = Mathf.Round(m_MaxValue);
            }
            if (IsActive())
            {
                UpdateCachedReferences();
                m_DelayedUpdateVisuals = true;
            }
        }
    }
}
