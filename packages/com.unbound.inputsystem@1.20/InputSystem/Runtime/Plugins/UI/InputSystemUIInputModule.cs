// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
#if UNITY_INPUT_SYSTEM_ENABLE_UI
using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

namespace UnityEngine.InputSystem.UI
{
    public unsafe partial class InputSystemUIInputModule : BaseInputModule
    {
        [FormerlySerializedAs("m_RepeatDelay")]
        [SerializeField] internal float m_MoveRepeatDelay = 0.5f;
        [FormerlySerializedAs("m_RepeatRate")]
        [SerializeField] internal float m_MoveRepeatRate = 0.1f;
        [SerializeField] internal Transform m_XRTrackingOrigin;
        [SerializeField] internal InputActionAsset m_ActionsAsset;
        [SerializeField] internal InputActionReference m_PointAction;
        [SerializeField] internal InputActionReference m_MoveAction;
        [SerializeField] internal InputActionReference m_SubmitAction;
        [SerializeField] internal InputActionReference m_CancelAction;
        [SerializeField] internal InputActionReference m_LeftClickAction;
        [SerializeField] internal InputActionReference m_MiddleClickAction;
        [SerializeField] internal InputActionReference m_RightClickAction;
        [SerializeField] internal InputActionReference m_ScrollWheelAction;
        [SerializeField] internal InputActionReference m_TrackedDevicePositionAction;
        [SerializeField] internal InputActionReference m_TrackedDeviceOrientationAction;
        [SerializeField] internal bool m_DeselectOnBackgroundClick = true;
        [SerializeField] internal UIPointerBehavior m_PointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;
        [SerializeField] internal CursorLockBehavior m_CursorLockBehavior = CursorLockBehavior.OutsideScreen;
        [SerializeField] internal float m_ScrollDeltaPerTick = 6f;

        private float m_TrackedDeviceDragThresholdMultiplier = 2f;
        private InputActionReference m_TrackedDeviceSelectAction;

        private bool m_ActionsHooked;
        private InputActionAsset m_OwnedDefaultAsset;
        private readonly List<InputActionReference> m_OwnedDefaultRefs = new List<InputActionReference>();

        // Reusable event data & raycast cache (zero steady-state GC, isolated per button and per touch!)
        private ExtendedPointerEventData m_PointerData;
        private ExtendedPointerEventData m_RightPointerData;
        private ExtendedPointerEventData m_MiddlePointerData;
        private ExtendedPointerEventData[] m_TouchPointerData;
        private int[] m_TouchPointerIds;
        private bool[] m_TouchDownStates;
        private AxisEventData m_AxisEventData;
        private BaseEventData m_BaseEventData;
        private bool m_HasPointerPosition;
        private Vector2 m_PointerPosition;
        private InputDevice m_LastPointerDevice;
        private InputControl m_LastPointerControl;
        private int m_LastPointerDeviceId = -1;
        private UIPointerType m_LastPointerType = UIPointerType.MouseOrPen;
        private Vector2 m_ScrollDelta;
        private Vector2 m_MoveVector;
        private MoveDirection m_LastMoveDirection = MoveDirection.None;
        private float m_NextMoveRepeatTime;
        private int m_ConsecutiveMoveCount;

        private bool m_LeftDown;
        private bool m_LeftPressedThisFrame;
        private bool m_LeftReleasedThisFrame;
        private bool m_MiddleDown;
        private bool m_MiddlePressedThisFrame;
        private bool m_MiddleReleasedThisFrame;
        private bool m_RightDown;
        private bool m_RightPressedThisFrame;
        private bool m_RightReleasedThisFrame;
        private bool m_SubmitPressedThisFrame;
        private bool m_CancelPressedThisFrame;

        private Vector3 m_TrackedPosition;
        private Quaternion m_TrackedOrientation = Quaternion.identity;

        private RaycastResult m_LastRaycast;

        // Cached callback delegates (zero alloc)
        private Action<InputAction.CallbackContext> m_OnPointDelegate;
        private Action<InputAction.CallbackContext> m_OnMoveDelegate;
        private Action<InputAction.CallbackContext> m_OnLeftClickDelegate;
        private Action<InputAction.CallbackContext> m_OnMiddleClickDelegate;
        private Action<InputAction.CallbackContext> m_OnRightClickDelegate;
        private Action<InputAction.CallbackContext> m_OnScrollDelegate;
        private Action<InputAction.CallbackContext> m_OnSubmitDelegate;
        private Action<InputAction.CallbackContext> m_OnCancelDelegate;
        private Action<InputAction.CallbackContext> m_OnTrackedPosDelegate;
        private Action<InputAction.CallbackContext> m_OnTrackedOrientDelegate;

