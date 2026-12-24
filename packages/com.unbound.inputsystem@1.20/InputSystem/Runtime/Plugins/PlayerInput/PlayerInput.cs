// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine.InputSystem.Users;
using UnityEngine.InputSystem.Utilities;

namespace UnityEngine.InputSystem
{
    public unsafe partial class PlayerInput : MonoBehaviour
    {
        public const string ControlsChangedMessage = "OnControlsChanged";
        public const string DeviceLostMessage = "OnDeviceLost";
        public const string DeviceRegainedMessage = "OnDeviceRegained";

        [SerializeField] internal InputActionAsset m_Actions;
        [SerializeField] internal PlayerNotifications m_NotificationBehavior;
#if UNITY_INPUT_SYSTEM_ENABLE_UI
        [SerializeField] internal UI.InputSystemUIInputModule m_UIInputModule;
#endif
        [SerializeField] internal DeviceLostEvent m_DeviceLostEvent;
        [SerializeField] internal DeviceRegainedEvent m_DeviceRegainedEvent;
        [SerializeField] internal ControlsChangedEvent m_ControlsChangedEvent;
        [SerializeField] internal ActionEvent[] m_ActionEvents;
        [SerializeField] internal bool m_NeverAutoSwitchControlSchemes;
        [SerializeField] internal string m_DefaultControlScheme;
        [SerializeField] internal string m_DefaultActionMap;
        [SerializeField] internal int m_SplitScreenIndex = -1;
        [SerializeField] internal Camera m_Camera;

        private Action<InputAction.CallbackContext> m_OnActionTriggered;
        private Action<PlayerInput> m_OnControlsChanged;
        private Action<PlayerInput> m_OnDeviceLost;
        private Action<PlayerInput> m_OnDeviceRegained;

        public event Action<InputAction.CallbackContext> onActionTriggered
        {
            add => m_OnActionTriggered += value;
            remove => m_OnActionTriggered -= value;
        }

        public event Action<PlayerInput> onControlsChanged
        {
            add => m_OnControlsChanged += value;
            remove => m_OnControlsChanged -= value;
        }

        public event Action<PlayerInput> onDeviceLost
        {
            add => m_OnDeviceLost += value;
            remove => m_OnDeviceLost -= value;
        }

        public event Action<PlayerInput> onDeviceRegained
        {
            add => m_OnDeviceRegained += value;
            remove => m_OnDeviceRegained -= value;
        }

        // Static registry of active PlayerInput instances (zero-alloc ReadOnlyArray)
        private static PlayerInput[] s_AllActivePlayers = new PlayerInput[8];
        private static int s_AllActivePlayersCount;

        // Pending initialization arguments used by Instantiate / PlayerInputManager.JoinPlayer
        internal static int s_InitPlayerIndex = -1;
        internal static int s_InitSplitScreenIndex = -1;
        internal static string s_InitControlScheme;
        internal static InputDevice[] s_InitPairWithDevices;

        private int m_PlayerIndex = -1;
        private bool m_InputActive;
        private bool m_Enabled;
        private bool m_ActionsInitialized;
        private bool m_OwnsActionsClone;
        private InputActionAsset m_ActionsClone;
        private InputActionMap m_CurrentActionMap;
        private string m_CurrentControlScheme;
        private InputUser m_InputUser;
        private readonly InputValue m_InputValue = new InputValue();
        private Action<InputAction.CallbackContext> m_ActionTriggeredDelegate;
        private Dictionary<Guid, string> m_ActionMessageNames;
        private Dictionary<Guid, ActionEvent> m_ActionEventById;
        private Dictionary<string, ActionEvent> m_ActionEventByName;

        public PlayerInput()
        {
            m_ActionTriggeredDelegate = OnActionTriggered;
        }

        public static ReadOnlyArray<PlayerInput> all =>
            new ReadOnlyArray<PlayerInput>(s_AllActivePlayers, 0, s_AllActivePlayersCount);

        public static bool isSinglePlayer => s_AllActivePlayersCount <= 1;

        public bool active => m_Enabled;
        public bool inputIsActive => m_InputActive;
        public int playerIndex => m_PlayerIndex;
        public int splitScreenIndex => m_SplitScreenIndex;
        public InputUser user => m_InputUser;
        public ReadOnlyArray<InputDevice> devices => m_InputUser.valid ? m_InputUser.pairedDevices : default;
        public bool hasMissingRequiredDevices => m_InputUser.valid && m_InputUser.hasMissingRequiredDevices;
        public string currentControlScheme => m_CurrentControlScheme;

