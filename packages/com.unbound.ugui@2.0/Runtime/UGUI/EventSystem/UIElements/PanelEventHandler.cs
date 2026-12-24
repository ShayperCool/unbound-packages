// Clean-room Unbound UGUI PanelEventHandler (MIT License)
#if PACKAGE_UITOOLKIT || !UNBOUND_ASMDEF_VERSION_DEFINES_ACTIVE
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UnityEngine.UIElements
{
    [AddComponentMenu("UI Toolkit/Panel Event Handler (UI Toolkit)")]
    public partial class PanelEventHandler : UIBehaviour,
        IPointerMoveHandler, IPointerUpHandler, IPointerDownHandler, IPointerClickHandler,
        IPointerEnterHandler, IPointerExitHandler, ISubmitHandler, ICancelHandler,
        IMoveHandler, IScrollHandler, ISelectHandler, IDeselectHandler, IRuntimePanelComponent
    {
        private sealed class PointerEventAdapter : IPointerEvent, IPointerEventInternal
        {
            public int pointerId { get; set; }
            public string pointerType { get; set; }
            public bool isPrimary { get; set; }
            public int button { get; set; }
            public int pressedButtons { get; set; }
            public Vector3 position { get; set; }
            public Vector3 localPosition { get; set; }
            public Vector3 deltaPosition { get; set; }
            public float deltaTime { get; set; }
            public int clickCount { get; set; }
            public float pressure { get; set; }
            public float tangentialPressure { get; set; }
            public float altitudeAngle { get; set; }
            public float azimuthAngle { get; set; }
            public float twist { get; set; }
            public Vector2 tilt { get; set; }
            public PenStatus penStatus { get; set; }
            public Vector2 radius { get; set; }
            public Vector2 radiusVariance { get; set; }
            public EventModifiers modifiers { get; set; }
            public bool shiftKey => (modifiers & EventModifiers.Shift) != 0;
            public bool ctrlKey => (modifiers & EventModifiers.Control) != 0;
            public bool commandKey => (modifiers & EventModifiers.Command) != 0;
            public bool altKey => (modifiers & EventModifiers.Alt) != 0;
            public bool actionKey => Application.platform == RuntimePlatform.OSXEditor || Application.platform == RuntimePlatform.OSXPlayer ? commandKey : ctrlKey;

            public bool triggeredByOS { get; set; }
            public IMouseEvent compatibilityMouseEvent { get; set; }
            public int displayIndex { get; set; }

            public void Read(PointerEventData eventData, Vector2 panelPosition, Vector2 panelDelta, int uiPointerId, int buttonIndex, int pressedMask, EventModifiers currentModifiers)
            {
                pointerId = uiPointerId;
                pointerType = PointerType.GetPointerType(uiPointerId);
                isPrimary = uiPointerId == PointerId.mousePointerId || uiPointerId == PointerId.touchPointerIdBase;
                button = buttonIndex;
                pressedButtons = pressedMask;
                position = panelPosition;
                localPosition = panelPosition;
                deltaPosition = panelDelta;
                deltaTime = Time.unscaledDeltaTime;
                clickCount = eventData.clickCount;
                pressure = eventData.pressure;
                tangentialPressure = eventData.tangentialPressure;
                altitudeAngle = eventData.altitudeAngle;
                azimuthAngle = eventData.azimuthAngle;
                twist = eventData.twist;
                tilt = eventData.tilt;
                penStatus = eventData.penStatus;
                radius = eventData.radius;
                radiusVariance = eventData.radiusVariance;
                modifiers = currentModifiers;
                triggeredByOS = true;
                compatibilityMouseEvent = null;
                displayIndex = eventData.displayIndex;
            }
        }

        private static bool s_LegacyInputUnavailable;

        private IPanel m_Panel;
        private readonly PointerEventAdapter m_PointerEvent = new PointerEventAdapter();
        private readonly EventCallback<FocusEvent> m_OnElementFocusCallback;
        private readonly EventCallback<BlurEvent> m_OnElementBlurCallback;
        private readonly int[] m_PressedButtonsByPointer = new int[PointerId.maxPointers];
        private readonly int[] m_LastClickFrameByPointer = new int[PointerId.maxPointers];
        private ulong m_PointerDownSeenMask;
        private bool m_CallbacksRegistered;
        private bool m_Selecting;
        private bool m_Deselecting;
        private Focusable m_LastFocusedElement;

        public PanelEventHandler()
        {
            m_OnElementFocusCallback = OnElementFocus;
            m_OnElementBlurCallback = OnElementBlur;
            for (int i = 0; i < m_LastClickFrameByPointer.Length; i++)
                m_LastClickFrameByPointer[i] = -1;
        }

        public IPanel panel
        {
            get => m_Panel;
            set
            {
                if (ReferenceEquals(m_Panel, value))
                    return;
                UnregisterCallbacks();
                m_LastFocusedElement = null;
                m_Panel = value;
                if (isActiveAndEnabled)
                    RegisterCallbacks();
            }
        }

        private GameObject selectableGameObject
        {
            get
            {
                if (m_Panel is BaseRuntimePanel runtimePanel && runtimePanel.selectableGameObject != null)
                    return runtimePanel.selectableGameObject;
                return gameObject;
            }
        }

        private EventSystem eventSystem => EventSystem.current;

        protected override void OnEnable()
        {
            base.OnEnable();
            RegisterCallbacks();
        }

        protected override void OnDisable()
        {
            ReleaseAllPressedButtons();
            UnregisterCallbacks();
            base.OnDisable();
        }

        private void ReleaseAllPressedButtons()
        {
            for (int pointerId = 0; pointerId < m_PressedButtonsByPointer.Length; pointerId++)
            {
                if (m_PressedButtonsByPointer[pointerId] != 0)
                {
                    m_PressedButtonsByPointer[pointerId] = 0;
                    PointerDeviceState.ReleaseAllButtons(pointerId);
                }
                m_LastClickFrameByPointer[pointerId] = -1;
            }
            m_PointerDownSeenMask = 0UL;
        }

        private void RegisterCallbacks()
        {
            if (m_CallbacksRegistered || m_Panel == null || m_Panel.visualTree == null)
                return;
            m_Panel.visualTree.RegisterCallback(m_OnElementFocusCallback, TrickleDown.TrickleDown);
            m_Panel.visualTree.RegisterCallback(m_OnElementBlurCallback, TrickleDown.TrickleDown);
            m_CallbacksRegistered = true;
        }

        private void UnregisterCallbacks()
        {
            if (!m_CallbacksRegistered || m_Panel == null || m_Panel.visualTree == null)
            {
                m_CallbacksRegistered = false;
                return;
            }
            m_Panel.visualTree.UnregisterCallback(m_OnElementFocusCallback, TrickleDown.TrickleDown);
            m_Panel.visualTree.UnregisterCallback(m_OnElementBlurCallback, TrickleDown.TrickleDown);
            m_CallbacksRegistered = false;
        }

        private void OnElementFocus(FocusEvent evt)
        {
            if (evt == null)
                return;
            if (evt.target is Focusable focusable)
                m_LastFocusedElement = focusable;

            if (m_Selecting)
                return;

            var es = eventSystem;
            var targetGo = selectableGameObject;
            if (es != null && targetGo != null && es.currentSelectedGameObject != targetGo)
            {
                m_Selecting = true;
                try
                {
                    es.SetSelectedGameObject(targetGo);
                }
                finally
                {
                    m_Selecting = false;
                }
            }
        }

        private void OnElementBlur(BlurEvent evt)
        {
            if (m_Deselecting)
                return;
            if (evt != null && ReferenceEquals(evt.target, m_LastFocusedElement))
                m_LastFocusedElement = null;
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (m_Panel == null)
                return;

            m_Selecting = true;
            try
            {
                if (m_Panel is BaseRuntimePanel runtimePanel)
                    runtimePanel.Focus();

                if (m_Panel.focusController != null && m_Panel.focusController.focusedElement == null)
                {
                    var target = m_LastFocusedElement;
                    if (target != null && target.canGrabFocus)
                        target.Focus();
                }
            }
            finally
            {
                m_Selecting = false;
            }
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (m_Panel == null)
                return;

            if (m_Panel.focusController?.focusedElement != null)
                m_LastFocusedElement = m_Panel.focusController.focusedElement;

            m_Deselecting = true;
            try
            {
                if (m_Panel is BaseRuntimePanel runtimePanel)
                {
                    runtimePanel.Blur();
                }
                else if (m_Panel.focusController != null)
                {
                    var focused = m_Panel.focusController.focusedElement;
                    if (focused != null)
                        focused.Blur();
                }
            }
            finally
            {
                m_Deselecting = false;
            }
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            if (!ReadPointerData(eventData, buttonIndex: -1, out int uiPointerId, out _, out _))
                return;

            using (var e = PointerMoveEvent.GetPooled(m_PointerEvent))
            {
                SendEvent(e, eventData);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            int buttonIndex = (int)eventData.button;
            int uiPointerId = ResolvePointerId(eventData.pointerId);
            SetButtonPressed(uiPointerId, buttonIndex, pressed: true);
            if ((uint)uiPointerId < 64u)
                m_PointerDownSeenMask |= 1UL << uiPointerId;

            if (!ReadPointerData(eventData, buttonIndex, out _, out _, out _))
                return;

            var es = eventSystem;
            var targetGo = selectableGameObject;
            if (es != null && targetGo != null && es.currentSelectedGameObject != targetGo)
                es.SetSelectedGameObject(targetGo, eventData);

            using (var e = PointerDownEvent.GetPooled(m_PointerEvent))
            {
                SendEvent(e, eventData);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            int buttonIndex = (int)eventData.button;
            int uiPointerId = ResolvePointerId(eventData.pointerId);
            SetButtonPressed(uiPointerId, buttonIndex, pressed: false);

            if (!ReadPointerData(eventData, buttonIndex, out _, out _, out _))
                return;

            if ((uint)uiPointerId < 64u && (m_PointerDownSeenMask & (1UL << uiPointerId)) != 0UL)
            {
                m_PointerDownSeenMask &= ~(1UL << uiPointerId);
                if ((uint)uiPointerId < (uint)m_LastClickFrameByPointer.Length)
                    m_LastClickFrameByPointer[uiPointerId] = Time.frameCount;
            }

            using (var e = PointerUpEvent.GetPooled(m_PointerEvent))
            {
                SendEvent(e, eventData);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            int uiPointerId = ResolvePointerId(eventData.pointerId);
            // PointerUpEvent.PostDispatch already runs ClickDetector and dispatches ClickEvent when a
            // PointerDown -> PointerUp pair was forwarded to a BaseRuntimePanel on the same frame.
            // Dispatch ClickEvent directly when OnPointerClick is invoked standalone (or on a non-runtime IPanel).
            if (m_Panel is BaseRuntimePanel
                && (uint)uiPointerId < (uint)m_LastClickFrameByPointer.Length
                && m_LastClickFrameByPointer[uiPointerId] == Time.frameCount)
            {
                m_LastClickFrameByPointer[uiPointerId] = -1;
                return;
            }

            if (!ReadPointerData(eventData, (int)eventData.button, out _, out _, out _))
                return;

            using (var e = ClickEvent.GetPooled(m_PointerEvent))
            {
                SendEvent(e, eventData);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            if (!ReadPointerData(eventData, buttonIndex: -1, out int uiPointerId, out Vector2 panelPos, out _))
                return;

            if (m_Panel is BaseRuntimePanel runtimePanel)
            {
                runtimePanel.PointerEntersPanel(uiPointerId, panelPos);
                using (var moveEvt = PointerMoveEvent.GetPooled(m_PointerEvent))
                {
                    SendEvent(moveEvt, eventData);
                }
            }
            else if (m_Panel.visualTree != null)
            {
                using (var enterEvt = PointerEnterEvent.GetPooled(m_PointerEvent))
                {
                    enterEvt.target = m_Panel.Pick(panelPos) ?? m_Panel.visualTree;
                    SendEvent(enterEvt, eventData);
                }
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            if (!ReadPointerData(eventData, buttonIndex: -1, out int uiPointerId, out Vector2 panelPos, out _))
                return;

            if (m_Panel is BaseRuntimePanel runtimePanel)
            {
                runtimePanel.PointerLeavesPanel(uiPointerId, panelPos);
            }
            else if (m_Panel.visualTree != null)
            {
                using (var leaveEvt = PointerLeaveEvent.GetPooled(m_PointerEvent))
                {
                    leaveEvt.target = m_Panel.Pick(panelPos) ?? m_Panel.visualTree;
                    SendEvent(leaveEvt, eventData);
                }
            }
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            using (var e = NavigationSubmitEvent.GetPooled(GetCurrentModifiers()))
            {
                SendEvent(e, eventData);
            }
        }

        public void OnCancel(BaseEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            using (var e = NavigationCancelEvent.GetPooled(GetCurrentModifiers()))
            {
                SendEvent(e, eventData);
            }
        }

        public void OnMove(AxisEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            EventModifiers modifiers = GetCurrentModifiers();
            NavigationMoveEvent evt;
            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    evt = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Left, modifiers);
                    break;
                case MoveDirection.Up:
                    evt = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Up, modifiers);
                    break;
                case MoveDirection.Right:
                    evt = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Right, modifiers);
                    break;
                case MoveDirection.Down:
                    evt = NavigationMoveEvent.GetPooled(NavigationMoveEvent.Direction.Down, modifiers);
                    break;
                default:
                    evt = NavigationMoveEvent.GetPooled(eventData.moveVector, modifiers);
                    break;
            }

            using (evt)
            {
                SendEvent(evt, eventData);
            }
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (m_Panel == null || eventData == null)
                return;

            if (!ReadPointerData(eventData, buttonIndex: -1, out _, out _, out _))
                return;

            Vector2 scroll = eventData.scrollDelta;
            Vector3 wheelDelta = new Vector3(scroll.x, -scroll.y, 0f) * WheelEvent.scrollDeltaPerTick;
            using (var e = WheelEvent.GetPooled(wheelDelta, m_PointerEvent))
            {
                SendEvent(e, eventData);
            }
        }

        private void SendEvent(EventBase e, BaseEventData sourceEventData)
        {
            if (m_Panel == null || m_Panel.visualTree == null)
                return;

            m_Panel.visualTree.SendEvent(e);
            if (e.isPropagationStopped)
                sourceEventData?.Use();
        }

        private bool ReadPointerData(PointerEventData eventData, int buttonIndex, out int uiPointerId, out Vector2 panelPosition, out Vector2 panelDelta)
        {
            uiPointerId = ResolvePointerId(eventData.pointerId);
            Vector2 screenPos = eventData.position;
            Vector2 screenDelta = eventData.delta;

            float displayHeight = GetDisplayHeight(eventData.displayIndex);
            Vector2 topLeftScreenPos = new Vector2(screenPos.x, displayHeight - screenPos.y);
            Vector2 topLeftScreenDelta = new Vector2(screenDelta.x, -screenDelta.y);

            if (m_Panel is BaseRuntimePanel runtimePanel)
            {
                runtimePanel.ScreenToPanel(topLeftScreenPos, topLeftScreenDelta, out panelPosition, out panelDelta, allowOutside: true);
            }
            else
            {
                panelPosition = topLeftScreenPos;
                panelDelta = topLeftScreenDelta;
            }

            int pressedMask = GetPressedButtons(uiPointerId);
            m_PointerEvent.Read(eventData, panelPosition, panelDelta, uiPointerId, buttonIndex, pressedMask, GetCurrentModifiers());
            return true;
        }

        private static float GetDisplayHeight(int displayIndex)
        {
            if (displayIndex > 0 && Display.displays != null && displayIndex < Display.displays.Length)
                return Display.displays[displayIndex].renderingHeight;
            return Screen.height > 0 ? Screen.height : 0f;
        }

        private static int ResolvePointerId(int eventDataPointerId)
        {
            if (eventDataPointerId < 0)
                return PointerId.mousePointerId;
            int id = PointerId.touchPointerIdBase + eventDataPointerId;
            if (id < 0 || id >= PointerId.maxPointers)
                return PointerId.mousePointerId;
            return id;
        }

        private void SetButtonPressed(int uiPointerId, int buttonIndex, bool pressed)
        {
            if ((uint)uiPointerId >= (uint)m_PressedButtonsByPointer.Length || (uint)buttonIndex >= 31u)
                return;
            int bit = 1 << buttonIndex;
            if (pressed)
            {
                m_PressedButtonsByPointer[uiPointerId] |= bit;
                PointerDeviceState.PressButton(uiPointerId, buttonIndex);
            }
            else
            {
                m_PressedButtonsByPointer[uiPointerId] &= ~bit;
                PointerDeviceState.ReleaseButton(uiPointerId, buttonIndex);
            }
        }

        private int GetPressedButtons(int uiPointerId)
        {
            if ((uint)uiPointerId >= (uint)m_PressedButtonsByPointer.Length)
                return 0;
            return m_PressedButtonsByPointer[uiPointerId];
        }

        private static EventModifiers GetCurrentModifiers()
        {
            if (s_LegacyInputUnavailable)
                return Event.current != null ? Event.current.modifiers : EventModifiers.None;

            try
            {
                EventModifiers modifiers = EventModifiers.None;
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                    modifiers |= EventModifiers.Shift;
                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                    modifiers |= EventModifiers.Control;
                if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
                    modifiers |= EventModifiers.Alt;
                if (Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand))
                    modifiers |= EventModifiers.Command;
                return modifiers;
            }
            catch (InvalidOperationException)
            {
                // Active input handling is set to Input System Package only; latch so steady-state stays 0 B GC.
                s_LegacyInputUnavailable = true;
                return Event.current != null ? Event.current.modifiers : EventModifiers.None;
            }
        }
    }
}
#endif