        public InputSystemUIInputModule()
        {
            m_OnPointDelegate = OnPointCallback;
            m_OnMoveDelegate = OnMoveCallback;
            m_OnLeftClickDelegate = OnLeftClickCallback;
            m_OnMiddleClickDelegate = OnMiddleClickCallback;
            m_OnRightClickDelegate = OnRightClickCallback;
            m_OnScrollDelegate = OnScrollCallback;
            m_OnSubmitDelegate = OnSubmitCallback;
            m_OnCancelDelegate = OnCancelCallback;
            m_OnTrackedPosDelegate = OnTrackedPositionCallback;
            m_OnTrackedOrientDelegate = OnTrackedOrientationCallback;
        }

        public bool deselectOnBackgroundClick
        {
            get => m_DeselectOnBackgroundClick;
            set => m_DeselectOnBackgroundClick = value;
        }

        public UIPointerBehavior pointerBehavior
        {
            get => m_PointerBehavior;
            set => m_PointerBehavior = value;
        }

        public CursorLockBehavior cursorLockBehavior
        {
            get => m_CursorLockBehavior;
            set => m_CursorLockBehavior = value;
        }

        public Transform xrTrackingOrigin
        {
            get => m_XRTrackingOrigin;
            set => m_XRTrackingOrigin = value;
        }

        public float trackedDeviceDragThresholdMultiplier
        {
            get => m_TrackedDeviceDragThresholdMultiplier;
            set => m_TrackedDeviceDragThresholdMultiplier = value;
        }

        public float moveRepeatDelay
        {
            get => m_MoveRepeatDelay;
            set => m_MoveRepeatDelay = value;
        }

        public float moveRepeatRate
        {
            get => m_MoveRepeatRate;
            set => m_MoveRepeatRate = value;
        }

        public float repeatDelay
        {
            get => m_MoveRepeatDelay;
            set => m_MoveRepeatDelay = value;
        }

        public float repeatRate
        {
            get => m_MoveRepeatRate;
            set => m_MoveRepeatRate = value;
        }

        public float scrollDeltaPerTick
        {
            get => m_ScrollDeltaPerTick;
            set => m_ScrollDeltaPerTick = value;
        }

        public InputActionAsset actionsAsset
        {
            get => m_ActionsAsset;
            set
            {
                if (m_ActionsAsset == value) return;
                UnhookActions();
                m_ActionsAsset = value;
                if (isActiveAndEnabled)
                    HookActions();
            }
        }

        public InputActionReference point
        {
            get => m_PointAction;
            set => SwapAction(ref m_PointAction, value, m_OnPointDelegate);
        }

        public InputActionReference move
        {
            get => m_MoveAction;
            set => SwapAction(ref m_MoveAction, value, m_OnMoveDelegate);
        }

        public InputActionReference submit
        {
            get => m_SubmitAction;
            set => SwapAction(ref m_SubmitAction, value, m_OnSubmitDelegate);
        }

        public InputActionReference cancel
        {
            get => m_CancelAction;
            set => SwapAction(ref m_CancelAction, value, m_OnCancelDelegate);
        }

        public InputActionReference leftClick
        {
            get => m_LeftClickAction;
            set => SwapAction(ref m_LeftClickAction, value, m_OnLeftClickDelegate);
        }

        public InputActionReference middleClick
        {
            get => m_MiddleClickAction;
            set => SwapAction(ref m_MiddleClickAction, value, m_OnMiddleClickDelegate);
        }

        public InputActionReference rightClick
        {
            get => m_RightClickAction;
            set => SwapAction(ref m_RightClickAction, value, m_OnRightClickDelegate);
        }

        public InputActionReference scrollWheel
        {
            get => m_ScrollWheelAction;
            set => SwapAction(ref m_ScrollWheelAction, value, m_OnScrollDelegate);
        }

        public InputActionReference trackedDevicePosition
        {
            get => m_TrackedDevicePositionAction;
            set => SwapAction(ref m_TrackedDevicePositionAction, value, m_OnTrackedPosDelegate);
        }

        public InputActionReference trackedDeviceOrientation
        {
            get => m_TrackedDeviceOrientationAction;
            set => SwapAction(ref m_TrackedDeviceOrientationAction, value, m_OnTrackedOrientDelegate);
        }

        public InputActionReference trackedDeviceSelect
        {
            get => m_TrackedDeviceSelectAction;
            set => m_TrackedDeviceSelectAction = value;
        }

        protected override void Awake()
        {
            base.Awake();
        }

        protected override void Reset()
        {
            base.Reset();
            m_MoveRepeatDelay = 0.5f;
            m_MoveRepeatRate = 0.1f;
            m_DeselectOnBackgroundClick = true;
            m_ScrollDeltaPerTick = 6f;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            HookActions();
            EnableAllActions();
        }

        protected override void OnDisable()
        {
            DisableAllActions();
            UnhookActions();
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            DisableAllActions();
            UnhookActions();
            DestroyOwnedDefaults();
            base.OnDestroy();
        }