        public InputActionAsset actions
        {
            get => m_ActionsClone != null ? m_ActionsClone : m_Actions;
            set
            {
                if (m_Actions == value && m_ActionsClone == null)
                    return;
                bool wasActive = m_Enabled;
                if (wasActive)
                    UninitializeActions();
                m_Actions = value;
                if (wasActive && m_Actions != null)
                {
                    InitializeActions();
                    ActivateInput();
                }
            }
        }

        public InputActionMap currentActionMap
        {
            get => m_CurrentActionMap;
            set
            {
                if (m_CurrentActionMap == value)
                    return;
                m_CurrentActionMap?.Disable();
                m_CurrentActionMap = value;
                if (m_InputActive && m_CurrentActionMap != null)
                    m_CurrentActionMap.Enable();
            }
        }

        public string defaultActionMap
        {
            get => m_DefaultActionMap;
            set => m_DefaultActionMap = value;
        }

        public string defaultControlScheme
        {
            get => m_DefaultControlScheme;
            set => m_DefaultControlScheme = value;
        }

        public bool neverAutoSwitchControlSchemes
        {
            get => m_NeverAutoSwitchControlSchemes;
            set => m_NeverAutoSwitchControlSchemes = value;
        }

        public PlayerNotifications notificationBehavior
        {
            get => m_NotificationBehavior;
            set => m_NotificationBehavior = value;
        }

        public Camera camera
        {
            get => m_Camera;
            set => m_Camera = value;
        }

#if UNITY_INPUT_SYSTEM_ENABLE_UI
        public UI.InputSystemUIInputModule uiInputModule
        {
            get => m_UIInputModule;
            set => m_UIInputModule = value;
        }
#endif

        public ReadOnlyArray<ActionEvent> actionEvents
        {
            get => m_ActionEvents != null ? new ReadOnlyArray<ActionEvent>(m_ActionEvents) : default;
            set
            {
                m_ActionEvents = value.ToArray();
                RebuildActionEventCache();
            }
        }

        public ControlsChangedEvent controlsChangedEvent
        {
            get
            {
                if (m_ControlsChangedEvent == null) m_ControlsChangedEvent = new ControlsChangedEvent();
                return m_ControlsChangedEvent;
            }
        }

        public DeviceLostEvent deviceLostEvent
        {
            get
            {
                if (m_DeviceLostEvent == null) m_DeviceLostEvent = new DeviceLostEvent();
                return m_DeviceLostEvent;
            }
        }

        public DeviceRegainedEvent deviceRegainedEvent
        {
            get
            {
                if (m_DeviceRegainedEvent == null) m_DeviceRegainedEvent = new DeviceRegainedEvent();
                return m_DeviceRegainedEvent;
            }
        }

        private void OnEnable()
        {
            if (m_Enabled) return;
            m_Enabled = true;

            // Assign playerIndex and splitScreenIndex
            if (s_InitPlayerIndex >= 0)
                m_PlayerIndex = s_InitPlayerIndex;
            else if (m_PlayerIndex < 0)
                m_PlayerIndex = FindNextAvailablePlayerIndex();

            if (s_InitSplitScreenIndex >= 0)
                m_SplitScreenIndex = s_InitSplitScreenIndex;

            RegisterActivePlayer(this);

            // Create/pair InputUser
            if (!m_InputUser.valid)
                m_InputUser = InputUser.CreateUserWithoutPairedDevices();

            if (s_InitPairWithDevices != null && s_InitPairWithDevices.Length > 0)
            {
                for (int i = 0; i < s_InitPairWithDevices.Length; i++)
                {
                    if (s_InitPairWithDevices[i] != null)
                        InputUser.PerformPairingWithDevice(s_InitPairWithDevices[i], m_InputUser);
                }
            }

            InitializeActions();

            string targetScheme = !string.IsNullOrEmpty(s_InitControlScheme) ? s_InitControlScheme : m_DefaultControlScheme;
            if (!string.IsNullOrEmpty(targetScheme))
            {
                m_CurrentControlScheme = targetScheme;
                m_InputUser.ActivateControlScheme(targetScheme);
            }

            ActivateInput();

            PlayerInputManager.instance?.NotifyPlayerJoined(this);
        }

        private void OnDisable()
        {
            if (!m_Enabled) return;
            m_Enabled = false;

            DeactivateInput();
            UninitializeActions();

            if (m_InputUser.valid)
            {
                m_InputUser.UnpairDevicesAndRemoveUser();
                m_InputUser = default;
            }

            UnregisterActivePlayer(this);
            PlayerInputManager.instance?.NotifyPlayerLeft(this);
        }

        private void OnDestroy()
        {
            if (m_Enabled)
                OnDisable();
            DestroyActionsClone();
        }

