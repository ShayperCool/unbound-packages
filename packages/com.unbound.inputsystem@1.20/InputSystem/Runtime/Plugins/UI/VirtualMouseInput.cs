// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
#if UNITY_INPUT_SYSTEM_ENABLE_UI
using System;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace UnityEngine.InputSystem.UI
{
    public unsafe partial class VirtualMouseInput : MonoBehaviour
    {
        [SerializeField] internal CursorMode m_CursorMode;
        [SerializeField] internal Graphic m_CursorGraphic;
        [SerializeField] internal RectTransform m_CursorTransform;
        [SerializeField] internal float m_CursorSpeed = 400f;
        [SerializeField] internal float m_ScrollSpeed = 45f;
        [SerializeField] internal InputActionProperty m_StickAction;
        [SerializeField] internal InputActionProperty m_LeftButtonAction;
        [SerializeField] internal InputActionProperty m_MiddleButtonAction;
        [SerializeField] internal InputActionProperty m_RightButtonAction;
        [SerializeField] internal InputActionProperty m_ForwardButtonAction;
        [SerializeField] internal InputActionProperty m_BackButtonAction;
        [SerializeField] internal InputActionProperty m_ScrollWheelAction;

        private Mouse m_VirtualMouse;
        private Action m_AfterUpdateDelegate;
        private double m_LastTime;
        private Vector2 m_LastStickValue;
        private ushort m_LastButtons;

        public Mouse virtualMouse => m_VirtualMouse;
        public RectTransform cursorTransform { get => m_CursorTransform; set => m_CursorTransform = value; }
        public float cursorSpeed { get => m_CursorSpeed; set => m_CursorSpeed = value; }
        public CursorMode cursorMode { get => m_CursorMode; set => m_CursorMode = value; }
        public Graphic cursorGraphic { get => m_CursorGraphic; set => m_CursorGraphic = value; }
        public float scrollSpeed { get => m_ScrollSpeed; set => m_ScrollSpeed = value; }
        public InputActionProperty stickAction { get => m_StickAction; set => m_StickAction = value; }
        public InputActionProperty leftButtonAction { get => m_LeftButtonAction; set => m_LeftButtonAction = value; }
        public InputActionProperty middleButtonAction { get => m_MiddleButtonAction; set => m_MiddleButtonAction = value; }
        public InputActionProperty rightButtonAction { get => m_RightButtonAction; set => m_RightButtonAction = value; }
        public InputActionProperty forwardButtonAction { get => m_ForwardButtonAction; set => m_ForwardButtonAction = value; }
        public InputActionProperty backButtonAction { get => m_BackButtonAction; set => m_BackButtonAction = value; }
        public InputActionProperty scrollWheelAction { get => m_ScrollWheelAction; set => m_ScrollWheelAction = value; }

        public VirtualMouseInput()
        {
            m_AfterUpdateDelegate = OnAfterInputUpdate;
        }

        protected void OnEnable()
        {
            if (m_VirtualMouse == null || !m_VirtualMouse.added)
                m_VirtualMouse = InputSystem.AddDevice<Mouse>("VirtualMouse");

            m_StickAction.action?.Enable();
            m_LeftButtonAction.action?.Enable();
            m_MiddleButtonAction.action?.Enable();
            m_RightButtonAction.action?.Enable();
            m_ForwardButtonAction.action?.Enable();
            m_BackButtonAction.action?.Enable();
            m_ScrollWheelAction.action?.Enable();

            Vector2 initialPos = m_CursorTransform != null
                ? (Vector2)m_CursorTransform.anchoredPosition
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var initState = new MouseState { position = initialPos };
            InputState.Change(m_VirtualMouse.position, initialPos);
            m_LastTime = InputState.currentTime;
            m_LastButtons = 0;

            if (m_CursorGraphic != null)
                m_CursorGraphic.enabled = m_CursorMode == CursorMode.SoftwareCursor;

            InputSystem.onAfterUpdate += m_AfterUpdateDelegate;
        }

        protected void OnDisable()
        {
            InputSystem.onAfterUpdate -= m_AfterUpdateDelegate;
            if (m_VirtualMouse != null && m_VirtualMouse.added)
                InputSystem.RemoveDevice(m_VirtualMouse);
            m_VirtualMouse = null;
        }

        private void OnAfterInputUpdate()
        {
            if (m_VirtualMouse == null || !m_VirtualMouse.added)
                return;

            double now = InputState.currentTime;
            float dt = m_LastTime > 0.0 ? (float)Math.Max(0.0, now - m_LastTime) : Time.unscaledDeltaTime;
            if (dt <= 0f) dt = Time.unscaledDeltaTime;
            m_LastTime = now;

            Vector2 stick = m_StickAction.action != null ? m_StickAction.action.ReadValue<Vector2>() : Vector2.zero;
            Vector2 delta = stick * (m_CursorSpeed * dt);
            Vector2 currentPos = m_VirtualMouse.position.ReadValue();
            Vector2 newPos = currentPos + delta;
            if (Screen.width > 0 && Screen.height > 0)
            {
                newPos.x = Mathf.Clamp(newPos.x, 0f, Screen.width);
                newPos.y = Mathf.Clamp(newPos.y, 0f, Screen.height);
            }

            Vector2 scroll = m_ScrollWheelAction.action != null
                ? m_ScrollWheelAction.action.ReadValue<Vector2>() * (m_ScrollSpeed * dt)
                : Vector2.zero;

            ushort buttons = 0;
            if (m_LeftButtonAction.action != null && m_LeftButtonAction.action.IsPressed()) buttons |= 1 << (int)MouseButton.Left;
            if (m_RightButtonAction.action != null && m_RightButtonAction.action.IsPressed()) buttons |= 1 << (int)MouseButton.Right;
            if (m_MiddleButtonAction.action != null && m_MiddleButtonAction.action.IsPressed()) buttons |= 1 << (int)MouseButton.Middle;
            if (m_ForwardButtonAction.action != null && m_ForwardButtonAction.action.IsPressed()) buttons |= 1 << (int)MouseButton.Forward;
            if (m_BackButtonAction.action != null && m_BackButtonAction.action.IsPressed()) buttons |= 1 << (int)MouseButton.Back;

            bool moved = delta.sqrMagnitude > 1e-6f;
            bool scrolled = scroll.sqrMagnitude > 1e-6f;
            bool buttonsChanged = buttons != m_LastButtons;

            if (moved || scrolled || buttonsChanged)
            {
                m_LastButtons = buttons;
                m_LastStickValue = stick;

                var state = new MouseState
                {
                    position = newPos,
                    delta = delta,
                    scroll = scroll,
                    buttons = buttons,
                };
                InputSystem.QueueStateEvent(m_VirtualMouse, state);

                if (m_CursorMode == CursorMode.HardwareCursorIfAvailable && Mouse.current != null && Mouse.current != m_VirtualMouse)
                {
                    Mouse.current.WarpCursorPosition(newPos);
                }
                else if (m_CursorTransform != null)
                {
                    m_CursorTransform.anchoredPosition = newPos;
                }
            }
        }

        public enum CursorMode
        {
            SoftwareCursor = 0,
            HardwareCursorIfAvailable = 1,
        }
    }
}
#endif