        public override void ActivateModule()
        {
            base.ActivateModule();
            var toSelect = eventSystem.currentSelectedGameObject;
            if (toSelect == null)
                toSelect = eventSystem.firstSelectedGameObject;
            if (toSelect != null)
                eventSystem.SetSelectedGameObject(toSelect, GetBaseEventData());
        }

        public void AssignDefaultActions()
        {
            UnhookActions();
            DestroyOwnedDefaults();

            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "DefaultUIActions";
            var map = asset.AddActionMap("UI");

            var navAct = map.AddAction("Navigate", InputActionType.PassThrough);
            navAct.expectedControlType = "Vector2";
            navAct.AddBinding("<Gamepad>/leftStick");
            navAct.AddBinding("<Gamepad>/rightStick");
            navAct.AddBinding("<Gamepad>/dpad");
            navAct.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/w")
                .With("down", "<Keyboard>/s")
                .With("left", "<Keyboard>/a")
                .With("right", "<Keyboard>/d");
            navAct.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/upArrow")
                .With("down", "<Keyboard>/downArrow")
                .With("left", "<Keyboard>/leftArrow")
                .With("right", "<Keyboard>/rightArrow");

            var submitAct = map.AddAction("Submit", InputActionType.Button);
            submitAct.AddBinding("<Keyboard>/enter");
            submitAct.AddBinding("<Keyboard>/numpadEnter");
            submitAct.AddBinding("<Keyboard>/space");
            submitAct.AddBinding("<Gamepad>/buttonSouth");

            var cancelAct = map.AddAction("Cancel", InputActionType.Button);
            cancelAct.AddBinding("<Keyboard>/escape");
            cancelAct.AddBinding("<Gamepad>/buttonEast");

            var pointAct = map.AddAction("Point", InputActionType.PassThrough);
            pointAct.expectedControlType = "Vector2";
            pointAct.AddBinding("<Mouse>/position");
            pointAct.AddBinding("<Pen>/position");
            pointAct.AddBinding("<Touchscreen>/touch*/position");

            var clickAct = map.AddAction("Click", InputActionType.PassThrough);
            clickAct.expectedControlType = "Button";
            clickAct.AddBinding("<Mouse>/leftButton");
            clickAct.AddBinding("<Pen>/tip");
            clickAct.AddBinding("<Touchscreen>/touch*/press");

            var rightClickAct = map.AddAction("RightClick", InputActionType.PassThrough);
            rightClickAct.expectedControlType = "Button";
            rightClickAct.AddBinding("<Mouse>/rightButton");

            var middleClickAct = map.AddAction("MiddleClick", InputActionType.PassThrough);
            middleClickAct.expectedControlType = "Button";
            middleClickAct.AddBinding("<Mouse>/middleButton");

            var scrollAct = map.AddAction("ScrollWheel", InputActionType.PassThrough);
            scrollAct.expectedControlType = "Vector2";
            scrollAct.AddBinding("<Mouse>/scroll");

            var trackedPosAct = map.AddAction("TrackedDevicePosition", InputActionType.PassThrough);
            trackedPosAct.expectedControlType = "Vector3";
            trackedPosAct.AddBinding("<XRController>/devicePosition");

            var trackedRotAct = map.AddAction("TrackedDeviceOrientation", InputActionType.PassThrough);
            trackedRotAct.expectedControlType = "Quaternion";
            trackedRotAct.AddBinding("<XRController>/deviceRotation");

            m_OwnedDefaultAsset = asset;
            m_ActionsAsset = asset;
            m_MoveAction = CreateOwnedRef(navAct);
            m_SubmitAction = CreateOwnedRef(submitAct);
            m_CancelAction = CreateOwnedRef(cancelAct);
            m_PointAction = CreateOwnedRef(pointAct);
            m_LeftClickAction = CreateOwnedRef(clickAct);
            m_RightClickAction = CreateOwnedRef(rightClickAct);
            m_MiddleClickAction = CreateOwnedRef(middleClickAct);
            m_ScrollWheelAction = CreateOwnedRef(scrollAct);
            m_TrackedDevicePositionAction = CreateOwnedRef(trackedPosAct);
            m_TrackedDeviceOrientationAction = CreateOwnedRef(trackedRotAct);

            if (isActiveAndEnabled)
            {
                HookActions();
                EnableAllActions();
            }
        }

        public void UnassignActions()
        {
            DisableAllActions();
            UnhookActions();
            m_ActionsAsset = null;
            m_PointAction = null;
            m_MoveAction = null;
            m_SubmitAction = null;
            m_CancelAction = null;
            m_LeftClickAction = null;
            m_MiddleClickAction = null;
            m_RightClickAction = null;
            m_ScrollWheelAction = null;
            m_TrackedDevicePositionAction = null;
            m_TrackedDeviceOrientationAction = null;
            DestroyOwnedDefaults();
        }