        private void InitializeActions()
        {
            if (m_ActionsInitialized || m_Actions == null)
                return;

            // Create isolated runtime clone so per-player bindingMask/devices/callbacks never mutate shared assets
            if (m_ActionsClone == null)
            {
                string json = m_Actions.ToJson();
                m_ActionsClone = InputActionAsset.FromJson(json);
                m_ActionsClone.name = m_Actions.name;
                m_OwnsActionsClone = true;
            }

            var activeAsset = m_ActionsClone;
            m_InputUser.AssociateActionsWithUser(activeAsset);

            // Cache message names & action event map once (0 B alloc per input event!)
            if (m_ActionMessageNames == null)
                m_ActionMessageNames = new Dictionary<Guid, string>();
            else
                m_ActionMessageNames.Clear();

            RebuildActionEventCache();

            var maps = activeAsset.actionMaps;
            for (int m = 0; m < maps.Count; m++)
            {
                var map = maps[m];
                var acts = map.actions;
                for (int a = 0; a < acts.Count; a++)
                {
                    var act = acts[a];
                    act.started += m_ActionTriggeredDelegate;
                    act.performed += m_ActionTriggeredDelegate;
                    act.canceled += m_ActionTriggeredDelegate;
                    m_ActionMessageNames[act.id] = "On" + act.name.Replace(" ", "");
                }
            }

            m_ActionsInitialized = true;

            // Select default action map
            if (!string.IsNullOrEmpty(m_DefaultActionMap))
                m_CurrentActionMap = activeAsset.FindActionMap(m_DefaultActionMap, false);
            if (m_CurrentActionMap == null && maps.Count > 0)
                m_CurrentActionMap = maps[0];
        }

        private void UninitializeActions()
        {
            if (!m_ActionsInitialized)
                return;

            var activeAsset = m_ActionsClone != null ? m_ActionsClone : m_Actions;
            if (activeAsset != null)
            {
                var maps = activeAsset.actionMaps;
                for (int m = 0; m < maps.Count; m++)
                {
                    var map = maps[m];
                    var acts = map.actions;
                    for (int a = 0; a < acts.Count; a++)
                    {
                        var act = acts[a];
                        act.started -= m_ActionTriggeredDelegate;
                        act.performed -= m_ActionTriggeredDelegate;
                        act.canceled -= m_ActionTriggeredDelegate;
                    }
                    map.Disable();
                }
            }

            m_CurrentActionMap = null;
            m_ActionsInitialized = false;
            DestroyActionsClone();
        }

        private void DestroyActionsClone()
        {
            if (m_OwnsActionsClone && m_ActionsClone != null)
            {
                if (Application.isPlaying)
                    Destroy(m_ActionsClone);
                else
                    DestroyImmediate(m_ActionsClone);
            }
            m_ActionsClone = null;
            m_OwnsActionsClone = false;
        }

        private void RebuildActionEventCache()
        {
            if (m_ActionEventById == null) m_ActionEventById = new Dictionary<Guid, ActionEvent>();
            else m_ActionEventById.Clear();

            if (m_ActionEventByName == null) m_ActionEventByName = new Dictionary<string, ActionEvent>(StringComparer.OrdinalIgnoreCase);
            else m_ActionEventByName.Clear();

            if (m_ActionEvents == null) return;
            var currentActions = actions;
            for (int i = 0; i < m_ActionEvents.Length; i++)
            {
                var ev = m_ActionEvents[i];
                if (ev == null) continue;
                if (!string.IsNullOrEmpty(ev.m_ActionId) && Guid.TryParse(ev.m_ActionId, out var parsedGuid))
                    m_ActionEventById[parsedGuid] = ev;
                if (!string.IsNullOrEmpty(ev.m_ActionName))
                {
                    m_ActionEventByName[ev.m_ActionName] = ev;
                    if (currentActions != null)
                    {
                        var found = currentActions.FindAction(ev.m_ActionName, false);
                        if (found != null && !m_ActionEventById.ContainsKey(found.id))
                            m_ActionEventById[found.id] = ev;
                    }
                }
            }
        }

