// Clean-room Unbound Input System InputForUI bridge (zero-alloc steady state).
using System;
using System.Reflection;
using Unity.IntegerTime;
using UnityEngine;
using UnityEngine.InputForUI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UIEvent = UnityEngine.InputForUI.Event;
using UIEventModifiers = UnityEngine.InputForUI.EventModifiers;
using UIEventProvider = UnityEngine.InputForUI.EventProvider;
using UIPointerState = UnityEngine.InputForUI.PointerState;

namespace UnityEngine.InputSystem.Plugins.InputForUI
{
    internal sealed partial class InputSystemProvider : IEventProviderImpl
    {
        private const uint kDefaultPlayerId = 0u;
        private const float kSmallestMovementSqrDist = 0.01f;
        private const float kScrollScale = 3f;

        private delegate void DispatchEventDelegate(in UIEvent ev);
        private delegate Vector2 ScreenToPanelDelegate(Vector2 screenPos, int displayIndex);

        private static InputSystemProvider s_Instance;
        private static DispatchEventDelegate s_Dispatch;
        private static ScreenToPanelDelegate s_ScreenToPanel;
        private static readonly KeyCode[] s_KeyToKeyCode = BuildKeyToKeyCodeTable();

        private UIPointerState m_MouseState;
        private UIPointerState m_PenState;
        private UIPointerState m_TouchState;
        private KeyEvent.ButtonsState m_KeyButtonsState;
        private UIEventModifiers m_EventModifiers;
        private readonly NavigationEventRepeatHelper m_NavRepeatHelper = new NavigationEventRepeatHelper();
        private InputEventPartialProvider m_PartialProvider;

        private Keyboard m_HookedKeyboard;
        private readonly Action<char> m_OnTextInputDelegate;
        private readonly Action<IMECompositionString> m_OnImeDelegate;
        private readonly Action<InputDevice, InputDeviceChange> m_OnDeviceChangeDelegate;

        private readonly char[] m_PendingText = new char[64];
        private int m_PendingTextCount;
        private string m_CompositionString = string.Empty;
        private bool m_CompositionDirty;

        private readonly int[] m_TouchIds = new int[16];
        private int m_TouchIdCount;

        private bool m_PrevSubmitDown;
        private bool m_PrevCancelDown;
        private bool m_PrevTabDown;
        private bool m_Initialized;

#if ENABLE_INPUT_SYSTEM
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Bootstrap()
        {
            s_Instance = new InputSystemProvider();
            BindRuntimeDelegates();
            var setMi = typeof(UIEventProvider).GetMethod(
                "SetInputSystemProvider",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
                null,
                new[] { typeof(IEventProviderImpl) },
                null);
            setMi?.Invoke(null, new object[] { s_Instance });
        }
#endif

        private static void BindRuntimeDelegates()
        {
            if (s_Dispatch == null)
            {
                var dispatchMi = typeof(UIEventProvider).GetMethod(
                    "Dispatch",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
                    null,
                    new[] { typeof(UIEvent).MakeByRefType() },
                    null);
                if (dispatchMi != null)
                    s_Dispatch = (DispatchEventDelegate)Delegate.CreateDelegate(typeof(DispatchEventDelegate), dispatchMi);
            }
            if (s_ScreenToPanel == null)
            {
                var utilType = typeof(UnityEngine.UIElements.UIDocument).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
                var convMi = utilType?.GetMethod(
                    "ScreenBottomLeftToPanelPosition",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
                    null,
                    new[] { typeof(Vector2), typeof(int) },
                    null);
                if (convMi != null)
                    s_ScreenToPanel = (ScreenToPanelDelegate)Delegate.CreateDelegate(typeof(ScreenToPanelDelegate), convMi);
            }
        }

        private static void DispatchEvent(in UIEvent ev)
        {
            s_Dispatch?.Invoke(in ev);
        }

        private static Vector2 ScreenBottomLeftToPanel(Vector2 pos, int displayIndex)
        {
            if (s_ScreenToPanel != null)
                return s_ScreenToPanel(pos, displayIndex);
            return new Vector2(pos.x, Screen.height - pos.y);
        }