        private InputActionReference CreateOwnedRef(InputAction action)
        {
            var r = InputActionReference.Create(action);
            m_OwnedDefaultRefs.Add(r);
            return r;
        }

        private void DestroyOwnedDefaults()
        {
            for (int i = 0; i < m_OwnedDefaultRefs.Count; i++)
            {
                if (m_OwnedDefaultRefs[i] != null)
                {
                    if (Application.isPlaying) Destroy(m_OwnedDefaultRefs[i]);
                    else DestroyImmediate(m_OwnedDefaultRefs[i]);
                }
            }
            m_OwnedDefaultRefs.Clear();

            if (m_OwnedDefaultAsset != null)
            {
                if (Application.isPlaying) Destroy(m_OwnedDefaultAsset);
                else DestroyImmediate(m_OwnedDefaultAsset);
                m_OwnedDefaultAsset = null;
            }
        }

        private void SwapAction(ref InputActionReference field, InputActionReference newVal, Action<InputAction.CallbackContext> callback)
        {
            if (field == newVal) return;
            if (m_ActionsHooked)
                UnhookSingle(field, callback);
            field = newVal;
            if (m_ActionsHooked)
            {
                HookSingle(field, callback);
                field?.action?.Enable();
            }
        }

        private static void HookSingle(InputActionReference actionRef, Action<InputAction.CallbackContext> cb)
        {
            var act = actionRef != null ? actionRef.action : null;
            if (act == null || cb == null) return;
            act.performed += cb;
            act.canceled += cb;
        }

        private static void UnhookSingle(InputActionReference actionRef, Action<InputAction.CallbackContext> cb)
        {
            var act = actionRef != null ? actionRef.action : null;
            if (act == null || cb == null) return;
            act.performed -= cb;
            act.canceled -= cb;
        }

        private void HookActions()
        {
            if (m_ActionsHooked) return;
            m_ActionsHooked = true;
            HookSingle(m_PointAction, m_OnPointDelegate);
            HookSingle(m_MoveAction, m_OnMoveDelegate);
            HookSingle(m_LeftClickAction, m_OnLeftClickDelegate);
            HookSingle(m_MiddleClickAction, m_OnMiddleClickDelegate);
            HookSingle(m_RightClickAction, m_OnRightClickDelegate);
            HookSingle(m_ScrollWheelAction, m_OnScrollDelegate);
            HookSingle(m_SubmitAction, m_OnSubmitDelegate);
            HookSingle(m_CancelAction, m_OnCancelDelegate);
            HookSingle(m_TrackedDevicePositionAction, m_OnTrackedPosDelegate);
            HookSingle(m_TrackedDeviceOrientationAction, m_OnTrackedOrientDelegate);
        }

        private void UnhookActions()
        {
            if (!m_ActionsHooked) return;
            m_ActionsHooked = false;
            UnhookSingle(m_PointAction, m_OnPointDelegate);
            UnhookSingle(m_MoveAction, m_OnMoveDelegate);
            UnhookSingle(m_LeftClickAction, m_OnLeftClickDelegate);
            UnhookSingle(m_MiddleClickAction, m_OnMiddleClickDelegate);
            UnhookSingle(m_RightClickAction, m_OnRightClickDelegate);
            UnhookSingle(m_ScrollWheelAction, m_OnScrollDelegate);
            UnhookSingle(m_SubmitAction, m_OnSubmitDelegate);
            UnhookSingle(m_CancelAction, m_OnCancelDelegate);
            UnhookSingle(m_TrackedDevicePositionAction, m_OnTrackedPosDelegate);
            UnhookSingle(m_TrackedDeviceOrientationAction, m_OnTrackedOrientDelegate);
        }

        private void EnableAllActions()
        {
            m_PointAction?.action?.Enable();
            m_MoveAction?.action?.Enable();
            m_LeftClickAction?.action?.Enable();
            m_MiddleClickAction?.action?.Enable();
            m_RightClickAction?.action?.Enable();
            m_ScrollWheelAction?.action?.Enable();
            m_SubmitAction?.action?.Enable();
            m_CancelAction?.action?.Enable();
            m_TrackedDevicePositionAction?.action?.Enable();
            m_TrackedDeviceOrientationAction?.action?.Enable();
        }

        private void DisableAllActions()
        {
            m_PointAction?.action?.Disable();
            m_MoveAction?.action?.Disable();
            m_LeftClickAction?.action?.Disable();
            m_MiddleClickAction?.action?.Disable();
            m_RightClickAction?.action?.Disable();
            m_ScrollWheelAction?.action?.Disable();
            m_SubmitAction?.action?.Disable();
            m_CancelAction?.action?.Disable();
            m_TrackedDevicePositionAction?.action?.Disable();
            m_TrackedDeviceOrientationAction?.action?.Disable();
        }