        private void OnActionTriggered(InputAction.CallbackContext context)
        {
            if (!m_InputActive) return;

            switch (m_NotificationBehavior)
            {
                case PlayerNotifications.SendMessages:
                case PlayerNotifications.BroadcastMessages:
                {
                    var act = context.action;
                    if (act == null) return;
                    bool shouldSend = context.performed || (context.canceled && act.type == InputActionType.Value);
                    if (!shouldSend) return;

                    if (m_ActionMessageNames == null || !m_ActionMessageNames.TryGetValue(act.id, out string msgName))
                        msgName = "On" + act.name.Replace(" ", "");

                    m_InputValue.m_Context = context;
                    if (m_NotificationBehavior == PlayerNotifications.SendMessages)
                        gameObject.SendMessage(msgName, m_InputValue, SendMessageOptions.DontRequireReceiver);
                    else
                        gameObject.BroadcastMessage(msgName, m_InputValue, SendMessageOptions.DontRequireReceiver);
                    break;
                }

                case PlayerNotifications.InvokeUnityEvents:
                {
                    var act = context.action;
                    if (act == null || m_ActionEvents == null || m_ActionEvents.Length == 0) return;

                    ActionEvent ev = null;
                    if (m_ActionEventById != null)
                        m_ActionEventById.TryGetValue(act.id, out ev);
                    if (ev == null && m_ActionEventByName != null && !string.IsNullOrEmpty(act.name))
                        m_ActionEventByName.TryGetValue(act.name, out ev);

                    ev?.Invoke(context);
                    break;
                }

                case PlayerNotifications.InvokeCSharpEvents:
                {
                    m_OnActionTriggered?.Invoke(context);
                    break;
                }
            }
        }

        public void ActivateInput()
        {
            m_InputActive = true;
            if (m_CurrentActionMap == null && actions != null)
            {
                if (!string.IsNullOrEmpty(m_DefaultActionMap))
                    m_CurrentActionMap = actions.FindActionMap(m_DefaultActionMap, false);
                if (m_CurrentActionMap == null && actions.actionMaps.Count > 0)
                    m_CurrentActionMap = actions.actionMaps[0];
            }
            m_CurrentActionMap?.Enable();
        }

        public void DeactivateInput()
        {
            m_InputActive = false;
            m_CurrentActionMap?.Disable();
        }

        public void PassivateInput()
        {
            DeactivateInput();
        }

        public void SwitchCurrentActionMap(string mapNameOrId)
        {
            if (string.IsNullOrEmpty(mapNameOrId))
            {
                m_CurrentActionMap?.Disable();
                m_CurrentActionMap = null;
                return;
            }
            if (actions == null) return;
            var newMap = actions.FindActionMap(mapNameOrId, false);
            if (newMap == null)
                throw new ArgumentException($"Cannot find action map '{mapNameOrId}' in actions '{actions}'.", nameof(mapNameOrId));

            if (m_CurrentActionMap != null && m_CurrentActionMap != newMap)
                m_CurrentActionMap.Disable();

            m_CurrentActionMap = newMap;
            if (m_InputActive)
                m_CurrentActionMap.Enable();
        }

        public void SwitchCurrentControlScheme(string controlScheme, params InputDevice[] devices)
        {
            if (!m_InputUser.valid)
                m_InputUser = InputUser.CreateUserWithoutPairedDevices();

            m_InputUser.UnpairDevices();
            if (devices != null)
            {
                for (int i = 0; i < devices.Length; i++)
                {
                    if (devices[i] != null)
                        InputUser.PerformPairingWithDevice(devices[i], m_InputUser);
                }
            }

            m_CurrentControlScheme = controlScheme;
            if (actions != null)
            {
                m_InputUser.AssociateActionsWithUser(actions);
                m_InputUser.ActivateControlScheme(controlScheme);
            }

            NotifyControlsChanged();
        }

        public bool SwitchCurrentControlScheme(params InputDevice[] devices)
        {
            if (devices == null || devices.Length == 0 || actions == null)
                return false;

            var scheme = InputControlScheme.FindControlSchemeForDevices(
                new ReadOnlyArray<InputDevice>(devices), actions.controlSchemes);
            if (!scheme.HasValue)
                return false;

            SwitchCurrentControlScheme(scheme.Value.name, devices);
            return true;
        }

        private void NotifyControlsChanged()
        {
            switch (m_NotificationBehavior)
            {
                case PlayerNotifications.SendMessages:
                    gameObject.SendMessage(ControlsChangedMessage, this, SendMessageOptions.DontRequireReceiver);
                    break;
                case PlayerNotifications.BroadcastMessages:
                    gameObject.BroadcastMessage(ControlsChangedMessage, this, SendMessageOptions.DontRequireReceiver);
                    break;
                case PlayerNotifications.InvokeUnityEvents:
                    m_ControlsChangedEvent?.Invoke(this);
                    break;
                case PlayerNotifications.InvokeCSharpEvents:
                    m_OnControlsChanged?.Invoke(this);
                    break;
            }
        }