        public InputSystemProvider()
        {
            m_OnTextInputDelegate = OnTextInput;
            m_OnImeDelegate = OnImeCompositionChanged;
            m_OnDeviceChangeDelegate = OnDeviceChange;
        }

        public uint playerCount => 1u;

        public void Initialize()
        {
            if (m_Initialized) return;
            m_Initialized = true;
            BindRuntimeDelegates();

            if (m_PartialProvider == null)
                m_PartialProvider = new InputEventPartialProvider();
            m_PartialProvider.Initialize();
            m_PartialProvider._sendNavigationEventOnTabKey = false;

            m_MouseState.Reset();
            m_PenState.Reset();
            m_TouchState.Reset();
            m_KeyButtonsState.Reset();
            m_EventModifiers.Reset();
            m_NavRepeatHelper.Reset();
            m_PendingTextCount = 0;
            m_TouchIdCount = 0;
            m_CompositionString = string.Empty;
            m_CompositionDirty = false;
            m_PrevSubmitDown = false;
            m_PrevCancelDown = false;
            m_PrevTabDown = false;

            InputSystem.onDeviceChange += m_OnDeviceChangeDelegate;
            SyncHookedKeyboard();
        }

        public void Shutdown()
        {
            if (!m_Initialized) return;
            m_Initialized = false;
            InputSystem.onDeviceChange -= m_OnDeviceChangeDelegate;
            UnhookKeyboard();
            m_PartialProvider?.Shutdown();
        }

        public void OnFocusChanged(bool focus)
        {
            if (!focus)
            {
                m_KeyButtonsState.Reset();
                m_EventModifiers.Reset();
                m_NavRepeatHelper.Reset();
                m_PendingTextCount = 0;
            }
            m_PartialProvider?.OnFocusChanged(focus);
        }

        public void Update()
        {
            if (!m_Initialized) return;
            SyncHookedKeyboard();

            var now = (DiscreteTime)Time.timeAsRational;

            // Update keyboard modifiers and key/text/IME events from InputSystem
            UpdateKeyboardEvents(now);
            FlushTextAndImeEvents(now);

            // Pointer dispatch: Touch > Pen > Mouse (highest active source mutes lower)
            bool touched = DispatchTouchEvents(now);
            bool penned = !touched && DispatchPenEvents(now);
            if (!touched && !penned)
                DispatchMouseEvents(now);
            else
                m_MouseState.LastPositionValid = false;

            DispatchNavigationEvents(now);
        }

        public bool RequestCurrentState(UnityEngine.InputForUI.Event.Type type)
        {
            var now = (DiscreteTime)Time.timeAsRational;
            switch (type)
            {
                case UnityEngine.InputForUI.Event.Type.KeyEvent:
                    DispatchEvent(UnityEngine.InputForUI.Event.From(new KeyEvent
                    {
                        type = KeyEvent.Type.State,
                        keyCode = KeyCode.None,
                        buttonsState = m_KeyButtonsState,
                        timestamp = now,
                        eventSource = EventSource.Keyboard,
                        playerId = kDefaultPlayerId,
                        eventModifiers = m_EventModifiers,
                    }));
                    return true;

                case UnityEngine.InputForUI.Event.Type.PointerEvent:
                    if (m_TouchState.LastPositionValid)
                        DispatchPointerState(now, in m_TouchState, EventSource.Touch);
                    if (m_PenState.LastPositionValid)
                        DispatchPointerState(now, in m_PenState, EventSource.Pen);
                    if (m_MouseState.LastPositionValid)
                        DispatchPointerState(now, in m_MouseState, EventSource.Mouse);
                    return m_TouchState.LastPositionValid || m_PenState.LastPositionValid || m_MouseState.LastPositionValid;

                case UnityEngine.InputForUI.Event.Type.IMECompositionEvent:
                    DispatchEvent(UnityEngine.InputForUI.Event.From(new UnityEngine.InputForUI.IMECompositionEvent
                    {
                        compositionString = m_CompositionString,
                        timestamp = now,
                        eventSource = EventSource.Keyboard,
                        playerId = kDefaultPlayerId,
                        eventModifiers = m_EventModifiers,
                    }));
                    return true;

                default:
                    return false;
            }
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Keyboard)
                SyncHookedKeyboard();
        }