        private void OnPointCallback(InputAction.CallbackContext ctx)
        {
            m_PointerPosition = ctx.ReadValue<Vector2>();
            m_HasPointerPosition = true;
            m_LastPointerControl = ctx.control;
            m_LastPointerDevice = ctx.control?.device;
            if (m_LastPointerDevice != null)
            {
                m_LastPointerDeviceId = m_LastPointerDevice.deviceId;
                m_LastPointerType = m_LastPointerDevice is Touchscreen ? UIPointerType.Touch : UIPointerType.MouseOrPen;
            }
        }

        private void OnMoveCallback(InputAction.CallbackContext ctx)
        {
            m_MoveVector = ctx.canceled ? Vector2.zero : ctx.ReadValue<Vector2>();
        }

        private void OnLeftClickCallback(InputAction.CallbackContext ctx)
        {
            bool pressed = !ctx.canceled && ctx.ReadValueAsButton();
            if (pressed && !m_LeftDown)
            {
                m_LeftPressedThisFrame = true;
                m_LeftDown = true;
            }
            else if (!pressed && m_LeftDown)
            {
                m_LeftReleasedThisFrame = true;
                m_LeftDown = false;
            }
            if (ctx.control?.device != null)
            {
                m_LastPointerDevice = ctx.control.device;
                m_LastPointerDeviceId = m_LastPointerDevice.deviceId;
            }
        }

        private void OnMiddleClickCallback(InputAction.CallbackContext ctx)
        {
            bool pressed = !ctx.canceled && ctx.ReadValueAsButton();
            if (pressed && !m_MiddleDown)
            {
                m_MiddlePressedThisFrame = true;
                m_MiddleDown = true;
            }
            else if (!pressed && m_MiddleDown)
            {
                m_MiddleReleasedThisFrame = true;
                m_MiddleDown = false;
            }
        }

        private void OnRightClickCallback(InputAction.CallbackContext ctx)
        {
            bool pressed = !ctx.canceled && ctx.ReadValueAsButton();
            if (pressed && !m_RightDown)
            {
                m_RightPressedThisFrame = true;
                m_RightDown = true;
            }
            else if (!pressed && m_RightDown)
            {
                m_RightReleasedThisFrame = true;
                m_RightDown = false;
            }
        }

        private void OnScrollCallback(InputAction.CallbackContext ctx)
        {
            if (!ctx.canceled)
                m_ScrollDelta += ctx.ReadValue<Vector2>();
        }

        private void OnSubmitCallback(InputAction.CallbackContext ctx)
        {
            if (ctx.performed)
                m_SubmitPressedThisFrame = true;
        }

        private void OnCancelCallback(InputAction.CallbackContext ctx)
        {
            if (ctx.performed)
                m_CancelPressedThisFrame = true;
        }

        private void OnTrackedPositionCallback(InputAction.CallbackContext ctx)
        {
            if (!ctx.canceled) m_TrackedPosition = ctx.ReadValue<Vector3>();
        }

        private void OnTrackedOrientationCallback(InputAction.CallbackContext ctx)
        {
            if (!ctx.canceled) m_TrackedOrientation = ctx.ReadValue<Quaternion>();
        }

        public override void Process()
        {
            if (eventSystem == null)
                return;

            // Update selected GameObject
            if (eventSystem.currentSelectedGameObject != null)
            {
                if (m_BaseEventData == null) m_BaseEventData = new BaseEventData(eventSystem);
                m_BaseEventData.Reset();
                ExecuteEvents.Execute(eventSystem.currentSelectedGameObject, m_BaseEventData, ExecuteEvents.updateSelectedHandler);
            }

            ProcessNavigation();
            ProcessPointer();

            // Clear per-frame edges
            m_LeftPressedThisFrame = false;
            m_LeftReleasedThisFrame = false;
            m_MiddlePressedThisFrame = false;
            m_MiddleReleasedThisFrame = false;
            m_RightPressedThisFrame = false;
            m_RightReleasedThisFrame = false;
            m_SubmitPressedThisFrame = false;
            m_CancelPressedThisFrame = false;
            m_ScrollDelta = Vector2.zero;
        }

