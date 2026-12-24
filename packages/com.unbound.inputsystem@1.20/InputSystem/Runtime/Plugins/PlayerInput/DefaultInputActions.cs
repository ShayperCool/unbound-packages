// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    public unsafe partial class DefaultInputActions : IDisposable, IInputActionCollection2
    {
        private const string kDefaultActionsJson = @"{
            ""version"": 1,
            ""name"": ""DefaultInputActions"",
            ""maps"": [
                {
                    ""name"": ""Player"",
                    ""id"": ""df70fa95-8a34-4494-b137-73ab6b9c7d37"",
                    ""actions"": [
                        { ""name"": ""Move"", ""type"": ""Value"", ""id"": ""351f2ccd-1f9f-44bf-9bec-d62ac5c5f408"", ""expectedControlType"": ""Vector2"", ""initialStateCheck"": true },
                        { ""name"": ""Look"", ""type"": ""Value"", ""id"": ""6b444451-8a00-4d00-a97e-f47457f736a8"", ""expectedControlType"": ""Vector2"", ""initialStateCheck"": true },
                        { ""name"": ""Fire"", ""type"": ""Button"", ""id"": ""6c2ab1b8-8984-453a-af3d-a3c78ae1679a"", ""expectedControlType"": ""Button"", ""initialStateCheck"": false }
                    ],
                    ""bindings"": [
                        { ""name"": """", ""id"": ""978bfe49-cc26-4a3d-ab7b-7d7a29327403"", ""path"": ""<Gamepad>/leftStick"", ""groups"": "";Gamepad"", ""action"": ""Move"" },
                        { ""name"": ""WASD"", ""id"": ""00ca640b-d935-4593-8157-c05846ea39b3"", ""path"": ""Dpad"", ""action"": ""Move"", ""isComposite"": true },
                        { ""name"": ""up"", ""id"": ""e2062cb9-1b15-46a2-838c-2f8d72a0bdd9"", ""path"": ""<Keyboard>/w"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Move"", ""isPartOfComposite"": true },
                        { ""name"": ""up"", ""id"": ""8180e8bd-4097-4f4e-ab88-4523101a6ce9"", ""path"": ""<Keyboard>/upArrow"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Move"", ""isPartOfComposite"": true },
                        { ""name"": ""down"", ""id"": ""320bffee-a40b-4347-ac70-c210eb8bc73a"", ""path"": ""<Keyboard>/s"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Move"", ""isPartOfComposite"": true },
                        { ""name"": ""down"", ""id"": ""1c5327b5-f71c-4f60-99c7-4e737386f1d1"", ""path"": ""<Keyboard>/downArrow"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Move"", ""isPartOfComposite"": true },
                        { ""name"": ""left"", ""id"": ""d2581a9b-1d11-4566-b27d-b92aff5fabbc"", ""path"": ""<Keyboard>/a"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Move"", ""isPartOfComposite"": true },
                        { ""name"": ""left"", ""id"": ""2e46982e-44cc-431b-9f0b-c11910bf467a"", ""path"": ""<Keyboard>/leftArrow"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Move"", ""isPartOfComposite"": true },
                        { ""name"": ""right"", ""id"": ""fcfe95b8-67b9-4526-84b5-5d0bc98d6400"", ""path"": ""<Keyboard>/d"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Move"", ""isPartOfComposite"": true },
                        { ""name"": ""right"", ""id"": ""77bff152-3580-4b21-b6de-dcd0c7e41164"", ""path"": ""<Keyboard>/rightArrow"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Move"", ""isPartOfComposite"": true },
                        { ""name"": """", ""id"": ""c1f7a91b-d0fd-4a62-997e-7fb9b69bf235"", ""path"": ""<Gamepad>/rightStick"", ""groups"": "";Gamepad"", ""action"": ""Look"" },
                        { ""name"": """", ""id"": ""8c8e490b-c610-4785-884f-f04217b23ca4"", ""path"": ""<Pointer>/delta"", ""groups"": "";Keyboard&Mouse;Touch"", ""action"": ""Look"" },
                        { ""name"": """", ""id"": ""143bb1cd-cc10-4eca-a2f0-a3664166fe91"", ""path"": ""<Gamepad>/rightTrigger"", ""groups"": "";Gamepad"", ""action"": ""Fire"" },
                        { ""name"": """", ""id"": ""05f6913d-c316-48b2-a6bb-e225f14c7960"", ""path"": ""<Mouse>/leftButton"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Fire"" },
                        { ""name"": """", ""id"": ""886e731e-7071-4ae4-95c0-e61739dad6fd"", ""path"": ""<Touchscreen>/primaryTouch/tap"", ""groups"": "";Touch"", ""action"": ""Fire"" }
                    ]
                },
                {
                    ""name"": ""UI"",
                    ""id"": ""272f6d14-89ba-496f-b7ff-215263d3219f"",
                    ""actions"": [
                        { ""name"": ""Navigate"", ""type"": ""PassThrough"", ""id"": ""c95b2375-e6d9-4b88-9c4c-c5e76515df4b"", ""expectedControlType"": ""Vector2"" },
                        { ""name"": ""Submit"", ""type"": ""Button"", ""id"": ""7607c7b6-cd76-4816-beef-bd0341cfe950"", ""expectedControlType"": ""Button"" },
                        { ""name"": ""Cancel"", ""type"": ""Button"", ""id"": ""15cef263-9014-4fd5-94d9-4e4a6234a6ef"", ""expectedControlType"": ""Button"" },
                        { ""name"": ""Point"", ""type"": ""PassThrough"", ""id"": ""32b35790-4ed0-4e9a-aa41-69ac6d629449"", ""expectedControlType"": ""Vector2"", ""initialStateCheck"": true },
                        { ""name"": ""Click"", ""type"": ""PassThrough"", ""id"": ""3c7022bf-7922-4f7c-a998-c437916075ad"", ""expectedControlType"": ""Button"", ""initialStateCheck"": true },
                        { ""name"": ""ScrollWheel"", ""type"": ""PassThrough"", ""id"": ""0489e84a-4833-4c40-bfae-cea84b696689"", ""expectedControlType"": ""Vector2"" },
                        { ""name"": ""MiddleClick"", ""type"": ""PassThrough"", ""id"": ""dad70c86-b58c-4b17-88ad-f5e53adf419e"", ""expectedControlType"": ""Button"" },
                        { ""name"": ""RightClick"", ""type"": ""PassThrough"", ""id"": ""44b200b7-1555-40f3-884c-526df579b2a9"", ""expectedControlType"": ""Button"" },
                        { ""name"": ""TrackedDevicePosition"", ""type"": ""PassThrough"", ""id"": ""24908448-c609-4bc3-a128-ea258674378a"", ""expectedControlType"": ""Vector3"" },
                        { ""name"": ""TrackedDeviceOrientation"", ""type"": ""PassThrough"", ""id"": ""9caa3d8a-6b2f-4e8e-8bad-6ede561bd9be"", ""expectedControlType"": ""Quaternion"" }
                    ],
                    ""bindings"": [
                        { ""name"": ""Gamepad"", ""id"": ""809f371f-c5e2-4e7a-83a1-d867598f40dd"", ""path"": ""2DVector"", ""action"": ""Navigate"", ""isComposite"": true },
                        { ""name"": ""up"", ""id"": ""14a5d6e8-4aaf-4119-a9ef-34b8c2c548bf"", ""path"": ""<Gamepad>/leftStick/up"", ""groups"": "";Gamepad"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""down"", ""id"": ""2db08d65-c5fb-421b-983f-c71163608d67"", ""path"": ""<Gamepad>/leftStick/down"", ""groups"": "";Gamepad"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""left"", ""id"": ""8ba04515-75aa-45de-966d-393d9bbd1c14"", ""path"": ""<Gamepad>/leftStick/left"", ""groups"": "";Gamepad"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""right"", ""id"": ""fcd248ae-a788-4676-a12e-f4d81205600b"", ""path"": ""<Gamepad>/leftStick/right"", ""groups"": "";Gamepad"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": """", ""id"": ""fb8277d4-c5cd-4663-9dc7-ee3f0b506d90"", ""path"": ""<Gamepad>/dpad"", ""groups"": "";Gamepad"", ""action"": ""Navigate"" },
                        { ""name"": ""Keyboard"", ""id"": ""ff527021-f211-4c02-933e-5976594c46ed"", ""path"": ""2DVector"", ""action"": ""Navigate"", ""isComposite"": true },
                        { ""name"": ""up"", ""id"": ""563fbfdd-0f09-408d-aa75-8642c4f08ef0"", ""path"": ""<Keyboard>/w"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""up"", ""id"": ""eb480147-c587-4a33-85ed-eb0ab9942c43"", ""path"": ""<Keyboard>/upArrow"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""down"", ""id"": ""2bf42165-60bc-42ca-8072-8c13ab40239b"", ""path"": ""<Keyboard>/s"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""down"", ""id"": ""85d264ad-e0a0-4565-b7ff-1a37edde51ac"", ""path"": ""<Keyboard>/downArrow"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""left"", ""id"": ""74214943-c580-44e4-98eb-ad7eebe17902"", ""path"": ""<Keyboard>/a"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""left"", ""id"": ""cea9b045-a000-445b-95b8-0c171af70a3b"", ""path"": ""<Keyboard>/leftArrow"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""right"", ""id"": ""8607c725-d935-4808-84b1-8354e29bab63"", ""path"": ""<Keyboard>/d"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": ""right"", ""id"": ""4cda81dc-9edd-4e03-9d7c-a71a14345d0b"", ""path"": ""<Keyboard>/rightArrow"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Navigate"", ""isPartOfComposite"": true },
                        { ""name"": """", ""id"": ""9e92bb26-7e3b-4ec4-b06b-3c8f8e498ddc"", ""path"": ""*/{Submit}"", ""groups"": ""Keyboard&Mouse;Gamepad;Touch;Joystick;XR"", ""action"": ""Submit"" },
                        { ""name"": """", ""id"": ""82627dcc-3b13-4ba9-841d-e4b746d6553a"", ""path"": ""*/{Cancel}"", ""groups"": ""Keyboard&Mouse;Gamepad;Touch;Joystick;XR"", ""action"": ""Cancel"" },
                        { ""name"": """", ""id"": ""c52c8e0b-8179-41d3-b8a1-d149033bbe86"", ""path"": ""<Mouse>/position"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Point"" },
                        { ""name"": """", ""id"": ""e1394cbc-336e-44ce-9ea8-6007ed6193f7"", ""path"": ""<Pen>/position"", ""groups"": ""Keyboard&Mouse"", ""action"": ""Point"" },
                        { ""name"": """", ""id"": ""5693e57a-238a-46ed-b5ae-e60e6e5bdb2b"", ""path"": ""<Touchscreen>/touch*/position"", ""groups"": ""Touch"", ""action"": ""Point"" },
                        { ""name"": """", ""id"": ""4faf7dc9-b979-4210-aa8c-e808e1ef89f5"", ""path"": ""<Mouse>/leftButton"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Click"" },
                        { ""name"": """", ""id"": ""8d66d5ba-88d7-48e6-b1cd-198bbfef7ace"", ""path"": ""<Pen>/tip"", ""groups"": "";Keyboard&Mouse"", ""action"": ""Click"" },
                        { ""name"": """", ""id"": ""47c2a644-3ebc-4dae-a106-589b7ca75b59"", ""path"": ""<Touchscreen>/touch*/press"", ""groups"": ""Touch"", ""action"": ""Click"" },
                        { ""name"": """", ""id"": ""38c99815-14ea-4617-8627-164d27641299"", ""path"": ""<Mouse>/scroll"", ""groups"": "";Keyboard&Mouse"", ""action"": ""ScrollWheel"" },
                        { ""name"": """", ""id"": ""24066f69-da47-44f3-a07e-0015fb02eb2e"", ""path"": ""<Mouse>/middleButton"", ""groups"": "";Keyboard&Mouse"", ""action"": ""MiddleClick"" },
                        { ""name"": """", ""id"": ""4c191405-5738-4d4b-a523-c6a301dbf754"", ""path"": ""<Mouse>/rightButton"", ""groups"": "";Keyboard&Mouse"", ""action"": ""RightClick"" },
                        { ""name"": """", ""id"": ""7236c0d9-6ca3-47cf-a6ee-a97f5b59ea77"", ""path"": ""<XRController>/devicePosition"", ""groups"": ""XR"", ""action"": ""TrackedDevicePosition"" },
                        { ""name"": """", ""id"": ""23e01e3a-f935-4948-8d8b-9bcac77714fb"", ""path"": ""<XRController>/deviceRotation"", ""groups"": ""XR"", ""action"": ""TrackedDeviceOrientation"" }
                    ]
                }
            ],
            ""controlSchemes"": [
                { ""name"": ""Keyboard&Mouse"", ""bindingGroup"": ""Keyboard&Mouse"", ""devices"": [{ ""devicePath"": ""<Keyboard>"" }, { ""devicePath"": ""<Mouse>"" }] },
                { ""name"": ""Gamepad"", ""bindingGroup"": ""Gamepad"", ""devices"": [{ ""devicePath"": ""<Gamepad>"" }] },
                { ""name"": ""Touch"", ""bindingGroup"": ""Touch"", ""devices"": [{ ""devicePath"": ""<Touchscreen>"" }] },
                { ""name"": ""Joystick"", ""bindingGroup"": ""Joystick"", ""devices"": [{ ""devicePath"": ""<Joystick>"" }] },
                { ""name"": ""XR"", ""bindingGroup"": ""XR"", ""devices"": [{ ""devicePath"": ""<XRController>"" }] }
            ]
        }";

        private readonly InputActionMap m_Player;
        private readonly InputAction m_Player_Move;
        private readonly InputAction m_Player_Look;
        private readonly InputAction m_Player_Fire;
        private readonly List<IPlayerActions> m_PlayerActionsCallbackInterfaces = new List<IPlayerActions>();

        private readonly InputActionMap m_UI;
        private readonly InputAction m_UI_Navigate;
        private readonly InputAction m_UI_Submit;
        private readonly InputAction m_UI_Cancel;
        private readonly InputAction m_UI_Point;
        private readonly InputAction m_UI_Click;
        private readonly InputAction m_UI_ScrollWheel;
        private readonly InputAction m_UI_MiddleClick;
        private readonly InputAction m_UI_RightClick;
        private readonly InputAction m_UI_TrackedDevicePosition;
        private readonly InputAction m_UI_TrackedDeviceOrientation;
        private readonly List<IUIActions> m_UIActionsCallbackInterfaces = new List<IUIActions>();

        private int m_KeyboardMouseSchemeIndex = -1;
        private int m_GamepadSchemeIndex = -1;
        private int m_TouchSchemeIndex = -1;
        private int m_JoystickSchemeIndex = -1;
        private int m_XRSchemeIndex = -1;

        public InputActionAsset asset { get; }

        public DefaultInputActions()
        {
            asset = InputActionAsset.FromJson(kDefaultActionsJson);
            asset.hideFlags = HideFlags.HideAndDontSave;

            m_Player = asset.FindActionMap("Player", throwIfNotFound: true);
            m_Player_Move = m_Player.FindAction("Move", throwIfNotFound: true);
            m_Player_Look = m_Player.FindAction("Look", throwIfNotFound: true);
            m_Player_Fire = m_Player.FindAction("Fire", throwIfNotFound: true);

            m_UI = asset.FindActionMap("UI", throwIfNotFound: true);
            m_UI_Navigate = m_UI.FindAction("Navigate", throwIfNotFound: true);
            m_UI_Submit = m_UI.FindAction("Submit", throwIfNotFound: true);
            m_UI_Cancel = m_UI.FindAction("Cancel", throwIfNotFound: true);
            m_UI_Point = m_UI.FindAction("Point", throwIfNotFound: true);
            m_UI_Click = m_UI.FindAction("Click", throwIfNotFound: true);
            m_UI_ScrollWheel = m_UI.FindAction("ScrollWheel", throwIfNotFound: true);
            m_UI_MiddleClick = m_UI.FindAction("MiddleClick", throwIfNotFound: true);
            m_UI_RightClick = m_UI.FindAction("RightClick", throwIfNotFound: true);
            m_UI_TrackedDevicePosition = m_UI.FindAction("TrackedDevicePosition", throwIfNotFound: true);
            m_UI_TrackedDeviceOrientation = m_UI.FindAction("TrackedDeviceOrientation", throwIfNotFound: true);
        }

        public InputControlScheme KeyboardMouseScheme
        {
            get
            {
                if (m_KeyboardMouseSchemeIndex == -1) m_KeyboardMouseSchemeIndex = asset.FindControlSchemeIndex("Keyboard&Mouse");
                return asset.controlSchemes[m_KeyboardMouseSchemeIndex];
            }
        }

        public InputControlScheme GamepadScheme
        {
            get
            {
                if (m_GamepadSchemeIndex == -1) m_GamepadSchemeIndex = asset.FindControlSchemeIndex("Gamepad");
                return asset.controlSchemes[m_GamepadSchemeIndex];
            }
        }

        public InputControlScheme TouchScheme
        {
            get
            {
                if (m_TouchSchemeIndex == -1) m_TouchSchemeIndex = asset.FindControlSchemeIndex("Touch");
                return asset.controlSchemes[m_TouchSchemeIndex];
            }
        }

        public InputControlScheme JoystickScheme
        {
            get
            {
                if (m_JoystickSchemeIndex == -1) m_JoystickSchemeIndex = asset.FindControlSchemeIndex("Joystick");
                return asset.controlSchemes[m_JoystickSchemeIndex];
            }
        }

        public InputControlScheme XRScheme
        {
            get
            {
                if (m_XRSchemeIndex == -1) m_XRSchemeIndex = asset.FindControlSchemeIndex("XR");
                return asset.controlSchemes[m_XRSchemeIndex];
            }
        }

        public PlayerActions Player => new PlayerActions(this);
        public UIActions UI => new UIActions(this);

        public InputBinding? bindingMask
        {
            get => asset.bindingMask;
            set => asset.bindingMask = value;
        }

        public ReadOnlyArray<InputDevice>? devices
        {
            get => asset.devices;
            set => asset.devices = value;
        }

        public ReadOnlyArray<InputControlScheme> controlSchemes => asset.controlSchemes;
        public IEnumerable<InputBinding> bindings => asset.bindings;

        public bool Contains(InputAction action) => asset.Contains(action);
        public IEnumerator<InputAction> GetEnumerator() => asset.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        public void Enable() => asset.Enable();
        public void Disable() => asset.Disable();

        public void Dispose()
        {
            if (asset != null)
            {
                asset.Disable();
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        public InputAction FindAction(string actionNameOrId, bool throwIfNotFound = false)
            => asset.FindAction(actionNameOrId, throwIfNotFound);

        public int FindBinding(InputBinding bindingMask, out InputAction action)
            => asset.FindBinding(bindingMask, out action);

        public unsafe partial interface IPlayerActions
        {
            void OnFire(InputAction.CallbackContext context);
            void OnLook(InputAction.CallbackContext context);
            void OnMove(InputAction.CallbackContext context);
        }

        public unsafe partial interface IUIActions
        {
            void OnCancel(InputAction.CallbackContext context);
            void OnClick(InputAction.CallbackContext context);
            void OnMiddleClick(InputAction.CallbackContext context);
            void OnNavigate(InputAction.CallbackContext context);
            void OnPoint(InputAction.CallbackContext context);
            void OnRightClick(InputAction.CallbackContext context);
            void OnScrollWheel(InputAction.CallbackContext context);
            void OnSubmit(InputAction.CallbackContext context);
            void OnTrackedDeviceOrientation(InputAction.CallbackContext context);
            void OnTrackedDevicePosition(InputAction.CallbackContext context);
        }

        public unsafe partial struct PlayerActions
        {
            private DefaultInputActions m_Wrapper;
            public PlayerActions(DefaultInputActions wrapper) { m_Wrapper = wrapper; }
            public InputAction Move => m_Wrapper.m_Player_Move;
            public InputAction Look => m_Wrapper.m_Player_Look;
            public InputAction Fire => m_Wrapper.m_Player_Fire;
            public InputActionMap Get() => m_Wrapper.m_Player;
            public void Enable() => Get().Enable();
            public void Disable() => Get().Disable();
            public bool enabled => Get().enabled;
            public static implicit operator InputActionMap(PlayerActions set) => set.Get();

            private void Unregister(IPlayerActions instance)
            {
                Move.started -= instance.OnMove; Move.performed -= instance.OnMove; Move.canceled -= instance.OnMove;
                Look.started -= instance.OnLook; Look.performed -= instance.OnLook; Look.canceled -= instance.OnLook;
                Fire.started -= instance.OnFire; Fire.performed -= instance.OnFire; Fire.canceled -= instance.OnFire;
            }

            public void SetCallbacks(IPlayerActions instance)
            {
                foreach (var item in m_Wrapper.m_PlayerActionsCallbackInterfaces)
                    Unregister(item);
                m_Wrapper.m_PlayerActionsCallbackInterfaces.Clear();
                if (instance != null)
                {
                    m_Wrapper.m_PlayerActionsCallbackInterfaces.Add(instance);
                    Move.started += instance.OnMove; Move.performed += instance.OnMove; Move.canceled += instance.OnMove;
                    Look.started += instance.OnLook; Look.performed += instance.OnLook; Look.canceled += instance.OnLook;
                    Fire.started += instance.OnFire; Fire.performed += instance.OnFire; Fire.canceled += instance.OnFire;
                }
            }
        }

        public unsafe partial struct UIActions
        {
            private DefaultInputActions m_Wrapper;
            public UIActions(DefaultInputActions wrapper) { m_Wrapper = wrapper; }
            public InputAction Navigate => m_Wrapper.m_UI_Navigate;
            public InputAction Submit => m_Wrapper.m_UI_Submit;
            public InputAction Cancel => m_Wrapper.m_UI_Cancel;
            public InputAction Point => m_Wrapper.m_UI_Point;
            public InputAction Click => m_Wrapper.m_UI_Click;
            public InputAction ScrollWheel => m_Wrapper.m_UI_ScrollWheel;
            public InputAction MiddleClick => m_Wrapper.m_UI_MiddleClick;
            public InputAction RightClick => m_Wrapper.m_UI_RightClick;
            public InputAction TrackedDevicePosition => m_Wrapper.m_UI_TrackedDevicePosition;
            public InputAction TrackedDeviceOrientation => m_Wrapper.m_UI_TrackedDeviceOrientation;
            public InputActionMap Get() => m_Wrapper.m_UI;
            public void Enable() => Get().Enable();
            public void Disable() => Get().Disable();
            public bool enabled => Get().enabled;
            public static implicit operator InputActionMap(UIActions set) => set.Get();

            private void Unregister(IUIActions instance)
            {
                Navigate.started -= instance.OnNavigate; Navigate.performed -= instance.OnNavigate; Navigate.canceled -= instance.OnNavigate;
                Submit.started -= instance.OnSubmit; Submit.performed -= instance.OnSubmit; Submit.canceled -= instance.OnSubmit;
                Cancel.started -= instance.OnCancel; Cancel.performed -= instance.OnCancel; Cancel.canceled -= instance.OnCancel;
                Point.started -= instance.OnPoint; Point.performed -= instance.OnPoint; Point.canceled -= instance.OnPoint;
                Click.started -= instance.OnClick; Click.performed -= instance.OnClick; Click.canceled -= instance.OnClick;
                ScrollWheel.started -= instance.OnScrollWheel; ScrollWheel.performed -= instance.OnScrollWheel; ScrollWheel.canceled -= instance.OnScrollWheel;
                MiddleClick.started -= instance.OnMiddleClick; MiddleClick.performed -= instance.OnMiddleClick; MiddleClick.canceled -= instance.OnMiddleClick;
                RightClick.started -= instance.OnRightClick; RightClick.performed -= instance.OnRightClick; RightClick.canceled -= instance.OnRightClick;
                TrackedDevicePosition.started -= instance.OnTrackedDevicePosition; TrackedDevicePosition.performed -= instance.OnTrackedDevicePosition; TrackedDevicePosition.canceled -= instance.OnTrackedDevicePosition;
                TrackedDeviceOrientation.started -= instance.OnTrackedDeviceOrientation; TrackedDeviceOrientation.performed -= instance.OnTrackedDeviceOrientation; TrackedDeviceOrientation.canceled -= instance.OnTrackedDeviceOrientation;
            }

            public void SetCallbacks(IUIActions instance)
            {
                foreach (var item in m_Wrapper.m_UIActionsCallbackInterfaces)
                    Unregister(item);
                m_Wrapper.m_UIActionsCallbackInterfaces.Clear();
                if (instance != null)
                {
                    m_Wrapper.m_UIActionsCallbackInterfaces.Add(instance);
                    Navigate.started += instance.OnNavigate; Navigate.performed += instance.OnNavigate; Navigate.canceled += instance.OnNavigate;
                    Submit.started += instance.OnSubmit; Submit.performed += instance.OnSubmit; Submit.canceled += instance.OnSubmit;
                    Cancel.started += instance.OnCancel; Cancel.performed += instance.OnCancel; Cancel.canceled += instance.OnCancel;
                    Point.started += instance.OnPoint; Point.performed += instance.OnPoint; Point.canceled += instance.OnPoint;
                    Click.started += instance.OnClick; Click.performed += instance.OnClick; Click.canceled += instance.OnClick;
                    ScrollWheel.started += instance.OnScrollWheel; ScrollWheel.performed += instance.OnScrollWheel; ScrollWheel.canceled += instance.OnScrollWheel;
                    MiddleClick.started += instance.OnMiddleClick; MiddleClick.performed += instance.OnMiddleClick; MiddleClick.canceled += instance.OnMiddleClick;
                    RightClick.started += instance.OnRightClick; RightClick.performed += instance.OnRightClick; RightClick.canceled += instance.OnRightClick;
                    TrackedDevicePosition.started += instance.OnTrackedDevicePosition; TrackedDevicePosition.performed += instance.OnTrackedDevicePosition; TrackedDevicePosition.canceled += instance.OnTrackedDevicePosition;
                    TrackedDeviceOrientation.started += instance.OnTrackedDeviceOrientation; TrackedDeviceOrientation.performed += instance.OnTrackedDeviceOrientation; TrackedDeviceOrientation.canceled += instance.OnTrackedDeviceOrientation;
                }
            }
        }
    }
}
