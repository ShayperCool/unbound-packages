// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using UnityEngine.Events;

namespace UnityEngine.InputSystem
{
    public unsafe partial class PlayerInputManager : MonoBehaviour
    {
        public const string PlayerJoinedMessage = "OnPlayerJoined";
        public const string PlayerLeftMessage = "OnPlayerLeft";

        [SerializeField] internal PlayerNotifications m_NotificationBehavior;
        [SerializeField] internal int m_MaxPlayerCount = -1;
        [SerializeField] internal bool m_AllowJoining = true;
        [SerializeField] internal PlayerJoinBehavior m_JoinBehavior;
        [SerializeField] internal PlayerJoinedEvent m_PlayerJoinedEvent;
        [SerializeField] internal PlayerLeftEvent m_PlayerLeftEvent;
        [SerializeField] internal InputActionProperty m_JoinAction;
        [SerializeField] internal GameObject m_PlayerPrefab;
        [SerializeField] internal bool m_SplitScreen;
        [SerializeField] internal bool m_MaintainAspectRatioInSplitScreen;
        [SerializeField] internal int m_FixedNumberOfSplitScreens = -1;
        [SerializeField] internal Rect m_SplitScreenRect = new Rect(0, 0, 1, 1);

        private Action<PlayerInput> m_OnPlayerJoined;
        private Action<PlayerInput> m_OnPlayerLeft;

        public event Action<PlayerInput> onPlayerJoined
        {
            add => m_OnPlayerJoined += value;
            remove => m_OnPlayerJoined -= value;
        }

        public event Action<PlayerInput> onPlayerLeft
        {
            add => m_OnPlayerLeft += value;
            remove => m_OnPlayerLeft -= value;
        }

        public static PlayerInputManager instance { get; private set; }

        public bool splitScreen
        {
            get => m_SplitScreen;
            set => m_SplitScreen = value;
        }

        public bool maintainAspectRatioInSplitScreen => m_MaintainAspectRatioInSplitScreen;
        public int fixedNumberOfSplitScreens => m_FixedNumberOfSplitScreens;
        public Rect splitScreenArea => m_SplitScreenRect;
        public int playerCount => PlayerInput.all.Count;
        public int maxPlayerCount => m_MaxPlayerCount;
        public bool joiningEnabled => m_AllowJoining;

        public PlayerJoinBehavior joinBehavior
        {
            get => m_JoinBehavior;
            set => m_JoinBehavior = value;
        }

        public InputActionProperty joinAction
        {
            get => m_JoinAction;
            set => m_JoinAction = value;
        }

        public PlayerNotifications notificationBehavior
        {
            get => m_NotificationBehavior;
            set => m_NotificationBehavior = value;
        }

        public PlayerJoinedEvent playerJoinedEvent
        {
            get
            {
                if (m_PlayerJoinedEvent == null) m_PlayerJoinedEvent = new PlayerJoinedEvent();
                return m_PlayerJoinedEvent;
            }
        }

        public PlayerLeftEvent playerLeftEvent
        {
            get
            {
                if (m_PlayerLeftEvent == null) m_PlayerLeftEvent = new PlayerLeftEvent();
                return m_PlayerLeftEvent;
            }
        }

        public GameObject playerPrefab
        {
            get => m_PlayerPrefab;
            set => m_PlayerPrefab = value;
        }

        public PlayerInputManager() { }

        private void OnEnable()
        {
            if (instance == null)
                instance = this;
        }

        private void OnDisable()
        {
            if (instance == this)
                instance = null;
        }

        public void EnableJoining()
        {
            m_AllowJoining = true;
        }

        public void DisableJoining()
        {
            m_AllowJoining = false;
        }

        public void JoinPlayerFromAction(InputAction.CallbackContext context)
        {
            if (!m_AllowJoining) return;
            var device = context.control?.device;
            JoinPlayer(pairWithDevice: device);
        }

        public void JoinPlayerFromActionIfNotAlreadyJoined(InputAction.CallbackContext context)
        {
            if (!m_AllowJoining) return;
            var device = context.control?.device;
            if (device != null && PlayerInput.FindFirstPairedToDevice(device) != null)
                return;
            JoinPlayer(pairWithDevice: device);
        }

        public PlayerInput JoinPlayer(int playerIndex = -1, int splitScreenIndex = -1, string controlScheme = null, InputDevice pairWithDevice = default)
        {
            return JoinPlayer(playerIndex, splitScreenIndex, controlScheme,
                pairWithDevice != null ? new[] { pairWithDevice } : null);
        }

        public PlayerInput JoinPlayer(int playerIndex = -1, int splitScreenIndex = -1, string controlScheme = null, params InputDevice[] pairWithDevices)
        {
            if (m_PlayerPrefab == null)
                return null;
            if (m_MaxPlayerCount >= 0 && playerCount >= m_MaxPlayerCount)
                return null;

            return PlayerInput.Instantiate(m_PlayerPrefab, playerIndex, controlScheme, splitScreenIndex, pairWithDevices);
        }

        internal void NotifyPlayerJoined(PlayerInput player)
        {
            if (player == null) return;
            switch (m_NotificationBehavior)
            {
                case PlayerNotifications.SendMessages:
                    gameObject.SendMessage(PlayerJoinedMessage, player, SendMessageOptions.DontRequireReceiver);
                    break;
                case PlayerNotifications.BroadcastMessages:
                    gameObject.BroadcastMessage(PlayerJoinedMessage, player, SendMessageOptions.DontRequireReceiver);
                    break;
                case PlayerNotifications.InvokeUnityEvents:
                    m_PlayerJoinedEvent?.Invoke(player);
                    break;
                case PlayerNotifications.InvokeCSharpEvents:
                    m_OnPlayerJoined?.Invoke(player);
                    break;
            }
        }

        internal void NotifyPlayerLeft(PlayerInput player)
        {
            if (player == null) return;
            switch (m_NotificationBehavior)
            {
                case PlayerNotifications.SendMessages:
                    gameObject.SendMessage(PlayerLeftMessage, player, SendMessageOptions.DontRequireReceiver);
                    break;
                case PlayerNotifications.BroadcastMessages:
                    gameObject.BroadcastMessage(PlayerLeftMessage, player, SendMessageOptions.DontRequireReceiver);
                    break;
                case PlayerNotifications.InvokeUnityEvents:
                    m_PlayerLeftEvent?.Invoke(player);
                    break;
                case PlayerNotifications.InvokeCSharpEvents:
                    m_OnPlayerLeft?.Invoke(player);
                    break;
            }
        }

        [Serializable]
        public unsafe partial class PlayerJoinedEvent : UnityEvent<PlayerInput>
        {
            public PlayerJoinedEvent() { }
        }

        [Serializable]
        public unsafe partial class PlayerLeftEvent : UnityEvent<PlayerInput>
        {
            public PlayerLeftEvent() { }
        }
    }
}