        private void ProcessNavigation()
        {
            bool usedEvent = false;
            var selected = eventSystem.currentSelectedGameObject;

            if (m_MoveVector.sqrMagnitude > 0.01f)
            {
                var dir = DetermineMoveDirection(m_MoveVector.x, m_MoveVector.y, 0.2f);
                float now = Time.unscaledTime;
                bool shouldMove = false;
                if (dir != m_LastMoveDirection)
                {
                    shouldMove = true;
                    m_ConsecutiveMoveCount = 0;
                    m_NextMoveRepeatTime = now + m_MoveRepeatDelay;
                }
                else if (now >= m_NextMoveRepeatTime)
                {
                    shouldMove = true;
                    m_ConsecutiveMoveCount++;
                    m_NextMoveRepeatTime = now + m_MoveRepeatRate;
                }
                m_LastMoveDirection = dir;

                if (shouldMove && dir != MoveDirection.None)
                {
                    if (selected == null)
                        selected = eventSystem.firstSelectedGameObject;
                    if (selected != null)
                    {
                        if (m_AxisEventData == null) m_AxisEventData = new AxisEventData(eventSystem);
                        m_AxisEventData.Reset();
                        m_AxisEventData.moveVector = m_MoveVector;
                        m_AxisEventData.moveDir = dir;
                        ExecuteEvents.Execute(selected, m_AxisEventData, ExecuteEvents.moveHandler);
                        usedEvent = m_AxisEventData.used;
                    }
                }
            }
            else
            {
                m_LastMoveDirection = MoveDirection.None;
                m_ConsecutiveMoveCount = 0;
            }

            if (!usedEvent && selected != null)
            {
                if (m_SubmitPressedThisFrame)
                {
                    if (m_BaseEventData == null) m_BaseEventData = new BaseEventData(eventSystem);
                    m_BaseEventData.Reset();
                    ExecuteEvents.Execute(selected, m_BaseEventData, ExecuteEvents.submitHandler);
                }
                if (m_CancelPressedThisFrame)
                {
                    if (m_BaseEventData == null) m_BaseEventData = new BaseEventData(eventSystem);
                    m_BaseEventData.Reset();
                    ExecuteEvents.Execute(selected, m_BaseEventData, ExecuteEvents.cancelHandler);
                }
            }
        }

        private void ProcessPointer()
        {
            if (m_PointerData == null) m_PointerData = new ExtendedPointerEventData(eventSystem);
            if (m_RightPointerData == null) m_RightPointerData = new ExtendedPointerEventData(eventSystem);
            if (m_MiddlePointerData == null) m_MiddlePointerData = new ExtendedPointerEventData(eventSystem);

            // Process active multi-touch pointers independently when Touchscreen is active
            bool processedTouch = ProcessActiveTouches();

            if (!m_HasPointerPosition && Mouse.current != null)
            {
                m_PointerPosition = Mouse.current.position.ReadValue();
                m_LastPointerDevice = Mouse.current;
                m_LastPointerDeviceId = Mouse.current.deviceId;
                m_LastPointerType = UIPointerType.MouseOrPen;
                m_HasPointerPosition = true;
            }

            if (!m_HasPointerPosition || (processedTouch && m_LastPointerType == UIPointerType.Touch))
                return;

            Vector2 effectivePosition = m_PointerPosition;
            if (Cursor.lockState == CursorLockMode.Locked && m_LastPointerType == UIPointerType.MouseOrPen)
            {
                effectivePosition = m_CursorLockBehavior == CursorLockBehavior.ScreenCenter
                    ? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
                    : new Vector2(-1f, -1f);
            }

            Vector2 prevPos = m_PointerData.position;
            Vector2 delta = effectivePosition - prevPos;
            int pointerId = m_LastPointerDeviceId != -1 ? m_LastPointerDeviceId : -1;

            PreparePointerEventData(m_PointerData, effectivePosition, delta, pointerId);
            m_RaycastResultCache.Clear();
            eventSystem.RaycastAll(m_PointerData, m_RaycastResultCache);
            var raycast = FindFirstRaycast(m_RaycastResultCache);
            m_RaycastResultCache.Clear();

            m_PointerData.pointerCurrentRaycast = raycast;
            m_LastRaycast = raycast;

            PreparePointerEventData(m_RightPointerData, effectivePosition, delta, pointerId);
            m_RightPointerData.pointerCurrentRaycast = raycast;
            PreparePointerEventData(m_MiddlePointerData, effectivePosition, delta, pointerId);
            m_MiddlePointerData.pointerCurrentRaycast = raycast;

            HandlePointerExitAndEnter(m_PointerData, raycast.gameObject);

            ProcessPointerButton(m_PointerData, PointerEventData.InputButton.Left, m_LeftPressedThisFrame, m_LeftReleasedThisFrame, m_LeftDown);
            ProcessPointerButton(m_RightPointerData, PointerEventData.InputButton.Right, m_RightPressedThisFrame, m_RightReleasedThisFrame, m_RightDown);
            ProcessPointerButton(m_MiddlePointerData, PointerEventData.InputButton.Middle, m_MiddlePressedThisFrame, m_MiddleReleasedThisFrame, m_MiddleDown);

            if (m_ScrollDelta.sqrMagnitude > 0f && raycast.gameObject != null)
            {
                m_PointerData.scrollDelta = m_ScrollDelta;
                var scrollHandler = ExecuteEvents.GetEventHandler<IScrollHandler>(raycast.gameObject);
                if (scrollHandler != null)
                    ExecuteEvents.ExecuteHierarchy(scrollHandler, m_PointerData, ExecuteEvents.scrollHandler);
            }
        }

