// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
#if UNITY_INPUT_SYSTEM_ENABLE_UI
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

namespace UnityEngine.InputSystem.OnScreen
{
    public unsafe partial class OnScreenStick : OnScreenControl, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        [FormerlySerializedAs("movementRange")]
        [SerializeField] internal float m_MovementRange = 50f;
        [SerializeField] internal float m_DynamicOriginRange = 100f;
        [SerializeField] internal string m_ControlPath;
        [SerializeField] internal Behaviour m_Behaviour;
        [SerializeField] internal bool m_UseIsolatedInputActions;
        [SerializeField] internal InputAction m_PointerDownAction;
        [SerializeField] internal InputAction m_PointerMoveAction;

        private Vector3 m_StartPos;
        private Vector2 m_PointerDownPos;
        private Vector2 m_OriginPos;
        private bool m_StartPosInitialized;

        public float movementRange
        {
            get => m_MovementRange;
            set => m_MovementRange = value;
        }

        public float dynamicOriginRange
        {
            get => m_DynamicOriginRange;
            set => m_DynamicOriginRange = value;
        }

        public Behaviour behaviour
        {
            get => m_Behaviour;
            set => m_Behaviour = value;
        }

        public bool useIsolatedInputActions
        {
            get => m_UseIsolatedInputActions;
            set => m_UseIsolatedInputActions = value;
        }

        protected override string controlPathInternal
        {
            get => m_ControlPath;
            set => m_ControlPath = value;
        }

        public OnScreenStick() { }

        private void Start()
        {
            EnsureStartPos();
        }

        private void EnsureStartPos()
        {
            if (m_StartPosInitialized) return;
            m_StartPosInitialized = true;
            if (transform is RectTransform rt)
            {
                m_StartPos = rt.anchoredPosition;
                m_OriginPos = m_StartPos;
            }
        }

        private Vector2 ScreenToParentLocal(PointerEventData eventData)
        {
            var parentRt = transform.parent as RectTransform;
            if (parentRt != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, eventData.position, eventData.pressEventCamera, out var localPt))
                return localPt;
            return eventData.position;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null) return;
            EnsureStartPos();
            Vector2 localPos = ScreenToParentLocal(eventData);
            m_PointerDownPos = localPos;

            switch (m_Behaviour)
            {
                case Behaviour.RelativePositionWithStaticOrigin:
                    m_OriginPos = m_StartPos;
                    break;

                case Behaviour.ExactPositionWithStaticOrigin:
                    m_OriginPos = m_StartPos;
                    UpdateStickPosition(localPos, m_OriginPos);
                    break;

                case Behaviour.ExactPositionWithDynamicOrigin:
                {
                    float dynRange = m_DynamicOriginRange > 0f ? m_DynamicOriginRange : 100f;
                    Vector2 offsetFromStart = Vector2.ClampMagnitude(localPos - (Vector2)m_StartPos, dynRange);
                    m_OriginPos = (Vector2)m_StartPos + offsetFromStart;
                    if (transform is RectTransform rt)
                        rt.anchoredPosition = m_OriginPos;
                    SendValueToControl(Vector2.zero);
                    break;
                }
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData == null) return;
            EnsureStartPos();
            Vector2 currentPos = ScreenToParentLocal(eventData);

            switch (m_Behaviour)
            {
                case Behaviour.RelativePositionWithStaticOrigin:
                {
                    Vector2 delta = currentPos - m_PointerDownPos;
                    ApplyDelta(delta, m_StartPos);
                    break;
                }
                case Behaviour.ExactPositionWithStaticOrigin:
                case Behaviour.ExactPositionWithDynamicOrigin:
                    UpdateStickPosition(currentPos, m_OriginPos);
                    break;
            }
        }

        private void UpdateStickPosition(Vector2 currentLocalPos, Vector2 origin)
        {
            Vector2 delta = currentLocalPos - origin;
            ApplyDelta(delta, origin);
        }

        private void ApplyDelta(Vector2 delta, Vector2 origin)
        {
            float range = m_MovementRange > 0f ? m_MovementRange : 50f;
            delta = Vector2.ClampMagnitude(delta, range);

            if (transform is RectTransform rt)
                rt.anchoredPosition = origin + delta;

            Vector2 normalized = new Vector2(delta.x / range, delta.y / range);
            SendValueToControl(normalized);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            EnsureStartPos();
            m_OriginPos = m_StartPos;
            if (transform is RectTransform rt)
                rt.anchoredPosition = m_StartPos;
            SendValueToControl(Vector2.zero);
        }

        public enum Behaviour
        {
            RelativePositionWithStaticOrigin = 0,
            ExactPositionWithStaticOrigin = 1,
            ExactPositionWithDynamicOrigin = 2,
        }
    }
}
#endif