        public TDevice GetDevice<TDevice>() where TDevice : InputDevice
        {
            var devs = devices;
            for (int i = 0; i < devs.Count; i++)
            {
                if (devs[i] is TDevice typed)
                    return typed;
            }
            return null;
        }

        public void DebugLogAction(InputAction.CallbackContext context)
        {
            Debug.Log(context.ToString());
        }

        public static PlayerInput GetPlayerByIndex(int playerIndex)
        {
            for (int i = 0; i < s_AllActivePlayersCount; i++)
            {
                if (s_AllActivePlayers[i] != null && s_AllActivePlayers[i].m_PlayerIndex == playerIndex)
                    return s_AllActivePlayers[i];
            }
            return null;
        }

        public static PlayerInput FindFirstPairedToDevice(InputDevice device)
        {
            if (device == null) return null;
            for (int i = 0; i < s_AllActivePlayersCount; i++)
            {
                var p = s_AllActivePlayers[i];
                if (p == null) continue;
                var devs = p.devices;
                for (int j = 0; j < devs.Count; j++)
                {
                    if (devs[j] == device)
                        return p;
                }
            }
            return null;
        }

        public static PlayerInput Instantiate(GameObject prefab, int playerIndex = -1, string controlScheme = null, int splitScreenIndex = -1, InputDevice pairWithDevice = default)
        {
            return Instantiate(prefab, playerIndex, controlScheme, splitScreenIndex,
                pairWithDevice != null ? new[] { pairWithDevice } : null);
        }

        public static PlayerInput Instantiate(GameObject prefab, int playerIndex = -1, string controlScheme = null, int splitScreenIndex = -1, params InputDevice[] pairWithDevices)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            s_InitPlayerIndex = playerIndex;
            s_InitSplitScreenIndex = splitScreenIndex;
            s_InitControlScheme = controlScheme;
            s_InitPairWithDevices = pairWithDevices;

            try
            {
                var instance = UnityEngine.Object.Instantiate(prefab);
                if (!instance.activeSelf)
                    instance.SetActive(true);

                var playerInput = instance.GetComponentInChildren<PlayerInput>(true);
                return playerInput;
            }
            finally
            {
                s_InitPlayerIndex = -1;
                s_InitSplitScreenIndex = -1;
                s_InitControlScheme = null;
                s_InitPairWithDevices = null;
            }
        }

        private static int FindNextAvailablePlayerIndex()
        {
            int idx = 0;
            while (GetPlayerByIndex(idx) != null)
                idx++;
            return idx;
        }

        private static void RegisterActivePlayer(PlayerInput player)
        {
            for (int i = 0; i < s_AllActivePlayersCount; i++)
                if (s_AllActivePlayers[i] == player) return;

            if (s_AllActivePlayersCount >= s_AllActivePlayers.Length)
                Array.Resize(ref s_AllActivePlayers, s_AllActivePlayers.Length * 2);
            s_AllActivePlayers[s_AllActivePlayersCount++] = player;
        }

        private static void UnregisterActivePlayer(PlayerInput player)
        {
            for (int i = 0; i < s_AllActivePlayersCount; i++)
            {
                if (s_AllActivePlayers[i] == player)
                {
                    for (int j = i; j < s_AllActivePlayersCount - 1; j++)
                        s_AllActivePlayers[j] = s_AllActivePlayers[j + 1];
                    s_AllActivePlayers[--s_AllActivePlayersCount] = null;
                    return;
                }
            }
        }

        [Serializable]
        public unsafe partial class ActionEvent : UnityEvent<InputAction.CallbackContext>
        {
            [SerializeField] internal string m_ActionId;
            [SerializeField] internal string m_ActionName;

            public string actionId => m_ActionId;
            public string actionName => m_ActionName;

            public ActionEvent() { }

            public ActionEvent(Guid actionGUID, string name = null)
            {
                m_ActionId = actionGUID.ToString();
                m_ActionName = name;
            }

            public ActionEvent(InputAction action)
            {
                if (action == null)
                    throw new ArgumentNullException(nameof(action));
                m_ActionId = action.id.ToString();
                m_ActionName = action.actionMap != null ? $"{action.actionMap.name}/{action.name}" : action.name;
            }
        }

        [Serializable]
        public unsafe partial class ControlsChangedEvent : UnityEvent<PlayerInput>
        {
            public ControlsChangedEvent() { }
        }

        [Serializable]
        public unsafe partial class DeviceLostEvent : UnityEvent<PlayerInput>
        {
            public DeviceLostEvent() { }
        }

        [Serializable]
        public unsafe partial class DeviceRegainedEvent : UnityEvent<PlayerInput>
        {
            public DeviceRegainedEvent() { }
        }
    }
}