        private void SyncHookedKeyboard()
        {
            var currentKb = Keyboard.current;
            if (ReferenceEquals(m_HookedKeyboard, currentKb)) return;
            UnhookKeyboard();
            m_HookedKeyboard = currentKb;
            if (m_HookedKeyboard != null)
            {
                m_HookedKeyboard.onTextInput += m_OnTextInputDelegate;
                m_HookedKeyboard.onIMECompositionChange += m_OnImeDelegate;
            }
        }

        private void UnhookKeyboard()
        {
            if (m_HookedKeyboard != null)
            {
                m_HookedKeyboard.onTextInput -= m_OnTextInputDelegate;
                m_HookedKeyboard.onIMECompositionChange -= m_OnImeDelegate;
                m_HookedKeyboard = null;
            }
        }

        private void OnTextInput(char c)
        {
            if (m_PendingTextCount < m_PendingText.Length)
                m_PendingText[m_PendingTextCount++] = c;
        }

        private void OnImeCompositionChanged(IMECompositionString comp)
        {
            string str = comp.ToString();
            if (!string.Equals(m_CompositionString, str, StringComparison.Ordinal))
            {
                m_CompositionString = str;
                m_CompositionDirty = true;
            }
        }

        private void UpdateKeyboardEvents(DiscreteTime now)
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.LeftShift, kb.leftShiftKey != null && kb.leftShiftKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.RightShift, kb.rightShiftKey != null && kb.rightShiftKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.LeftCtrl, kb.leftCtrlKey != null && kb.leftCtrlKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.RightCtrl, kb.rightCtrlKey != null && kb.rightCtrlKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.LeftAlt, kb.leftAltKey != null && kb.leftAltKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.RightAlt, kb.rightAltKey != null && kb.rightAltKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.LeftMeta, kb.leftMetaKey != null && kb.leftMetaKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.RightMeta, kb.rightMetaKey != null && kb.rightMetaKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.CapsLock, kb.capsLockKey != null && kb.capsLockKey.isPressed);
            m_EventModifiers.SetPressed(UIEventModifiers.Modifiers.Numlock, kb.numLockKey != null && kb.numLockKey.isPressed);

            var allKeys = kb.allKeys;
            for (int i = 0; i < allKeys.Count; i++)
            {
                var kc = allKeys[i];
                if (kc == null) continue;
                int keyIdx = (int)kc.keyCode;
                if ((uint)keyIdx >= (uint)s_KeyToKeyCode.Length) continue;
                var code = s_KeyToKeyCode[keyIdx];
                if (code == KeyCode.None) continue;

                bool prev = m_KeyButtonsState.IsPressed(code);
                bool curr = kc.isPressed;
                if (curr != prev)
                {
                    m_KeyButtonsState.SetPressed(code, curr);
                    DispatchEvent(UnityEngine.InputForUI.Event.From(new KeyEvent
                    {
                        type = curr ? KeyEvent.Type.KeyPressed : KeyEvent.Type.KeyReleased,
                        keyCode = code,
                        buttonsState = m_KeyButtonsState,
                        timestamp = now,
                        eventSource = EventSource.Keyboard,
                        playerId = kDefaultPlayerId,
                        eventModifiers = m_EventModifiers,
                    }));
                }
            }
        }

        private void FlushTextAndImeEvents(DiscreteTime now)
        {
            for (int i = 0; i < m_PendingTextCount; i++)
            {
                char ch = m_PendingText[i];
                if (TextInputEvent.ShouldBeProcessed(ch))
                {
                    DispatchEvent(UnityEngine.InputForUI.Event.From(new TextInputEvent
                    {
                        character = ch,
                        timestamp = now,
                        eventSource = EventSource.Keyboard,
                        playerId = kDefaultPlayerId,
                        eventModifiers = m_EventModifiers,
                    }));
                }
            }
            m_PendingTextCount = 0;

            if (m_CompositionDirty)
            {
                m_CompositionDirty = false;
                DispatchEvent(UnityEngine.InputForUI.Event.From(new UnityEngine.InputForUI.IMECompositionEvent
                {
                    compositionString = m_CompositionString,
                    timestamp = now,
                    eventSource = EventSource.Keyboard,
                    playerId = kDefaultPlayerId,
                    eventModifiers = m_EventModifiers,
                }));
            }
        }

        private int ResolveFingerIndex(int touchId)
        {
            for (int i = 0; i < m_TouchIdCount; i++)
                if (m_TouchIds[i] == touchId) return i;
            if (m_TouchIdCount < m_TouchIds.Length)
            {
                int idx = m_TouchIdCount++;
                m_TouchIds[idx] = touchId;
                return idx;
            }
            return 0;
        }

        private bool DispatchTouchEvents(DiscreteTime now)
        {
            var ts = Touchscreen.current;
            if (ts == null) return false;

            var touches = ts.touches;
            bool sent = false;
            bool allReleased = true;

            for (int i = 0; i < touches.Count; i++)
            {
                var t = touches[i];
                if (t == null) continue;
                var phase = t.phase.ReadValue();
                if (phase == TouchPhase.None || phase == TouchPhase.Stationary)
                {
                    if (phase == TouchPhase.Stationary) allReleased = false;
                    continue;
                }

                int fingerIndex = ResolveFingerIndex(t.touchId.ReadValue());
                int displayIndex = t.displayIndex != null ? t.displayIndex.ReadValue() : 0;
                Vector2 panelPos = ScreenBottomLeftToPanel(t.position.ReadValue(), displayIndex);
                Vector2 rawDelta = t.delta.ReadValue();
                Vector2 panelDelta = new Vector2(rawDelta.x, -rawDelta.y);

                PointerEvent.Type type = PointerEvent.Type.PointerMoved;
                PointerEvent.Button button = PointerEvent.Button.None;
                switch (phase)
                {
                    case TouchPhase.Began:
                        type = PointerEvent.Type.ButtonPressed;
                        button = PointerEvent.Button.Primary;
                        allReleased = false;
                        m_TouchState.OnButtonDown(now, button);
                        break;
                    case TouchPhase.Ended:
                        type = PointerEvent.Type.ButtonReleased;
                        button = PointerEvent.Button.Primary;
                        m_TouchState.OnButtonUp(now, button);
                        break;
                    case TouchPhase.Canceled:
                        type = PointerEvent.Type.TouchCanceled;
                        button = PointerEvent.Button.Primary;
                        m_TouchState.OnButtonUp(now, button);
                        break;
                    case TouchPhase.Moved:
                        allReleased = false;
                        break;
                }

                m_TouchState.OnMove(now, panelPos, displayIndex);
                DispatchEvent(UnityEngine.InputForUI.Event.From(new PointerEvent
                {
                    type = type,
                    pointerIndex = fingerIndex,
                    position = panelPos,
                    deltaPosition = panelDelta,
                    scroll = Vector2.zero,
                    displayIndex = displayIndex,
                    tilt = Vector2.zero,
                    twist = 0f,
                    pressure = t.pressure != null ? t.pressure.ReadValue() : 1f,
                    isInverted = false,
                    button = button,
                    buttonsState = m_TouchState.ButtonsState,
                    clickCount = m_TouchState.ClickCount,
                    timestamp = now,
                    eventSource = EventSource.Touch,
                    playerId = kDefaultPlayerId,
                    eventModifiers = m_EventModifiers,
                }));
                sent = true;
            }

            if (allReleased)
                m_TouchIdCount = 0;

            return sent;
        }

        private bool DispatchPenEvents(DiscreteTime now)
        {
            var pen = Pen.current;
            if (pen == null || !pen.wasUpdatedThisFrame) return false;

            int displayIndex = pen.displayIndex != null ? pen.displayIndex.ReadValue() : 0;
            Vector2 panelPos = ScreenBottomLeftToPanel(pen.position.ReadValue(), displayIndex);
            Vector2 delta = m_PenState.LastPositionValid ? panelPos - m_PenState.LastPosition : Vector2.zero;

            bool sent = false;
            if (!m_PenState.LastPositionValid || delta.sqrMagnitude >= kSmallestMovementSqrDist)
            {
                m_PenState.OnMove(now, panelPos, displayIndex);
                DispatchEvent(UnityEngine.InputForUI.Event.From(new PointerEvent
                {
                    type = PointerEvent.Type.PointerMoved,
                    pointerIndex = 0,
                    position = panelPos,
                    deltaPosition = delta,
                    scroll = Vector2.zero,
                    displayIndex = displayIndex,
                    tilt = pen.tilt != null ? pen.tilt.ReadValue() : Vector2.zero,
                    twist = pen.twist != null ? pen.twist.ReadValue() : 0f,
                    pressure = pen.pressure != null ? pen.pressure.ReadValue() : 0f,
                    isInverted = pen.eraser != null && pen.eraser.isPressed,
                    button = PointerEvent.Button.None,
                    buttonsState = m_PenState.ButtonsState,
                    clickCount = 0,
                    timestamp = now,
                    eventSource = EventSource.Pen,
                    playerId = kDefaultPlayerId,
                    eventModifiers = m_EventModifiers,
                }));
                sent = true;
            }

            if (pen.tip != null)
            {
                bool prev = m_PenState.ButtonsState.Get(PointerEvent.Button.Primary);
                bool curr = pen.tip.isPressed;
                if (curr != prev)
                {
                    m_PenState.OnButtonChange(now, PointerEvent.Button.Primary, prev, curr);
                    DispatchEvent(UnityEngine.InputForUI.Event.From(new PointerEvent
                    {
                        type = curr ? PointerEvent.Type.ButtonPressed : PointerEvent.Type.ButtonReleased,
                        pointerIndex = 0,
                        position = panelPos,
                        deltaPosition = Vector2.zero,
                        scroll = Vector2.zero,
                        displayIndex = displayIndex,
                        tilt = pen.tilt != null ? pen.tilt.ReadValue() : Vector2.zero,
                        twist = pen.twist != null ? pen.twist.ReadValue() : 0f,
                        pressure = pen.pressure != null ? pen.pressure.ReadValue() : 1f,
                        isInverted = pen.eraser != null && pen.eraser.isPressed,
                        button = PointerEvent.Button.Primary,
                        buttonsState = m_PenState.ButtonsState,
                        clickCount = m_PenState.ClickCount,
                        timestamp = now,
                        eventSource = EventSource.Pen,
                        playerId = kDefaultPlayerId,
                        eventModifiers = m_EventModifiers,
                    }));
                    sent = true;
                }
            }
            return sent;
        }

        private void DispatchMouseEvents(DiscreteTime now)
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            int displayIndex = mouse.displayIndex != null ? mouse.displayIndex.ReadValue() : 0;
            Vector2 panelPos = ScreenBottomLeftToPanel(mouse.position.ReadValue(), displayIndex);

            if (m_MouseState.LastPositionValid)
            {
                Vector2 delta = panelPos - m_MouseState.LastPosition;
                if (delta.sqrMagnitude >= kSmallestMovementSqrDist)
                {
                    m_MouseState.OnMove(now, panelPos, displayIndex);
                    DispatchEvent(UnityEngine.InputForUI.Event.From(new PointerEvent
                    {
                        type = PointerEvent.Type.PointerMoved,
                        pointerIndex = 0,
                        position = panelPos,
                        deltaPosition = delta,
                        scroll = Vector2.zero,
                        displayIndex = displayIndex,
                        tilt = Vector2.zero,
                        twist = 0f,
                        pressure = 0f,
                        isInverted = false,
                        button = PointerEvent.Button.None,
                        buttonsState = m_MouseState.ButtonsState,
                        clickCount = 0,
                        timestamp = now,
                        eventSource = EventSource.Mouse,
                        playerId = kDefaultPlayerId,
                        eventModifiers = m_EventModifiers,
                    }));
                }
            }
            else
            {
                m_MouseState.OnMove(now, panelPos, displayIndex);
            }

            DispatchMouseButton(now, PointerEvent.Button.MouseLeft, mouse.leftButton != null && mouse.leftButton.isPressed);
            DispatchMouseButton(now, PointerEvent.Button.MouseRight, mouse.rightButton != null && mouse.rightButton.isPressed);
            DispatchMouseButton(now, PointerEvent.Button.MouseMiddle, mouse.middleButton != null && mouse.middleButton.isPressed);
            DispatchMouseButton(now, PointerEvent.Button.MouseForward, mouse.forwardButton != null && mouse.forwardButton.isPressed);
            DispatchMouseButton(now, PointerEvent.Button.MouseBack, mouse.backButton != null && mouse.backButton.isPressed);

            if (mouse.scroll != null)
            {
                Vector2 scroll = mouse.scroll.ReadValue();
                if (scroll.sqrMagnitude >= kSmallestMovementSqrDist)
                {
                    scroll.x *= kScrollScale;
                    scroll.y *= -kScrollScale;
                    DispatchEvent(UnityEngine.InputForUI.Event.From(new PointerEvent
                    {
                        type = PointerEvent.Type.Scroll,
                        pointerIndex = 0,
                        position = m_MouseState.LastPosition,
                        deltaPosition = Vector2.zero,
                        scroll = scroll,
                        displayIndex = m_MouseState.LastDisplayIndex,
                        tilt = Vector2.zero,
                        twist = 0f,
                        pressure = 0f,
                        isInverted = false,
                        button = PointerEvent.Button.None,
                        buttonsState = m_MouseState.ButtonsState,
                        clickCount = 0,
                        timestamp = now,
                        eventSource = EventSource.Mouse,
                        playerId = kDefaultPlayerId,
                        eventModifiers = m_EventModifiers,
                    }));
                }
            }
        }

        private void DispatchMouseButton(DiscreteTime now, PointerEvent.Button button, bool currentDown)
        {
            bool prevDown = m_MouseState.ButtonsState.Get(button);
            if (currentDown == prevDown) return;

            m_MouseState.OnButtonChange(now, button, prevDown, currentDown);
            DispatchEvent(UnityEngine.InputForUI.Event.From(new PointerEvent
            {
                type = currentDown ? PointerEvent.Type.ButtonPressed : PointerEvent.Type.ButtonReleased,
                pointerIndex = 0,
                position = m_MouseState.LastPosition,
                deltaPosition = Vector2.zero,
                scroll = Vector2.zero,
                displayIndex = m_MouseState.LastDisplayIndex,
                tilt = Vector2.zero,
                twist = 0f,
                pressure = 0f,
                isInverted = false,
                button = button,
                buttonsState = m_MouseState.ButtonsState,
                clickCount = m_MouseState.ClickCount,
                timestamp = now,
                eventSource = EventSource.Mouse,
                playerId = kDefaultPlayerId,
                eventModifiers = m_EventModifiers,
            }));
        }

        private void DispatchPointerState(DiscreteTime now, in UIPointerState state, EventSource source)
        {
            DispatchEvent(UnityEngine.InputForUI.Event.From(new PointerEvent
            {
                type = PointerEvent.Type.State,
                pointerIndex = 0,
                position = state.LastPosition,
                deltaPosition = Vector2.zero,
                scroll = Vector2.zero,
                displayIndex = state.LastDisplayIndex,
                tilt = Vector2.zero,
                twist = 0f,
                pressure = 0f,
                isInverted = false,
                button = PointerEvent.Button.None,
                buttonsState = state.ButtonsState,
                clickCount = 0,
                timestamp = now,
                eventSource = source,
                playerId = kDefaultPlayerId,
                eventModifiers = m_EventModifiers,
            }));
        }

        private void DispatchNavigationEvents(DiscreteTime now)
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            Vector2 move = Vector2.zero;
            bool axisButtonJustPressed = false;
            EventSource source = EventSource.Unspecified;

            if (kb != null)
            {
                if (kb.leftArrowKey != null && kb.leftArrowKey.isPressed) { move.x -= 1f; source = EventSource.Keyboard; if (kb.leftArrowKey.wasPressedThisFrame) axisButtonJustPressed = true; }
                if (kb.rightArrowKey != null && kb.rightArrowKey.isPressed) { move.x += 1f; source = EventSource.Keyboard; if (kb.rightArrowKey.wasPressedThisFrame) axisButtonJustPressed = true; }
                if (kb.upArrowKey != null && kb.upArrowKey.isPressed) { move.y += 1f; source = EventSource.Keyboard; if (kb.upArrowKey.wasPressedThisFrame) axisButtonJustPressed = true; }
                if (kb.downArrowKey != null && kb.downArrowKey.isPressed) { move.y -= 1f; source = EventSource.Keyboard; if (kb.downArrowKey.wasPressedThisFrame) axisButtonJustPressed = true; }
            }
            if (move.sqrMagnitude < 0.01f && pad != null)
            {
                Vector2 dpad = pad.dpad != null ? pad.dpad.ReadValue() : Vector2.zero;
                Vector2 stick = pad.leftStick != null ? pad.leftStick.ReadValue() : Vector2.zero;
                move = dpad.sqrMagnitude > stick.sqrMagnitude ? dpad : stick;
                if (move.sqrMagnitude >= 0.01f) source = EventSource.Gamepad;
            }

            var dir = NavigationEvent.DetermineMoveDirection(move);
            if (dir == NavigationEvent.Direction.None)
            {
                m_NavRepeatHelper.Reset();
            }
            else if (m_NavRepeatHelper.ShouldSendMoveEvent(now, dir, axisButtonJustPressed))
            {
                DispatchEvent(UnityEngine.InputForUI.Event.From(new NavigationEvent
                {
                    type = NavigationEvent.Type.Move,
                    direction = dir,
                    timestamp = now,
                    eventSource = source,
                    playerId = kDefaultPlayerId,
                    eventModifiers = m_EventModifiers,
                }));
            }

            bool tabDown = kb != null && kb.tabKey != null && kb.tabKey.isPressed;
            if (tabDown && !m_PrevTabDown)
            {
                DispatchEvent(UnityEngine.InputForUI.Event.From(new NavigationEvent
                {
                    type = NavigationEvent.Type.Move,
                    direction = m_EventModifiers.isShiftPressed ? NavigationEvent.Direction.Previous : NavigationEvent.Direction.Next,
                    timestamp = now,
                    eventSource = EventSource.Keyboard,
                    playerId = kDefaultPlayerId,
                    eventModifiers = m_EventModifiers,
                }));
            }
            m_PrevTabDown = tabDown;

            bool kbSubmit = kb != null && ((kb.enterKey != null && kb.enterKey.isPressed) || (kb.numpadEnterKey != null && kb.numpadEnterKey.isPressed));
            bool padSubmit = pad != null && pad.buttonSouth != null && pad.buttonSouth.isPressed;
            bool submitDown = kbSubmit || padSubmit;
            if (submitDown && !m_PrevSubmitDown)
            {
                DispatchEvent(UnityEngine.InputForUI.Event.From(new NavigationEvent
                {
                    type = NavigationEvent.Type.Submit,
                    direction = NavigationEvent.Direction.None,
                    timestamp = now,
                    eventSource = kbSubmit ? EventSource.Keyboard : EventSource.Gamepad,
                    playerId = kDefaultPlayerId,
                    eventModifiers = m_EventModifiers,
                }));
            }
            m_PrevSubmitDown = submitDown;

            bool kbCancel = kb != null && kb.escapeKey != null && kb.escapeKey.isPressed;
            bool padCancel = pad != null && pad.buttonEast != null && pad.buttonEast.isPressed;
            bool cancelDown = kbCancel || padCancel;
            if (cancelDown && !m_PrevCancelDown)
            {
                DispatchEvent(UnityEngine.InputForUI.Event.From(new NavigationEvent
                {
                    type = NavigationEvent.Type.Cancel,
                    direction = NavigationEvent.Direction.None,
                    timestamp = now,
                    eventSource = kbCancel ? EventSource.Keyboard : EventSource.Gamepad,
                    playerId = kDefaultPlayerId,
                    eventModifiers = m_EventModifiers,
                }));
            }
            m_PrevCancelDown = cancelDown;
        }

        private static KeyCode[] BuildKeyToKeyCodeTable()
        {
            var t = new KeyCode[128];
            t[(int)Key.Space] = KeyCode.Space;
            t[(int)Key.Enter] = KeyCode.Return;
            t[(int)Key.Tab] = KeyCode.Tab;
            t[(int)Key.Backquote] = KeyCode.BackQuote;
            t[(int)Key.Quote] = KeyCode.Quote;
            t[(int)Key.Semicolon] = KeyCode.Semicolon;
            t[(int)Key.Comma] = KeyCode.Comma;
            t[(int)Key.Period] = KeyCode.Period;
            t[(int)Key.Slash] = KeyCode.Slash;
            t[(int)Key.Backslash] = KeyCode.Backslash;
            t[(int)Key.LeftBracket] = KeyCode.LeftBracket;
            t[(int)Key.RightBracket] = KeyCode.RightBracket;
            t[(int)Key.Minus] = KeyCode.Minus;
            t[(int)Key.Equals] = KeyCode.Equals;
            for (int i = 0; i < 26; i++) t[(int)Key.A + i] = KeyCode.A + i;
            t[(int)Key.Digit1] = KeyCode.Alpha1; t[(int)Key.Digit2] = KeyCode.Alpha2;
            t[(int)Key.Digit3] = KeyCode.Alpha3; t[(int)Key.Digit4] = KeyCode.Alpha4;
            t[(int)Key.Digit5] = KeyCode.Alpha5; t[(int)Key.Digit6] = KeyCode.Alpha6;
            t[(int)Key.Digit7] = KeyCode.Alpha7; t[(int)Key.Digit8] = KeyCode.Alpha8;
            t[(int)Key.Digit9] = KeyCode.Alpha9; t[(int)Key.Digit0] = KeyCode.Alpha0;
            t[(int)Key.LeftShift] = KeyCode.LeftShift; t[(int)Key.RightShift] = KeyCode.RightShift;
            t[(int)Key.LeftAlt] = KeyCode.LeftAlt; t[(int)Key.RightAlt] = KeyCode.RightAlt;
            t[(int)Key.LeftCtrl] = KeyCode.LeftControl; t[(int)Key.RightCtrl] = KeyCode.RightControl;
            t[(int)Key.LeftMeta] = KeyCode.LeftMeta; t[(int)Key.RightMeta] = KeyCode.RightMeta;
            t[(int)Key.ContextMenu] = KeyCode.Menu;
            t[(int)Key.Escape] = KeyCode.Escape;
            t[(int)Key.LeftArrow] = KeyCode.LeftArrow; t[(int)Key.RightArrow] = KeyCode.RightArrow;
            t[(int)Key.UpArrow] = KeyCode.UpArrow; t[(int)Key.DownArrow] = KeyCode.DownArrow;
            t[(int)Key.Backspace] = KeyCode.Backspace;
            t[(int)Key.PageDown] = KeyCode.PageDown; t[(int)Key.PageUp] = KeyCode.PageUp;
            t[(int)Key.Home] = KeyCode.Home; t[(int)Key.End] = KeyCode.End;
            t[(int)Key.Insert] = KeyCode.Insert; t[(int)Key.Delete] = KeyCode.Delete;
            t[(int)Key.CapsLock] = KeyCode.CapsLock; t[(int)Key.NumLock] = KeyCode.Numlock;
            t[(int)Key.PrintScreen] = KeyCode.Print; t[(int)Key.ScrollLock] = KeyCode.ScrollLock;
            t[(int)Key.Pause] = KeyCode.Pause;
            t[(int)Key.NumpadEnter] = KeyCode.KeypadEnter;
            t[(int)Key.NumpadDivide] = KeyCode.KeypadDivide; t[(int)Key.NumpadMultiply] = KeyCode.KeypadMultiply;
            t[(int)Key.NumpadPlus] = KeyCode.KeypadPlus; t[(int)Key.NumpadMinus] = KeyCode.KeypadMinus;
            t[(int)Key.NumpadPeriod] = KeyCode.KeypadPeriod; t[(int)Key.NumpadEquals] = KeyCode.KeypadEquals;
            for (int i = 0; i < 10; i++) t[(int)Key.Numpad0 + i] = KeyCode.Keypad0 + i;
            for (int i = 0; i < 12; i++) t[(int)Key.F1 + i] = KeyCode.F1 + i;
            t[(int)Key.F13] = KeyCode.F13;
            t[(int)Key.F14] = KeyCode.F14;
            t[(int)Key.F15] = KeyCode.F15;
            return t;
        }
    }
}