        private void PreparePointerEventData(ExtendedPointerEventData data, Vector2 pos, Vector2 delta, int pointerId)
        {
            data.Reset();
            data.position = pos;
            data.delta = delta;
            data.pointerId = pointerId;
            data.device = m_LastPointerDevice;
            data.control = m_LastPointerControl;
            data.pointerType = m_LastPointerType;
            data.trackedDevicePosition = m_TrackedPosition;
            data.trackedDeviceOrientation = m_TrackedOrientation;
        }

        private bool ProcessActiveTouches()
        {
            if (m_PointerBehavior == UIPointerBehavior.SingleUnifiedPointer)
                return false;
            var ts = Touchscreen.current;
            if (ts == null) return false;

            var touches = ts.touches;
            bool anyTouch = false;
            int maxSlots = Math.Min(touches.Count, 10);
            for (int i = 0; i < maxSlots; i++)
            {
                var t = touches[i];
                if (t == null) continue;
                var phase = t.phase.ReadValue();
                if (phase == TouchPhase.None) continue;

                anyTouch = true;
                if (m_TouchPointerData == null)
                {
                    m_TouchPointerData = new ExtendedPointerEventData[10];
                    m_TouchPointerIds = new int[10];
                    m_TouchDownStates = new bool[10];
                }
                if (m_TouchPointerData[i] == null)
                    m_TouchPointerData[i] = new ExtendedPointerEventData(eventSystem);

                var data = m_TouchPointerData[i];
                int touchId = t.touchId.ReadValue();
                m_TouchPointerIds[i] = touchId;
                Vector2 pos = t.position.ReadValue();
                Vector2 delta = t.delta.ReadValue();

                data.Reset();
                data.position = pos;
                data.delta = delta;
                data.pointerId = touchId;
                data.touchId = touchId;
                data.device = ts;
                data.control = t;
                data.pointerType = UIPointerType.Touch;

                m_RaycastResultCache.Clear();
                eventSystem.RaycastAll(data, m_RaycastResultCache);
                var raycast = FindFirstRaycast(m_RaycastResultCache);
                m_RaycastResultCache.Clear();
                data.pointerCurrentRaycast = raycast;
                if (i == 0) m_LastRaycast = raycast;

                bool pressed = phase == TouchPhase.Began;
                bool released = phase == TouchPhase.Ended || phase == TouchPhase.Canceled;
                bool isDown = phase == TouchPhase.Began || phase == TouchPhase.Moved || phase == TouchPhase.Stationary;
                m_TouchDownStates[i] = isDown;

                HandlePointerExitAndEnter(data, released ? null : raycast.gameObject);
                ProcessPointerButton(data, PointerEventData.InputButton.Left, pressed, released, isDown);
            }
            return anyTouch;
        }

        private void ProcessPointerButton(ExtendedPointerEventData pointerData, PointerEventData.InputButton button, bool pressed, bool released, bool isDown)
        {
            var currentOverGo = pointerData.pointerCurrentRaycast.gameObject;
            pointerData.button = button;

            if (pressed)
            {
                pointerData.eligibleForClick = true;
                pointerData.delta = Vector2.zero;
                pointerData.dragging = false;
                pointerData.useDragThreshold = true;
                pointerData.pressPosition = pointerData.position;
                pointerData.pointerPressRaycast = pointerData.pointerCurrentRaycast;

                if (button == PointerEventData.InputButton.Left)
                {
                    if (currentOverGo != null)
                    {
                        var selectHandler = ExecuteEvents.GetEventHandler<ISelectHandler>(currentOverGo);
                        if (selectHandler != eventSystem.currentSelectedGameObject)
                            eventSystem.SetSelectedGameObject(selectHandler, pointerData);
                    }
                    else if (m_DeselectOnBackgroundClick && eventSystem.currentSelectedGameObject != null)
                    {
                        eventSystem.SetSelectedGameObject(null, pointerData);
                    }
                }

                var newPressed = ExecuteEvents.ExecuteHierarchy(currentOverGo, pointerData, ExecuteEvents.pointerDownHandler);
                var clickHandler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(currentOverGo);
                if (newPressed == null)
                    newPressed = clickHandler;

                float time = Time.unscaledTime;
                if (newPressed == pointerData.lastPress && (time - pointerData.clickTime) < 0.3f)
                    pointerData.clickCount++;
                else
                    pointerData.clickCount = 1;

                pointerData.clickTime = time;
                pointerData.pointerPress = newPressed;
                pointerData.rawPointerPress = currentOverGo;
                pointerData.pointerClick = clickHandler;

                pointerData.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(currentOverGo);
                if (pointerData.pointerDrag != null)
                    ExecuteEvents.Execute(pointerData.pointerDrag, pointerData, ExecuteEvents.initializePotentialDrag);
            }

            if (isDown && pointerData.pointerDrag != null)
            {
                if (!pointerData.dragging)
                {
                    float threshold = eventSystem.pixelDragThreshold;
                    if (!pointerData.useDragThreshold || (pointerData.pressPosition - pointerData.position).sqrMagnitude >= threshold * threshold)
                    {
                        ExecuteEvents.Execute(pointerData.pointerDrag, pointerData, ExecuteEvents.beginDragHandler);
                        pointerData.dragging = true;
                    }
                }
                if (pointerData.dragging)
                {
                    if (pointerData.pointerPress != null && pointerData.pointerPress != pointerData.pointerDrag)
                    {
                        ExecuteEvents.Execute(pointerData.pointerPress, pointerData, ExecuteEvents.pointerUpHandler);
                        pointerData.eligibleForClick = false;
                        pointerData.pointerPress = null;
                        pointerData.rawPointerPress = null;
                    }
                    ExecuteEvents.Execute(pointerData.pointerDrag, pointerData, ExecuteEvents.dragHandler);
                }
            }

            if (released)
            {
                if (pointerData.pointerPress != null)
                    ExecuteEvents.Execute(pointerData.pointerPress, pointerData, ExecuteEvents.pointerUpHandler);

                var pointerUpClickHandler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(currentOverGo);
                if (pointerData.eligibleForClick && pointerData.pointerClick == pointerUpClickHandler && pointerUpClickHandler != null)
                {
                    ExecuteEvents.Execute(pointerUpClickHandler, pointerData, ExecuteEvents.pointerClickHandler);
                }
                else if (pointerData.eligibleForClick && pointerData.pointerPress == pointerUpClickHandler && pointerUpClickHandler != null)
                {
                    ExecuteEvents.Execute(pointerUpClickHandler, pointerData, ExecuteEvents.pointerClickHandler);
                }
                else if (pointerData.pointerDrag != null && pointerData.dragging)
                {
                    ExecuteEvents.ExecuteHierarchy(currentOverGo, pointerData, ExecuteEvents.dropHandler);
                }

                pointerData.eligibleForClick = false;
                pointerData.pointerPress = null; // PointerEventData.pointerPress setter automatically updates lastPress
                pointerData.rawPointerPress = null;
                pointerData.pointerClick = null;

                if (pointerData.pointerDrag != null && pointerData.dragging)
                    ExecuteEvents.Execute(pointerData.pointerDrag, pointerData, ExecuteEvents.endDragHandler);

                pointerData.dragging = false;
                pointerData.pointerDrag = null;
            }
        }

        public override bool IsPointerOverGameObject(int pointerOrTouchId)
        {
            if (m_TouchPointerData != null && m_TouchPointerIds != null)
            {
                for (int i = 0; i < m_TouchPointerData.Length; i++)
                {
                    var td = m_TouchPointerData[i];
                    if (td != null && m_TouchDownStates[i] && (pointerOrTouchId == -1 || m_TouchPointerIds[i] == pointerOrTouchId))
                    {
                        if (td.pointerCurrentRaycast.gameObject != null || td.pointerEnter != null)
                            return true;
                    }
                }
            }
            if (m_PointerData == null)
                return false;
            if (pointerOrTouchId == -1 || pointerOrTouchId == m_LastPointerDeviceId || pointerOrTouchId == m_PointerData.pointerId)
                return m_PointerData.pointerCurrentRaycast.gameObject != null || m_PointerData.pointerEnter != null;
            return false;
        }

        public RaycastResult GetLastRaycastResult(int pointerOrTouchId)
        {
            if (m_TouchPointerData != null && m_TouchPointerIds != null)
            {
                for (int i = 0; i < m_TouchPointerData.Length; i++)
                {
                    if (m_TouchPointerData[i] != null && m_TouchPointerIds[i] == pointerOrTouchId)
                        return m_TouchPointerData[i].pointerCurrentRaycast;
                }
            }
            if (pointerOrTouchId == -1 || pointerOrTouchId == m_LastPointerDeviceId)
                return m_LastRaycast;
            return default;
        }

        public override Vector2 ConvertPointerEventScrollDeltaToTicks(Vector2 scrollDelta)
        {
            float perTick = m_ScrollDeltaPerTick > 0f ? m_ScrollDeltaPerTick : 6f;
            return scrollDelta / perTick;
        }

        public override int ConvertUIToolkitPointerId(PointerEventData sourcePointerData)
        {
            if (sourcePointerData is ExtendedPointerEventData ext)
                return ext.uiToolkitPointerId;
            return 0;
        }

        public enum CursorLockBehavior
        {
            OutsideScreen = 0,
            ScreenCenter = 1,
        }
    }
}
#endif
