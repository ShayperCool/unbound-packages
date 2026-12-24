using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Unity.Netcode
{
    [AddComponentMenu("Netcode/Network Manager", -100)]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/manual/components/core/networkmanager.html")]
    public class NetworkManager : MonoBehaviour, INetworkUpdateSystem
    {
        public const ulong ServerClientId = 0UL;

        public struct ConnectionApprovalRequest
        {
            public ulong ClientNetworkId;
            public byte[] Payload;
        }

        public class ConnectionApprovalResponse
        {
            public bool Approved;
            public bool CreatePlayerObject;
            public uint? PlayerPrefabHash;
            public Vector3? Position;
            public Quaternion? Rotation;
            public bool Pending;
            public string Reason;

            public ConnectionApprovalResponse() { }
        }

        public delegate GameObject OnFetchLocalPlayerPrefabToSpawnDelegateHandler();
        public delegate void OnSessionOwnerPromotedDelegateHandler(ulong sessionOwnerPromoted);
        public delegate void ReanticipateDelegate(double lastRoundTripTime);

        internal class NetcodeAnalytics
        {
        }

        internal interface INetworkManagerHelper
        {
            NetcodeAnalytics Analytics();
        }

        internal delegate void RpcReceiveHandler(NetworkBehaviour target, FastBufferReader reader, __RpcParams rpcParams);

        internal static readonly Dictionary<uint, RpcReceiveHandler> __rpc_func_table = new Dictionary<uint, RpcReceiveHandler>(256);

        internal static void __rpc_register(uint rpcId, RpcReceiveHandler handler)
        {
            __rpc_func_table[rpcId] = handler;
        }

        internal static uint __rpc_compute_generic_id(Type declaringType, string methodSig)
        {
            string typeName = declaringType != null ? (declaringType.FullName ?? declaringType.Name) : string.Empty;
            return NetcodeHashing.Hash32(typeName + "::" + methodSig);
        }

        private enum WireMessageType : byte
        {
            ConnectionRequest = 1,
            ConnectionApproved = 2,
            ConnectionDenied = 3,
            DisconnectReason = 4,
            CreateObject = 5,
            DestroyObject = 6,
            ChangeOwnership = 7,
            ParentSync = 8,
            NetworkVariableDelta = 9,
            RpcMessage = 10,
            NamedCustomMessage = 11,
            UnnamedCustomMessage = 12,
            TimeSync = 13,
            SceneLoad = 14,
            NetworkTransformState = 15,
            NetworkAnimatorState = 16,
        }

        private struct DeferredRpcItem
        {
            public NetworkBehaviour Target;
            public uint RpcId;
            public byte[] Payload;
            public __RpcParams RpcParams;
        }

        private static NetworkManager s_Singleton;
        public static NetworkManager Singleton => s_Singleton;

        public static event Action<NetworkManager> OnInstantiated;
        public static event Action<NetworkManager> OnDestroying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_Singleton = null;
            OnInstantiated = null;
            OnDestroying = null;
        }

        // Serialized fields matching serialization-contract.json exactly
        [SerializeField] public bool NetworkManagerExpanded = true;
        [SerializeField] public NetworkConfig NetworkConfig = new NetworkConfig();
        [SerializeField] public bool RunInBackground = true;
        [SerializeField] public LogLevel LogLevel = LogLevel.Normal;

        // Non-serialized public fields
        [NonSerialized] public OnFetchLocalPlayerPrefabToSpawnDelegateHandler OnFetchLocalPlayerPrefabToSpawn;
        [NonSerialized] public readonly Dictionary<ulong, PendingClient> PendingClients = new Dictionary<ulong, PendingClient>(16);
        [NonSerialized] public RpcTarget RpcTarget;

        // Per-instance managers & state (100% isolated for multi-instance in-process Host+Client tests)
        private NetworkSpawnManager m_SpawnManager;
        private NetworkSceneManager m_SceneManager;
        private CustomMessagingManager m_CustomMessagingManager;
        private NetworkPrefabHandler m_PrefabHandler;
        private NetworkTickSystem m_NetworkTickSystem;
        private NetworkTimeSystem m_NetworkTimeSystem;
        private NetworkConnectionManager m_ConnectionManager;
        private NetworkBehaviourUpdater m_BehaviourUpdater;

        private readonly Dictionary<ulong, NetworkClient> m_ConnectedClients = new Dictionary<ulong, NetworkClient>(16);
        private readonly List<NetworkClient> m_ConnectedClientsList = new List<NetworkClient>(16);
        private readonly List<ulong> m_ConnectedClientsIds = new List<ulong>(16);
        private readonly Dictionary<ulong, int> m_PeerMtus = new Dictionary<ulong, int>(16);
        private readonly Dictionary<ulong, PendingApprovalEntry> m_PendingApprovals = new Dictionary<ulong, PendingApprovalEntry>(8);
        private readonly List<ulong> m_ScratchIds = new List<ulong>(16);
        private readonly List<ulong> m_ApprovalScratchIds = new List<ulong>(8);
        private readonly List<NetworkBehaviour> m_DirtyBehaviours = new List<NetworkBehaviour>(32);
        private readonly List<NetworkBehaviour> m_DeferredDirtyBehaviours = new List<NetworkBehaviour>(16);
        private readonly List<NetworkObject> m_DeferredDespawns = new List<NetworkObject>(8);
        private readonly List<DeferredRpcItem> m_DeferredLocalRpcs = new List<DeferredRpcItem>(8);
        private readonly List<NetworkTransform> m_ActiveTransforms = new List<NetworkTransform>(32);
        private readonly List<NetworkAnimator> m_ActiveAnimators = new List<NetworkAnimator>(16);

        private FastBufferWriter m_SendScratchWriter;
        private byte[] m_SendScratchArray;
        private bool m_Initialized;
        private bool m_IsServer;
        private bool m_IsClient;
        private bool m_IsHost;
        private bool m_IsListening;
        private bool m_IsConnectedClient;
        private bool m_IsApproved;
        private bool m_ServerIsHost;
        private bool m_ShutdownInProgress;
        private ulong m_LocalClientId;
        private ulong m_CurrentSessionOwner;
        private string m_DisconnectReason = string.Empty;
        private string m_ConnectedHostname = string.Empty;
        private int m_MaximumTransmissionUnitSize = 1400;
        private int m_MaximumFragmentedMessageSize = 65536;
        private NetworkTransport m_ActiveTransport;
        private bool m_TransportSubscribed;

        private struct PendingApprovalEntry
        {
            public ulong ClientId;
            public ConnectionApprovalResponse Response;
            public bool IsHostLocal;
        }

        // Properties
        public bool AutoSpawnPlayerPrefabClientSide => NetworkConfig != null && NetworkConfig.AutoSpawnPlayerPrefabClientSide;
        public bool CMBServiceConnection => NetworkConfig != null && NetworkConfig.UseCMBService;
        public IReadOnlyDictionary<ulong, NetworkClient> ConnectedClients => m_ConnectedClients;
        public IReadOnlyList<ulong> ConnectedClientsIds => m_ConnectedClientsIds;
        public IReadOnlyList<NetworkClient> ConnectedClientsList => m_ConnectedClientsList;
        public string ConnectedHostname => m_ConnectedHostname;
        public Action<ConnectionApprovalRequest, ConnectionApprovalResponse> ConnectionApprovalCallback { get; set; }
        public ulong CurrentSessionOwner => m_CurrentSessionOwner;
        public CustomMessagingManager CustomMessagingManager => m_CustomMessagingManager;
        public bool DAHost => DistributedAuthorityMode && m_IsHost;
        public NetworkTransport.DisconnectEvents DisconnectEvent => m_ActiveTransport != null ? m_ActiveTransport.DisconnectEvent : NetworkTransport.DisconnectEvents.TransportShutdown;
        public string DisconnectReason => m_DisconnectReason;
        public bool DistributedAuthorityMode => NetworkConfig != null && NetworkConfig.NetworkTopology == NetworkTopologyTypes.DistributedAuthority;
        public bool IsApproved => m_IsApproved;
        public bool IsClient => m_IsClient;
        public bool IsConnectedClient => m_IsConnectedClient;
        public bool IsHost => m_IsHost;
        public bool IsListening => m_IsListening;
        public bool IsServer => m_IsServer;
        public NetworkClient LocalClient => m_ConnectedClients.TryGetValue(m_LocalClientId, out var c) ? c : null;
        public ulong LocalClientId => m_LocalClientId;
        public NetworkTime LocalTime => m_NetworkTickSystem != null ? m_NetworkTickSystem.LocalTime : default;
        public int MaximumFragmentedMessageSize { get => m_MaximumFragmentedMessageSize; set => m_MaximumFragmentedMessageSize = value; }
        public int MaximumTransmissionUnitSize { get => m_MaximumTransmissionUnitSize; set => m_MaximumTransmissionUnitSize = value; }
        public NetworkTickSystem NetworkTickSystem => m_NetworkTickSystem;
        public NetworkTimeSystem NetworkTimeSystem => m_NetworkTimeSystem;
        public NetworkPrefabHandler PrefabHandler => m_PrefabHandler ??= new NetworkPrefabHandler { NetworkManager = this };
        public NetworkSceneManager SceneManager => m_SceneManager;
        public bool ServerIsHost => m_ServerIsHost;
        public NetworkTime ServerTime => m_NetworkTickSystem != null ? m_NetworkTickSystem.ServerTime : default;
        public bool ShutdownInProgress => m_ShutdownInProgress;
        public NetworkSpawnManager SpawnManager => m_SpawnManager;

        // Events
        public event Action<ulong> OnClientConnectedCallback;
        public event Action<ulong> OnClientDisconnectCallback;
        public event Action OnClientStarted;
        public event Action<bool> OnClientStopped;
        public event Action<NetworkManager, ConnectionEventData> OnConnectionEvent;
        public event Action OnPreShutdown;
        public event ReanticipateDelegate OnReanticipate;
        public event Action OnServerStarted;
        public event Action<bool> OnServerStopped;
        public event OnSessionOwnerPromotedDelegateHandler OnSessionOwnerPromoted;
        public event Action OnTransportFailure;

        public NetworkManager()
        {
            RpcTarget = new RpcTarget(this);
        }

        private void EnsureCoreInitialized()
        {
            if (m_Initialized) return;
            m_Initialized = true;
            NetworkConfig ??= new NetworkConfig();
            NetworkConfig.Prefabs ??= new NetworkPrefabs();
            RpcTarget ??= new RpcTarget(this);
            m_PrefabHandler ??= new NetworkPrefabHandler { NetworkManager = this };
            m_ConnectionManager ??= new NetworkConnectionManager();
            m_BehaviourUpdater ??= new NetworkBehaviourUpdater();
        }

        protected virtual void Awake()
        {
            EnsureCoreInitialized();
            if (s_Singleton == null)
            {
                s_Singleton = this;
            }
            OnInstantiated?.Invoke(this);
        }

        protected virtual void OnEnable()
        {
            EnsureCoreInitialized();
            if (s_Singleton == null)
            {
                s_Singleton = this;
            }
        }

        protected virtual void OnValidateComponent()
        {
        }

        public void SetSingleton()
        {
            s_Singleton = this;
        }

        public void AddNetworkPrefab(GameObject prefab)
        {
            EnsureCoreInitialized();
            if (prefab == null) return;
            if (!prefab.TryGetComponent<NetworkObject>(out var no))
            {
                NetworkLog.LogError($"Cannot add prefab '{prefab.name}' without a NetworkObject component.");
                return;
            }
            if (no.GlobalObjectIdHash == 0u)
            {
                no.GlobalObjectIdHash = NetcodeHashing.Hash32(prefab.name + "_" + prefab.GetInstanceID());
            }
            NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = prefab });
        }

        public void RemoveNetworkPrefab(GameObject prefab)
        {
            EnsureCoreInitialized();
            if (prefab == null) return;
            NetworkConfig.Prefabs.Remove(prefab);
        }

        public GameObject GetNetworkPrefabOverride(GameObject gameObject)
        {
            EnsureCoreInitialized();
            return PrefabHandler.GetNetworkPrefabOverride(gameObject);
        }

        internal GameObject ResolvePrefabByHash(uint prefabHash)
        {
            if (NetworkConfig == null) return null;
            if (NetworkConfig.PlayerPrefab != null
                && NetworkConfig.PlayerPrefab.TryGetComponent<NetworkObject>(out var pno)
                && pno.PrefabIdHash == prefabHash)
            {
                return NetworkConfig.PlayerPrefab;
            }
            return NetworkConfig.Prefabs?.GetPrefabByHash(prefabHash);
        }

        public ulong GetClientIdFromTransportId(ulong transportId) => transportId;
        public ulong GetTransportIdFromClientId(ulong clientId) => clientId;

        public int GetPeerMTU(ulong clientId)
        {
            return m_PeerMtus.TryGetValue(clientId, out int mtu) ? mtu : m_MaximumTransmissionUnitSize;
        }

        public void SetPeerMTU(ulong clientId, int size)
        {
            m_PeerMtus[clientId] = size;
        }

        internal bool TryGetConnectedClient(ulong clientId, out NetworkClient client)
        {
            return m_ConnectedClients.TryGetValue(clientId, out client);
        }

        private bool InitializeSession(bool server, bool client)
        {
            EnsureCoreInitialized();
            if (m_IsListening)
            {
                NetworkLog.LogError("NetworkManager is already listening.");
                return false;
            }
            if (NetworkConfig.NetworkTransport == null)
            {
                NetworkLog.LogError("NetworkConfig.NetworkTransport is null.");
                return false;
            }

            if (RunInBackground)
            {
                Application.runInBackground = true;
            }

            // Merge any prefabs from NetworkPrefabsLists and legacy OldPrefabList
            if (NetworkConfig.Prefabs.NetworkPrefabsLists != null && NetworkConfig.Prefabs.NetworkPrefabsLists.Count > 0)
            {
                // Preserve any already-added runtime prefabs
                var existing = new List<NetworkPrefab>(NetworkConfig.Prefabs.Prefabs);
                NetworkConfig.Prefabs.Initialize(false);
                for (int i = 0; i < existing.Count; i++)
                {
                    NetworkConfig.Prefabs.Add(existing[i]);
                }
            }
            if (NetworkConfig.OldPrefabList != null)
            {
                for (int i = 0; i < NetworkConfig.OldPrefabList.Count; i++)
                {
                    if (NetworkConfig.OldPrefabList[i] != null)
                    {
                        NetworkConfig.Prefabs.Add(NetworkConfig.OldPrefabList[i]);
                    }
                }
            }

            m_SpawnManager = new NetworkSpawnManager(this);
            m_SceneManager = NetworkConfig.EnableSceneManagement ? new NetworkSceneManager(this) : null;
            m_CustomMessagingManager = new CustomMessagingManager(this);

            uint tickRate = NetworkConfig.TickRate == 0u ? 30u : NetworkConfig.TickRate;
            double now = Time.realtimeSinceStartup;
            m_NetworkTimeSystem = server ? NetworkTimeSystem.ServerTimeSystem() : new NetworkTimeSystem(0.05, 0.05);
            m_NetworkTimeSystem.Reset(now, 0.0);
            m_NetworkTickSystem = new NetworkTickSystem(tickRate, m_NetworkTimeSystem.LocalTime, m_NetworkTimeSystem.ServerTime);
            m_NetworkTickSystem.Tick += OnNetworkTick;

            if (!m_SendScratchWriter.IsInitialized)
            {
                m_SendScratchWriter = new FastBufferWriter(4096, Allocator.Persistent, 262144);
            }
            m_SendScratchArray ??= new byte[4096];

            m_ConnectedClients.Clear();
            m_ConnectedClientsList.Clear();
            m_ConnectedClientsIds.Clear();
            PendingClients.Clear();
            m_PendingApprovals.Clear();
            m_DirtyBehaviours.Clear();
            m_DeferredDirtyBehaviours.Clear();
            m_DeferredDespawns.Clear();
            m_DeferredLocalRpcs.Clear();
            m_ActiveTransforms.Clear();
            m_ActiveAnimators.Clear();
            m_DisconnectReason = string.Empty;

            m_ActiveTransport = NetworkConfig.NetworkTransport;
            m_ActiveTransport.Initialize(this);
            SubscribeTransport();

            m_IsServer = server;
            m_IsClient = client;
            m_IsHost = server && client;
            m_ServerIsHost = m_IsHost;
            m_IsListening = true;
            m_ConnectionManager.InternalIsListening = true;
            m_ShutdownInProgress = false;

            this.RegisterNetworkUpdate(NetworkUpdateStage.EarlyUpdate);
            this.RegisterNetworkUpdate(NetworkUpdateStage.PreUpdate);
            this.RegisterNetworkUpdate(NetworkUpdateStage.Update);
            this.RegisterNetworkUpdate(NetworkUpdateStage.PostLateUpdate);

            return true;
        }

        private void SubscribeTransport()
        {
            if (m_ActiveTransport != null && !m_TransportSubscribed)
            {
                m_ActiveTransport.OnTransportEvent += HandleTransportEvent;
                m_TransportSubscribed = true;
            }
        }

        private void UnsubscribeTransport()
        {
            if (m_ActiveTransport != null && m_TransportSubscribed)
            {
                m_ActiveTransport.OnTransportEvent -= HandleTransportEvent;
                m_TransportSubscribed = false;
            }
        }

        public bool StartServer()
        {
            if (!InitializeSession(server: true, client: false)) return false;

            if (!m_ActiveTransport.StartServer())
            {
                Shutdown(true);
                return false;
            }

            m_LocalClientId = ServerClientId;
            m_CurrentSessionOwner = ServerClientId;
            OnServerStarted?.Invoke();
            return true;
        }

        public bool StartHost()
        {
            if (!InitializeSession(server: true, client: true)) return false;

            if (!m_ActiveTransport.StartServer())
            {
                Shutdown(true);
                return false;
            }

            m_LocalClientId = ServerClientId;
            m_CurrentSessionOwner = ServerClientId;
            m_IsConnectedClient = true;
            m_IsApproved = true;

            OnServerStarted?.Invoke();
            OnClientStarted?.Invoke();

            if (NetworkConfig.ConnectionApproval && ConnectionApprovalCallback != null)
            {
                var req = new ConnectionApprovalRequest
                {
                    ClientNetworkId = ServerClientId,
                    Payload = NetworkConfig.ConnectionData,
                };
                var res = new ConnectionApprovalResponse { Approved = false, Pending = false };
                ConnectionApprovalCallback.Invoke(req, res);
                if (res.Pending)
                {
                    PendingClients[ServerClientId] = new PendingClient { InternalClientId = ServerClientId, InternalState = PendingClient.State.PendingApproval };
                    m_PendingApprovals[ServerClientId] = new PendingApprovalEntry { ClientId = ServerClientId, Response = res, IsHostLocal = true };
                }
                else
                {
                    FinalizeClientApproval(ServerClientId, res, isHostLocal: true);
                }
            }
            else
            {
                var autoRes = new ConnectionApprovalResponse
                {
                    Approved = true,
                    CreatePlayerObject = NetworkConfig.PlayerPrefab != null,
                };
                FinalizeClientApproval(ServerClientId, autoRes, isHostLocal: true);
            }

            return true;
        }

        public bool StartClient()
        {
            if (!InitializeSession(server: false, client: true)) return false;

            if (!m_ActiveTransport.StartClient())
            {
                Shutdown(true);
                return false;
            }

            m_IsConnectedClient = false;
            m_IsApproved = false;
            OnClientStarted?.Invoke();
            return true;
        }

        public void DisconnectClient(ulong clientId)
        {
            DisconnectClient(clientId, null);
        }

        public void DisconnectClient(ulong clientId, string reason = null)
        {
            if (!m_IsListening || !m_IsServer) return;
            if (clientId == ServerClientId) return;

            if (!string.IsNullOrEmpty(reason))
            {
                SendDisconnectReasonMessage(clientId, reason);
                m_ActiveTransport?.PostLateUpdate();
            }

            m_ActiveTransport?.DisconnectRemoteClient(clientId);
            HandleRemoteClientDisconnectedOnServer(clientId);
        }

        public void Shutdown(bool discardMessageQueue = false)
        {
            if (!m_IsListening && !m_ShutdownInProgress) return;
            if (m_ShutdownInProgress) return;

            m_ShutdownInProgress = true;
            bool wasHost = m_IsHost;
            bool wasServer = m_IsServer;
            bool wasClient = m_IsClient;

            OnPreShutdown?.Invoke();

            this.UnregisterAllNetworkUpdates();
            UnsubscribeTransport();

            m_SpawnManager?.DespawnAllAndClear(destroyObjects: true);
            m_SceneManager?.Dispose();
            m_SceneManager = null;
            m_CustomMessagingManager?.Clear();

            if (m_NetworkTickSystem != null)
            {
                m_NetworkTickSystem.Tick -= OnNetworkTick;
            }

            m_ActiveTransport?.Shutdown();
            m_ActiveTransport = null;

            m_ConnectedClients.Clear();
            m_ConnectedClientsList.Clear();
            m_ConnectedClientsIds.Clear();
            PendingClients.Clear();
            m_PendingApprovals.Clear();
            m_DirtyBehaviours.Clear();
            m_DeferredDirtyBehaviours.Clear();
            m_DeferredDespawns.Clear();
            m_DeferredLocalRpcs.Clear();
            m_ActiveTransforms.Clear();
            m_ActiveAnimators.Clear();

            m_IsListening = false;
            m_IsServer = false;
            m_IsClient = false;
            m_IsHost = false;
            m_IsConnectedClient = false;
            m_IsApproved = false;
            m_ServerIsHost = false;
            if (m_ConnectionManager != null) m_ConnectionManager.InternalIsListening = false;

            if (wasClient) OnClientStopped?.Invoke(wasHost);
            if (wasServer) OnServerStopped?.Invoke(wasHost);

            m_ShutdownInProgress = false;
        }

        protected virtual void OnDestroy()
        {
            OnDestroying?.Invoke(this);
            if (m_IsListening)
            {
                Shutdown(true);
            }
            if (m_SendScratchWriter.IsInitialized)
            {
                m_SendScratchWriter.Dispose();
            }
            if (s_Singleton == this)
            {
                s_Singleton = null;
            }
        }

        // ---- NetworkUpdateLoop ----

        public void NetworkUpdate(NetworkUpdateStage updateStage)
        {
            if (!m_IsListening) return;

            switch (updateStage)
            {
                case NetworkUpdateStage.EarlyUpdate:
                {
                    m_ActiveTransport?.EarlyUpdate();
                    if (!m_IsListening) return;

                    ProcessPendingApprovals();

                    double dt = Time.unscaledDeltaTime;
                    if (dt > 0.0 && m_NetworkTimeSystem != null && m_NetworkTickSystem != null)
                    {
                        m_NetworkTimeSystem.Advance(dt);
                        m_NetworkTickSystem.UpdateTick(m_NetworkTimeSystem.LocalTime, m_NetworkTimeSystem.ServerTime);
                    }
                    break;
                }

                case NetworkUpdateStage.PreUpdate:
                {
                    FlushDeferredLocalRpcs();
                    break;
                }

                case NetworkUpdateStage.Update:
                {
                    for (int i = 0; i < m_ActiveTransforms.Count; i++)
                    {
                        var nt = m_ActiveTransforms[i];
                        if (nt != null && nt.IsSpawned)
                        {
                            nt.UpdateInterpolation(Time.deltaTime);
                        }
                    }
                    break;
                }

                case NetworkUpdateStage.PostLateUpdate:
                {
                    FlushDirtyNetworkVariables();
                    m_ActiveTransport?.PostLateUpdate();
                    break;
                }
            }
        }

        private void OnNetworkTick()
        {
            if (!m_IsListening) return;

            // Process deferred despawns
            if (m_DeferredDespawns.Count > 0)
            {
                int curTick = m_NetworkTickSystem.LocalTime.Tick;
                for (int i = m_DeferredDespawns.Count - 1; i >= 0; i--)
                {
                    var obj = m_DeferredDespawns[i];
                    if (obj == null || !obj.IsSpawned)
                    {
                        m_DeferredDespawns.RemoveAt(i);
                        continue;
                    }
                    if (curTick >= obj.m_DeferDespawnTargetTick)
                    {
                        m_DeferredDespawns.RemoveAt(i);
                        bool proceed = obj.OnDeferredDespawnComplete == null || obj.OnDeferredDespawnComplete.Invoke();
                        if (proceed && obj.IsSpawned)
                        {
                            obj.Despawn(obj.m_DeferDespawnDestroy);
                        }
                    }
                }
            }

            // Replicate NetworkTransforms
            for (int i = 0; i < m_ActiveTransforms.Count; i++)
            {
                var nt = m_ActiveTransforms[i];
                if (nt != null && nt.IsSpawned)
                {
                    nt.OnNetworkTickReplication();
                }
            }

            // Replicate NetworkAnimators
            for (int i = 0; i < m_ActiveAnimators.Count; i++)
            {
                var na = m_ActiveAnimators[i];
                if (na != null && na.IsSpawned)
                {
                    na.OnNetworkTickReplication();
                }
            }

            // Replicate dirty NetworkVariables
            FlushDirtyNetworkVariables();
        }

        internal void RegisterActiveAnimator(NetworkAnimator na)
        {
            if (na != null && !m_ActiveAnimators.Contains(na))
            {
                m_ActiveAnimators.Add(na);
            }
        }

        internal void UnregisterActiveAnimator(NetworkAnimator na)
        {
            m_ActiveAnimators.Remove(na);
        }

        internal void RegisterActiveTransform(NetworkTransform nt)
        {
            if (nt != null && !m_ActiveTransforms.Contains(nt))
            {
                m_ActiveTransforms.Add(nt);
            }
        }

        internal void UnregisterActiveTransform(NetworkTransform nt)
        {
            m_ActiveTransforms.Remove(nt);
        }

        internal void RegisterDeferredDespawn(NetworkObject obj)
        {
            if (obj != null && !m_DeferredDespawns.Contains(obj))
            {
                m_DeferredDespawns.Add(obj);
            }
        }

        internal void EnqueueDirtyBehaviour(NetworkBehaviour nb)
        {
            if (nb != null)
            {
                m_DirtyBehaviours.Add(nb);
            }
        }

        // ---- Low-level zero-alloc wire send helper ----

        private void SendScratchToClient(ulong clientId, NetworkDelivery delivery)
        {
            if (m_ActiveTransport == null || !m_SendScratchWriter.IsInitialized) return;
            int len = m_SendScratchWriter.Length;
            if (len <= 0) return;

            if (m_SendScratchArray == null || m_SendScratchArray.Length < len)
            {
                int newLen = Math.Max(len, (m_SendScratchArray?.Length ?? 4096) * 2);
                m_SendScratchArray = new byte[newLen];
            }

            unsafe
            {
                fixed (byte* dst = m_SendScratchArray)
                {
                    Unity.Collections.LowLevel.Unsafe.UnsafeUtility.MemCpy(dst, m_SendScratchWriter.GetUnsafePtr(), len);
                }
            }

            m_ActiveTransport.Send(clientId, new ArraySegment<byte>(m_SendScratchArray, 0, len), delivery);
        }

        private void BeginScratchMessage(WireMessageType type)
        {
            m_SendScratchWriter.Seek(0);
            m_SendScratchWriter.Truncate(0);
            m_SendScratchWriter.WriteByteSafe((byte)type);
        }

        // ---- Transport Event Handling ----

        private void HandleTransportEvent(NetworkEvent eventType, ulong clientId, ArraySegment<byte> payload, float receiveTime)
        {
            if (!m_IsListening) return;

            switch (eventType)
            {
                case NetworkEvent.Connect:
                    if (m_IsServer)
                    {
                        PendingClients[clientId] = new PendingClient
                        {
                            InternalClientId = clientId,
                            InternalState = PendingClient.State.PendingConnection,
                            ConnectStartTime = receiveTime,
                        };
                    }
                    else
                    {
                        // Client transport connected -> send ConnectionRequest
                        SendConnectionRequestToServer();
                    }
                    break;

                case NetworkEvent.Data:
                    if (payload.Array != null && payload.Count > 0)
                    {
                        ProcessIncomingMessage(clientId, payload);
                    }
                    break;

                case NetworkEvent.Disconnect:
                    if (m_IsServer)
                    {
                        HandleRemoteClientDisconnectedOnServer(clientId);
                    }
                    else
                    {
                        HandleLocalClientDisconnected();
                    }
                    break;

                case NetworkEvent.TransportFailure:
                    OnTransportFailure?.Invoke();
                    m_ConnectionManager?.InvokeTransportFailure();
                    Shutdown(true);
                    break;
            }
        }

        private void SendConnectionRequestToServer()
        {
            BeginScratchMessage(WireMessageType.ConnectionRequest);
            ulong cfgHash = NetworkConfig.GetConfig(cache: false);
            m_SendScratchWriter.WriteValueSafe(in cfgHash);
            m_SendScratchWriter.WriteValueSafe(in NetworkConfig.ProtocolVersion);
            byte[] connData = NetworkConfig.ConnectionData ?? Array.Empty<byte>();
            m_SendScratchWriter.WriteValueSafe(connData);
            SendScratchToClient(ServerClientId, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void SendDisconnectReasonMessage(ulong clientId, string reason)
        {
            BeginScratchMessage(WireMessageType.DisconnectReason);
            m_SendScratchWriter.WriteValueSafe(reason ?? string.Empty);
            SendScratchToClient(clientId, NetworkDelivery.ReliableSequenced);
        }

        private void ProcessPendingApprovals()
        {
            if (m_PendingApprovals.Count == 0) return;
            m_ApprovalScratchIds.Clear();
            foreach (var kv in m_PendingApprovals)
            {
                if (!kv.Value.Response.Pending)
                {
                    m_ApprovalScratchIds.Add(kv.Key);
                }
            }
            for (int i = 0; i < m_ApprovalScratchIds.Count; i++)
            {
                ulong cid = m_ApprovalScratchIds[i];
                if (m_PendingApprovals.TryGetValue(cid, out var entry))
                {
                    m_PendingApprovals.Remove(cid);
                    FinalizeClientApproval(cid, entry.Response, entry.IsHostLocal);
                }
            }
        }

        private void FinalizeClientApproval(ulong clientId, ConnectionApprovalResponse res, bool isHostLocal)
        {
            PendingClients.Remove(clientId);

            if (!res.Approved)
            {
                if (!isHostLocal)
                {
                    BeginScratchMessage(WireMessageType.ConnectionDenied);
                    m_SendScratchWriter.WriteValueSafe(res.Reason ?? string.Empty);
                    SendScratchToClient(clientId, NetworkDelivery.ReliableSequenced);
                    m_ActiveTransport?.PostLateUpdate();
                    m_ActiveTransport?.DisconnectRemoteClient(clientId);
                }
                else
                {
                    m_DisconnectReason = res.Reason ?? string.Empty;
                    Shutdown(true);
                }
                return;
            }

            var client = new NetworkClient
            {
                ClientId = clientId,
                NetworkManager = this,
                InternalIsSessionOwner = clientId == m_CurrentSessionOwner,
            };
            m_ConnectedClients[clientId] = client;
            m_ConnectedClientsList.Add(client);
            m_ConnectedClientsIds.Add(clientId);

            if (!isHostLocal)
            {
                // Flush pending NetworkVariable/NetworkList deltas to existing observers BEFORE adding
                // this newly joining client so it receives full state via WriteField and never gets
                // duplicate already-included delta events (2.14.0 invariant).
                FlushDirtyNetworkVariables();

                // Send ConnectionApproved to the newly approved client
                BeginScratchMessage(WireMessageType.ConnectionApproved);
                m_SendScratchWriter.WriteValueSafe(in clientId);
                double srvTime = m_NetworkTimeSystem.ServerTime;
                m_SendScratchWriter.WriteValueSafe(in srvTime);
                uint tr = NetworkConfig.TickRate;
                m_SendScratchWriter.WriteValueSafe(in tr);
                int peerCount = m_ConnectedClientsIds.Count;
                m_SendScratchWriter.WriteValueSafe(in peerCount);
                for (int i = 0; i < peerCount; i++)
                {
                    ulong pid = m_ConnectedClientsIds[i];
                    m_SendScratchWriter.WriteValueSafe(in pid);
                }
                SendScratchToClient(clientId, NetworkDelivery.ReliableFragmentedSequenced);

                // Replicate all currently spawned visible objects to this newly joined client
                foreach (var obj in m_SpawnManager.SpawnedObjectsList)
                {
                    if (obj == null || !obj.IsSpawned) continue;
                    if (obj.SpawnWithObservers && (obj.CheckObjectVisibility == null || obj.CheckObjectVisibility(clientId)))
                    {
                        obj.Observers.Add(clientId);
                        SendCreateObjectToClient(obj, clientId);
                    }
                }
            }

            // Optionally spawn player object
            if (res.CreatePlayerObject)
            {
                GameObject playerPrefab = res.PlayerPrefabHash.HasValue
                    ? ResolvePrefabByHash(res.PlayerPrefabHash.Value)
                    : NetworkConfig.PlayerPrefab;
                if (playerPrefab != null && playerPrefab.TryGetComponent<NetworkObject>(out var pno))
                {
                    m_SpawnManager.InstantiateAndSpawn(
                        pno,
                        ownerClientId: clientId,
                        destroyWithScene: false,
                        isPlayerObject: true,
                        position: res.Position ?? Vector3.zero,
                        rotation: res.Rotation ?? Quaternion.identity);
                }
            }

            FireConnectionEvent(ConnectionEvent.ClientConnected, clientId);
            OnClientConnectedCallback?.Invoke(clientId);
            m_ConnectionManager?.InvokeClientConnected(clientId);

            if (m_SceneManager != null)
            {
                m_SceneManager.NotifySynchronizeClient(clientId);
            }
        }

        private void HandleRemoteClientDisconnectedOnServer(ulong clientId)
        {
            PendingClients.Remove(clientId);
            m_PendingApprovals.Remove(clientId);

            if (!m_ConnectedClients.TryGetValue(clientId, out var client))
            {
                return;
            }

            // Despawn or return ownership of client-owned objects
            var owned = m_SpawnManager.GetClientOwnedObjects(clientId);
            for (int i = 0; i < owned.Length; i++)
            {
                var obj = owned[i];
                if (obj == null || !obj.IsSpawned) continue;
                if (obj.DontDestroyWithOwner)
                {
                    obj.ChangeOwnership(ServerClientId);
                }
                else
                {
                    obj.Despawn(true);
                }
            }

            // Remove client from all observers
            foreach (var obj in m_SpawnManager.SpawnedObjectsList)
            {
                obj?.Observers.Remove(clientId);
            }

            m_ConnectedClients.Remove(clientId);
            m_ConnectedClientsList.Remove(client);
            m_ConnectedClientsIds.Remove(clientId);

            FireConnectionEvent(ConnectionEvent.ClientDisconnected, clientId);
            OnClientDisconnectCallback?.Invoke(clientId);
            m_ConnectionManager?.InvokeClientDisconnected(clientId);
        }

        private void HandleLocalClientDisconnected()
        {
            ulong localId = m_LocalClientId;
            bool wasConnected = m_IsConnectedClient;
            m_IsConnectedClient = false;
            m_IsApproved = false;

            FireConnectionEvent(ConnectionEvent.ClientDisconnected, localId);
            OnClientDisconnectCallback?.Invoke(localId);
            m_ConnectionManager?.InvokeClientDisconnected(localId);

            Shutdown(true);
        }

        private void FireConnectionEvent(ConnectionEvent evType, ulong clientId)
        {
            if (OnConnectionEvent == null && m_ConnectionManager == null) return;
            var peers = new NativeArray<ulong>(m_ConnectedClientsIds.Count, Allocator.Temp);
            try
            {
                for (int i = 0; i < m_ConnectedClientsIds.Count; i++) peers[i] = m_ConnectedClientsIds[i];
                var data = new ConnectionEventData
                {
                    EventType = evType,
                    ClientId = clientId,
                    PeerClientIds = peers,
                };
                OnConnectionEvent?.Invoke(this, data);
                m_ConnectionManager?.InvokeConnectionEvent(this, data);
            }
            finally
            {
                peers.Dispose();
            }
        }

        // ---- Incoming Message Dispatch ----

        private void ProcessIncomingMessage(ulong senderClientId, ArraySegment<byte> payload)
        {
            using var reader = new FastBufferReader(payload, Allocator.Temp);
            if (!reader.TryBeginRead(1)) return;
            reader.ReadByte(out byte msgTypeByte);
            var msgType = (WireMessageType)msgTypeByte;

            switch (msgType)
            {
                case WireMessageType.ConnectionRequest:
                    if (m_IsServer) HandleConnectionRequest(senderClientId, reader);
                    break;
                case WireMessageType.ConnectionApproved:
                    if (!m_IsServer) HandleConnectionApproved(reader);
                    break;
                case WireMessageType.ConnectionDenied:
                    if (!m_IsServer) HandleConnectionDenied(reader);
                    break;
                case WireMessageType.DisconnectReason:
                    if (!m_IsServer)
                    {
                        reader.ReadValueSafe(out m_DisconnectReason);
                        if (m_ConnectionManager != null) m_ConnectionManager.InternalDisconnectReason = m_DisconnectReason;
                    }
                    break;
                case WireMessageType.CreateObject:
                    if (!m_IsServer) HandleCreateObjectMessage(reader);
                    break;
                case WireMessageType.DestroyObject:
                    if (!m_IsServer) HandleDestroyObjectMessage(reader);
                    break;
                case WireMessageType.ChangeOwnership:
                    if (!m_IsServer) HandleChangeOwnershipMessage(reader);
                    break;
                case WireMessageType.ParentSync:
                    HandleParentSyncMessage(senderClientId, reader);
                    break;
                case WireMessageType.NetworkVariableDelta:
                    HandleNetworkVariableDeltaMessage(senderClientId, reader);
                    break;
                case WireMessageType.RpcMessage:
                    HandleRpcMessage(senderClientId, reader);
                    break;
                case WireMessageType.NamedCustomMessage:
                    HandleNamedCustomMessage(senderClientId, reader);
                    break;
                case WireMessageType.UnnamedCustomMessage:
                    HandleUnnamedCustomMessage(senderClientId, reader);
                    break;
                case WireMessageType.SceneLoad:
                    if (!m_IsServer)
                    {
                        reader.ReadValueSafe(out string sceneName);
                        reader.ReadByteSafe(out byte modeByte);
                        m_SceneManager?.HandleRemoteSceneLoad(sceneName, (LoadSceneMode)modeByte);
                    }
                    break;
                case WireMessageType.NetworkTransformState:
                    HandleNetworkTransformMessage(senderClientId, reader);
                    break;
                case WireMessageType.NetworkAnimatorState:
                    HandleNetworkAnimatorMessage(senderClientId, reader);
                    break;
            }
        }

        private void HandleConnectionRequest(ulong clientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong remoteConfigHash);
            reader.ReadValueSafe(out ushort remoteProtocolVersion);
            reader.ReadValueSafe(out byte[] connectionData);

            if (remoteProtocolVersion != NetworkConfig.ProtocolVersion)
            {
                var deny = new ConnectionApprovalResponse { Approved = false, Reason = "ProtocolVersion mismatch" };
                FinalizeClientApproval(clientId, deny, isHostLocal: false);
                return;
            }

            if (!NetworkConfig.CompareConfig(remoteConfigHash))
            {
                var deny = new ConnectionApprovalResponse { Approved = false, Reason = "NetworkConfig mismatch" };
                FinalizeClientApproval(clientId, deny, isHostLocal: false);
                return;
            }

            if (NetworkConfig.ConnectionApproval && ConnectionApprovalCallback != null)
            {
                if (PendingClients.TryGetValue(clientId, out var pc))
                {
                    pc.InternalState = PendingClient.State.PendingApproval;
                }
                var req = new ConnectionApprovalRequest
                {
                    ClientNetworkId = clientId,
                    Payload = connectionData,
                };
                var res = new ConnectionApprovalResponse { Approved = false, Pending = false };
                ConnectionApprovalCallback.Invoke(req, res);
                if (res.Pending)
                {
                    m_PendingApprovals[clientId] = new PendingApprovalEntry { ClientId = clientId, Response = res, IsHostLocal = false };
                }
                else
                {
                    FinalizeClientApproval(clientId, res, isHostLocal: false);
                }
            }
            else
            {
                var ok = new ConnectionApprovalResponse
                {
                    Approved = true,
                    CreatePlayerObject = NetworkConfig.PlayerPrefab != null,
                };
                FinalizeClientApproval(clientId, ok, isHostLocal: false);
            }
        }

        private void HandleConnectionApproved(FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong assignedId);
            reader.ReadValueSafe(out double serverTime);
            reader.ReadValueSafe(out uint tickRate);
            reader.ReadValueSafe(out int peerCount);

            m_LocalClientId = assignedId;
            m_IsConnectedClient = true;
            m_IsApproved = true;

            m_NetworkTimeSystem.Reset(serverTime, 0.0);
            if (tickRate > 0u && tickRate != m_NetworkTickSystem.TickRate)
            {
                m_NetworkTickSystem.Tick -= OnNetworkTick;
                m_NetworkTickSystem = new NetworkTickSystem(tickRate, m_NetworkTimeSystem.LocalTime, m_NetworkTimeSystem.ServerTime);
                m_NetworkTickSystem.Tick += OnNetworkTick;
            }
            else
            {
                m_NetworkTickSystem.Reset(m_NetworkTimeSystem.LocalTime, m_NetworkTimeSystem.ServerTime);
            }

            m_ConnectedClients.Clear();
            m_ConnectedClientsList.Clear();
            m_ConnectedClientsIds.Clear();

            for (int i = 0; i < peerCount; i++)
            {
                reader.ReadValueSafe(out ulong pid);
                var c = new NetworkClient { ClientId = pid, NetworkManager = this };
                m_ConnectedClients[pid] = c;
                m_ConnectedClientsList.Add(c);
                m_ConnectedClientsIds.Add(pid);
            }
            if (!m_ConnectedClients.ContainsKey(m_LocalClientId))
            {
                var local = new NetworkClient { ClientId = m_LocalClientId, NetworkManager = this };
                m_ConnectedClients[m_LocalClientId] = local;
                m_ConnectedClientsList.Add(local);
                m_ConnectedClientsIds.Add(m_LocalClientId);
            }

            FireConnectionEvent(ConnectionEvent.ClientConnected, m_LocalClientId);
            OnClientConnectedCallback?.Invoke(m_LocalClientId);
            m_ConnectionManager?.InvokeClientConnected(m_LocalClientId);
        }

        private void HandleConnectionDenied(FastBufferReader reader)
        {
            reader.ReadValueSafe(out m_DisconnectReason);
            if (m_ConnectionManager != null) m_ConnectionManager.InternalDisconnectReason = m_DisconnectReason;
            HandleLocalClientDisconnected();
        }

        // ---- Object Spawn / Despawn / Ownership / Parenting Replication ----

        internal void ReplicateObjectSpawnToObservers(NetworkObject obj)
        {
            if (!m_IsServer || obj == null) return;
            foreach (ulong cid in obj.Observers)
            {
                if (cid == m_LocalClientId) continue;
                SendCreateObjectToClient(obj, cid);
            }
        }

        internal void SendCreateObjectToClient(NetworkObject obj, ulong clientId)
        {
            if (!m_IsServer || obj == null || clientId == m_LocalClientId) return;

            BeginScratchMessage(WireMessageType.CreateObject);
            m_SendScratchWriter.WriteValueSafe(in obj.m_NetworkObjectId);
            m_SendScratchWriter.WriteValueSafe(in obj.GlobalObjectIdHash);
            m_SendScratchWriter.WriteValueSafe(in obj.m_OwnerClientId);
            m_SendScratchWriter.WriteValueSafe(in obj.m_IsPlayerObject);
            bool destroyWithScene = obj.DestroyWithScene;
            m_SendScratchWriter.WriteValueSafe(in destroyWithScene);
            bool isSceneObj = obj.IsSceneObject ?? false;
            m_SendScratchWriter.WriteValueSafe(in isSceneObj);

            bool hasParent = obj.m_CurrentParent != null && obj.m_CurrentParent.IsSpawned;
            ulong parentId = hasParent ? obj.m_CurrentParent.NetworkObjectId : 0UL;
            m_SendScratchWriter.WriteValueSafe(in hasParent);
            m_SendScratchWriter.WriteValueSafe(in parentId);

            bool syncTransform = obj.SynchronizeTransform;
            m_SendScratchWriter.WriteValueSafe(in syncTransform);
            Vector3 pos = obj.transform.position;
            Quaternion rot = obj.transform.rotation;
            Vector3 scale = obj.transform.localScale;
            m_SendScratchWriter.WriteValueSafe(in pos);
            m_SendScratchWriter.WriteValueSafe(in rot);
            m_SendScratchWriter.WriteValueSafe(in scale);

            ushort bCount = (ushort)obj.ChildNetworkBehaviours.Count;
            m_SendScratchWriter.WriteValueSafe(in bCount);
            using var syncScratch = new FastBufferWriter(64, Allocator.Temp, 65536);
            for (int i = 0; i < bCount; i++)
            {
                var nb = obj.ChildNetworkBehaviours[i];
                nb.WriteNetworkVariablesFull(m_SendScratchWriter, clientId);

                syncScratch.Seek(0);
                syncScratch.Truncate(0);
                nb.WriteSynchronizePayload(syncScratch, clientId);
                int syncLen = syncScratch.Length;
                m_SendScratchWriter.WriteValueSafe(in syncLen);
                if (syncLen > 0)
                {
                    unsafe
                    {
                        m_SendScratchWriter.WriteBytesSafe(syncScratch.GetUnsafePtr(), syncLen);
                    }
                }
            }

            SendScratchToClient(clientId, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void HandleCreateObjectMessage(FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong netId);
            reader.ReadValueSafe(out uint prefabHash);
            reader.ReadValueSafe(out ulong ownerClientId);
            reader.ReadValueSafe(out bool isPlayerObject);
            reader.ReadValueSafe(out bool destroyWithScene);
            reader.ReadValueSafe(out bool isSceneObj);
            reader.ReadValueSafe(out bool hasParent);
            reader.ReadValueSafe(out ulong parentId);
            reader.ReadValueSafe(out bool syncTransform);
            reader.ReadValueSafe(out Vector3 pos);
            reader.ReadValueSafe(out Quaternion rot);
            reader.ReadValueSafe(out Vector3 scale);

            if (m_SpawnManager.SpawnedObjects.ContainsKey(netId))
            {
                return;
            }

            var netObj = m_SpawnManager.CreateLocalNetworkObject(prefabHash, ownerClientId, pos, rot, scale, syncTransform);
            if (netObj == null) return;

            netObj.DestroyWithScene = destroyWithScene;
            if (hasParent && m_SpawnManager.SpawnedObjects.TryGetValue(parentId, out var parentObj) && parentObj != null)
            {
                netObj.transform.SetParent(parentObj.transform, true);
                netObj.m_CurrentParent = parentObj;
            }

            m_SpawnManager.SpawnNetworkObjectLocally(netObj, netId, isSceneObj, isPlayerObject, ownerClientId, readPayload: true, reader: reader);
        }

        internal void BroadcastObjectDespawn(NetworkObject obj, bool destroyGameObject)
        {
            if (!m_IsServer || obj == null) return;
            foreach (ulong cid in obj.Observers)
            {
                if (cid == m_LocalClientId) continue;
                SendDestroyObjectToClient(obj.NetworkObjectId, destroyGameObject, cid);
            }
        }

        internal void SendDestroyObjectToClient(ulong networkObjectId, bool destroyGameObject, ulong clientId)
        {
            BeginScratchMessage(WireMessageType.DestroyObject);
            m_SendScratchWriter.WriteValueSafe(in networkObjectId);
            m_SendScratchWriter.WriteValueSafe(in destroyGameObject);
            SendScratchToClient(clientId, NetworkDelivery.ReliableSequenced);
        }

        private void HandleDestroyObjectMessage(FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong netId);
            reader.ReadValueSafe(out bool destroyGameObject);
            if (m_SpawnManager.SpawnedObjects.TryGetValue(netId, out var obj) && obj != null)
            {
                m_SpawnManager.DespawnObjectLocally(obj, destroyGameObject);
            }
        }

        internal void BroadcastOwnershipChange(NetworkObject obj, ulong newOwnerClientId)
        {
            if (!m_IsServer || obj == null) return;
            BeginScratchMessage(WireMessageType.ChangeOwnership);
            m_SendScratchWriter.WriteValueSafe(in obj.m_NetworkObjectId);
            m_SendScratchWriter.WriteValueSafe(in newOwnerClientId);

            foreach (ulong cid in obj.Observers)
            {
                if (cid == m_LocalClientId) continue;
                SendScratchToClient(cid, NetworkDelivery.ReliableSequenced);
            }
        }

        private void HandleChangeOwnershipMessage(FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong netId);
            reader.ReadValueSafe(out ulong newOwnerId);
            if (m_SpawnManager.SpawnedObjects.TryGetValue(netId, out var obj) && obj != null)
            {
                obj.ApplyOwnershipChangeLocally(obj.OwnerClientId, newOwnerId);
            }
        }

        internal void BroadcastParentSync(NetworkObject child, NetworkObject parent, bool worldPositionStays)
        {
            if (child == null) return;
            BeginScratchMessage(WireMessageType.ParentSync);
            m_SendScratchWriter.WriteValueSafe(in child.m_NetworkObjectId);
            bool hasParent = parent != null && parent.IsSpawned;
            ulong parentId = hasParent ? parent.NetworkObjectId : 0UL;
            m_SendScratchWriter.WriteValueSafe(in hasParent);
            m_SendScratchWriter.WriteValueSafe(in parentId);
            m_SendScratchWriter.WriteValueSafe(in worldPositionStays);
            Vector3 pos = worldPositionStays ? child.transform.position : child.transform.localPosition;
            Quaternion rot = worldPositionStays ? child.transform.rotation : child.transform.localRotation;
            Vector3 scale = child.transform.localScale;
            m_SendScratchWriter.WriteValueSafe(in pos);
            m_SendScratchWriter.WriteValueSafe(in rot);
            m_SendScratchWriter.WriteValueSafe(in scale);

            if (m_IsServer)
            {
                foreach (ulong cid in child.Observers)
                {
                    if (cid == m_LocalClientId) continue;
                    SendScratchToClient(cid, NetworkDelivery.ReliableSequenced);
                }
            }
            else
            {
                SendScratchToClient(ServerClientId, NetworkDelivery.ReliableSequenced);
            }
        }

        private void HandleParentSyncMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong childId);
            reader.ReadValueSafe(out bool hasParent);
            reader.ReadValueSafe(out ulong parentId);
            reader.ReadValueSafe(out bool worldPositionStays);
            reader.ReadValueSafe(out Vector3 pos);
            reader.ReadValueSafe(out Quaternion rot);
            reader.ReadValueSafe(out Vector3 scale);

            if (!m_SpawnManager.SpawnedObjects.TryGetValue(childId, out var child) || child == null) return;
            NetworkObject parentObj = null;
            if (hasParent && !m_SpawnManager.SpawnedObjects.TryGetValue(parentId, out parentObj)) return;

            if (m_IsServer)
            {
                if (!child.AllowOwnerToParent || child.OwnerClientId != senderClientId) return;
                child.ApplyRemoteParentSync(parentObj, worldPositionStays, pos, rot, scale);
                BroadcastParentSync(child, parentObj, worldPositionStays);
            }
            else
            {
                child.ApplyRemoteParentSync(parentObj, worldPositionStays, pos, rot, scale);
            }
        }

        // ---- NetworkVariable Delta Replication ----

        internal void FlushDirtyNetworkVariables()
        {
            if (m_DirtyBehaviours.Count == 0) return;

            m_DeferredDirtyBehaviours.Clear();
            float now = Time.unscaledTime;

            for (int i = 0; i < m_DirtyBehaviours.Count; i++)
            {
                var nb = m_DirtyBehaviours[i];
                if (nb == null) continue;
                nb.m_IsDirtyQueued = false;
                if (!nb.IsSpawned || nb.NetworkObject == null) continue;

                var obj = nb.NetworkObject;
                var vars = nb.NetworkVariableFields;
                bool keepQueued = false;

                for (ushort vIdx = 0; vIdx < vars.Count; vIdx++)
                {
                    var v = vars[vIdx];
                    if (v == null || !v.IsDirty()) continue;
                    if (!v.CanClientWrite(m_LocalClientId))
                    {
                        v.ResetDirty();
                        continue;
                    }

                    float elapsed = now - v.m_LastUpdateTime;
                    if (v.UpdateTraits.MinSecondsBetweenUpdates > 0f && elapsed < v.UpdateTraits.MinSecondsBetweenUpdates)
                    {
                        keepQueued = true;
                        continue;
                    }

                    bool forceByMaxInterval = v.UpdateTraits.MaxSecondsBetweenUpdates > 0f && elapsed >= v.UpdateTraits.MaxSecondsBetweenUpdates;
                    if (!forceByMaxInterval && !v.ExceedsDirtinessThreshold())
                    {
                        keepQueued = true;
                        continue;
                    }

                    BeginScratchMessage(WireMessageType.NetworkVariableDelta);
                    m_SendScratchWriter.WriteValueSafe(in obj.m_NetworkObjectId);
                    m_SendScratchWriter.WriteValueSafe(in nb.m_NetworkBehaviourId);
                    m_SendScratchWriter.WriteValueSafe(in vIdx);

                    int lenPos = m_SendScratchWriter.Position;
                    int placeholderLen = 0;
                    m_SendScratchWriter.WriteValueSafe(in placeholderLen);
                    int payloadStart = m_SendScratchWriter.Position;
                    v.WriteDelta(m_SendScratchWriter);
                    int payloadEnd = m_SendScratchWriter.Position;
                    int payloadLen = payloadEnd - payloadStart;

                    m_SendScratchWriter.Seek(lenPos);
                    m_SendScratchWriter.WriteValueSafe(in payloadLen);
                    m_SendScratchWriter.Seek(payloadEnd);

                    v.m_LastUpdateTime = now;
                    v.ResetDirty();

                    if (m_IsServer)
                    {
                        foreach (ulong cid in obj.Observers)
                        {
                            if (cid == m_LocalClientId) continue;
                            if (!v.CanClientRead(cid)) continue;
                            SendScratchToClient(cid, NetworkDelivery.ReliableSequenced);
                        }
                    }
                    else
                    {
                        SendScratchToClient(ServerClientId, NetworkDelivery.ReliableSequenced);
                    }
                }

                if (keepQueued)
                {
                    nb.m_IsDirtyQueued = true;
                    m_DeferredDirtyBehaviours.Add(nb);
                }
            }

            m_DirtyBehaviours.Clear();
            for (int i = 0; i < m_DeferredDirtyBehaviours.Count; i++)
            {
                m_DirtyBehaviours.Add(m_DeferredDirtyBehaviours[i]);
            }
            m_DeferredDirtyBehaviours.Clear();
        }

        internal void SendOwnerReadableVariablesToClient(NetworkObject obj, ulong targetClientId)
        {
            if (!m_IsServer || obj == null || !obj.IsSpawned) return;
            if (targetClientId == m_LocalClientId) return;
            if (!obj.IsNetworkVisibleTo(targetClientId)) return;

            for (int i = 0; i < obj.ChildNetworkBehaviours.Count; i++)
            {
                var nb = obj.ChildNetworkBehaviours[i];
                if (nb == null) continue;
                var vars = nb.NetworkVariableFields;
                for (ushort vIdx = 0; vIdx < vars.Count; vIdx++)
                {
                    var v = vars[vIdx];
                    if (v == null || v.ReadPerm != NetworkVariableReadPermission.Owner) continue;

                    BeginScratchMessage(WireMessageType.NetworkVariableDelta);
                    m_SendScratchWriter.WriteValueSafe(in obj.m_NetworkObjectId);
                    m_SendScratchWriter.WriteValueSafe(in nb.m_NetworkBehaviourId);
                    m_SendScratchWriter.WriteValueSafe(in vIdx);

                    int lenPos = m_SendScratchWriter.Position;
                    int placeholderLen = 0;
                    m_SendScratchWriter.WriteValueSafe(in placeholderLen);
                    int payloadStart = m_SendScratchWriter.Position;
                    v.WriteFullDelta(m_SendScratchWriter);
                    int payloadEnd = m_SendScratchWriter.Position;
                    int payloadLen = payloadEnd - payloadStart;

                    m_SendScratchWriter.Seek(lenPos);
                    m_SendScratchWriter.WriteValueSafe(in payloadLen);
                    m_SendScratchWriter.Seek(payloadEnd);

                    SendScratchToClient(targetClientId, NetworkDelivery.ReliableSequenced);
                    v.m_LastUpdateTime = Time.unscaledTime;
                    v.ResetDirty();
                }
            }
        }

        private void HandleNetworkVariableDeltaMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong netObjId);
            reader.ReadValueSafe(out ushort behaviourId);
            reader.ReadValueSafe(out ushort varIdx);
            reader.ReadValueSafe(out int payloadLen);

            if (!m_SpawnManager.SpawnedObjects.TryGetValue(netObjId, out var obj) || obj == null) return;
            var nb = obj.GetNetworkBehaviourAtOrderIndex(behaviourId);
            if (nb == null || varIdx >= nb.NetworkVariableFields.Count) return;

            var v = nb.NetworkVariableFields[varIdx];
            if (v == null) return;

            if (m_IsServer)
            {
                if (!v.CanClientWrite(senderClientId))
                {
                    NetworkLog.LogWarning($"Rejected unauthorized NetworkVariable write from client {senderClientId}.");
                    return;
                }
            }

            using var subReader = new FastBufferReader(reader, Allocator.Temp, payloadLen, reader.Position);
            v.ReadDelta(subReader, keepDirtyDelta: false);

            // If server accepted an owner-written delta from a client, forward to other observers
            if (m_IsServer && senderClientId != m_LocalClientId)
            {
                BeginScratchMessage(WireMessageType.NetworkVariableDelta);
                m_SendScratchWriter.WriteValueSafe(in netObjId);
                m_SendScratchWriter.WriteValueSafe(in behaviourId);
                m_SendScratchWriter.WriteValueSafe(in varIdx);
                m_SendScratchWriter.WriteValueSafe(in payloadLen);
                unsafe
                {
                    m_SendScratchWriter.WriteBytesSafe(reader.GetUnsafePtr() + reader.Position, payloadLen);
                }

                foreach (ulong cid in obj.Observers)
                {
                    if (cid == m_LocalClientId || cid == senderClientId) continue;
                    if (!v.CanClientRead(cid)) continue;
                    SendScratchToClient(cid, NetworkDelivery.ReliableSequenced);
                }
            }
        }

        // ---- RPC Send & Dispatch ----

        internal void SendUnifiedRpc(
            NetworkBehaviour nb,
            uint rpcId,
            FastBufferWriter payloadWriter,
            SendTo sendTo,
            RpcDelivery delivery,
            RpcInvokePermission invokePermission,
            bool deferLocal,
            bool allowTargetOverride,
            RpcParams rpcParams)
        {
            var netObj = nb.NetworkObject;
            if (netObj == null) return;

            bool shouldDeferLocal = rpcParams.Send.LocalDeferMode == LocalDeferMode.Defer
                || (rpcParams.Send.LocalDeferMode == LocalDeferMode.Default && deferLocal);

            NetworkDelivery netDelivery = delivery == RpcDelivery.Unreliable
                ? NetworkDelivery.Unreliable
                : NetworkDelivery.ReliableSequenced;

            BaseRpcTarget customTarget = (sendTo == SendTo.SpecifiedInParams || allowTargetOverride)
                ? rpcParams.Send.Target
                : null;

            if (m_IsServer)
            {
                m_ScratchIds.Clear();
                if (customTarget != null)
                {
                    customTarget.ResolveTargets(netObj, m_LocalClientId, m_ScratchIds);
                }
                else
                {
                    RpcTarget.ResolveSendTo(this, netObj, m_LocalClientId, sendTo, m_ScratchIds);
                }

                bool runLocal = false;
                for (int i = 0; i < m_ScratchIds.Count; i++)
                {
                    ulong targetId = m_ScratchIds[i];
                    if (targetId == m_LocalClientId)
                    {
                        runLocal = true;
                        continue;
                    }
                    if (!m_ConnectedClients.ContainsKey(targetId)) continue;
                    SendRawRpcPacket(targetId, netObj.NetworkObjectId, nb.NetworkBehaviourId, rpcId, (byte)sendTo, (byte)invokePermission, m_LocalClientId, payloadWriter, netDelivery, null);
                }

                if (runLocal)
                {
                    var localRpcParams = new __RpcParams
                    {
                        Ext = new RpcParams { Receive = new RpcReceiveParams { SenderClientId = m_LocalClientId } },
                        Server = new ServerRpcParams { Receive = new ServerRpcReceiveParams { SenderClientId = m_LocalClientId } },
                    };
                    ExecuteOrDeferLocalRpc(nb, rpcId, payloadWriter, localRpcParams, shouldDeferLocal);
                }
            }
            else
            {
                // Client sending RPC: if SendTo.Me, execute locally; otherwise forward to Server for routing/execution
                if (sendTo == SendTo.Me && customTarget == null)
                {
                    var localRpcParams = new __RpcParams
                    {
                        Ext = new RpcParams { Receive = new RpcReceiveParams { SenderClientId = m_LocalClientId } },
                    };
                    ExecuteOrDeferLocalRpc(nb, rpcId, payloadWriter, localRpcParams, shouldDeferLocal);
                    return;
                }

                List<ulong> explicitTargets = null;
                if (customTarget != null)
                {
                    m_ScratchIds.Clear();
                    customTarget.ResolveTargets(netObj, m_LocalClientId, m_ScratchIds);
                    explicitTargets = m_ScratchIds;
                }

                SendRawRpcPacket(ServerClientId, netObj.NetworkObjectId, nb.NetworkBehaviourId, rpcId, (byte)sendTo, (byte)invokePermission, m_LocalClientId, payloadWriter, netDelivery, explicitTargets);
            }
        }

        internal void SendServerRpc(
            NetworkBehaviour nb,
            uint rpcId,
            FastBufferWriter payloadWriter,
            RpcDelivery delivery,
            bool requireOwnership,
            ServerRpcParams rpcParams)
        {
            var perm = requireOwnership ? RpcInvokePermission.Owner : RpcInvokePermission.Everyone;
            SendUnifiedRpc(nb, rpcId, payloadWriter, SendTo.Server, delivery, perm, deferLocal: false, allowTargetOverride: false, default);
        }

        internal void SendClientRpc(
            NetworkBehaviour nb,
            uint rpcId,
            FastBufferWriter payloadWriter,
            RpcDelivery delivery,
            ClientRpcParams rpcParams)
        {
            var netObj = nb.NetworkObject;
            if (netObj == null || !m_IsServer) return;

            NetworkDelivery netDelivery = delivery == RpcDelivery.Unreliable
                ? NetworkDelivery.Unreliable
                : NetworkDelivery.ReliableSequenced;

            m_ScratchIds.Clear();
            if (rpcParams.Send.TargetClientIdsNativeArray.HasValue && rpcParams.Send.TargetClientIdsNativeArray.Value.IsCreated)
            {
                var na = rpcParams.Send.TargetClientIdsNativeArray.Value;
                for (int i = 0; i < na.Length; i++) m_ScratchIds.Add(na[i]);
            }
            else if (rpcParams.Send.TargetClientIds != null)
            {
                for (int i = 0; i < rpcParams.Send.TargetClientIds.Count; i++) m_ScratchIds.Add(rpcParams.Send.TargetClientIds[i]);
            }
            else
            {
                RpcTarget.ResolveSendTo(this, netObj, m_LocalClientId, SendTo.ClientsAndHost, m_ScratchIds);
            }

            bool runLocal = false;
            for (int i = 0; i < m_ScratchIds.Count; i++)
            {
                ulong targetId = m_ScratchIds[i];
                if (targetId == m_LocalClientId && m_IsHost)
                {
                    runLocal = true;
                    continue;
                }
                if (!m_ConnectedClients.ContainsKey(targetId)) continue;
                SendRawRpcPacket(targetId, netObj.NetworkObjectId, nb.NetworkBehaviourId, rpcId, (byte)SendTo.ClientsAndHost, (byte)RpcInvokePermission.Server, m_LocalClientId, payloadWriter, netDelivery, null);
            }

            if (runLocal)
            {
                var localRpcParams = new __RpcParams
                {
                    Ext = new RpcParams { Receive = new RpcReceiveParams { SenderClientId = m_LocalClientId } },
                };
                ExecuteOrDeferLocalRpc(nb, rpcId, payloadWriter, localRpcParams, defer: false);
            }
        }

        private void SendRawRpcPacket(
            ulong targetClientId,
            ulong netObjId,
            ushort behaviourId,
            uint rpcId,
            byte sendToByte,
            byte permByte,
            ulong originalSenderId,
            FastBufferWriter payloadWriter,
            NetworkDelivery delivery,
            List<ulong> explicitTargets)
        {
            BeginScratchMessage(WireMessageType.RpcMessage);
            m_SendScratchWriter.WriteValueSafe(in netObjId);
            m_SendScratchWriter.WriteValueSafe(in behaviourId);
            m_SendScratchWriter.WriteValueSafe(in rpcId);
            m_SendScratchWriter.WriteByteSafe(sendToByte);
            m_SendScratchWriter.WriteByteSafe(permByte);
            m_SendScratchWriter.WriteValueSafe(in originalSenderId);

            int tCount = explicitTargets != null ? explicitTargets.Count : 0;
            m_SendScratchWriter.WriteValueSafe(in tCount);
            for (int i = 0; i < tCount; i++)
            {
                ulong tid = explicitTargets[i];
                m_SendScratchWriter.WriteValueSafe(in tid);
            }

            int pLen = payloadWriter.Length;
            m_SendScratchWriter.WriteValueSafe(in pLen);
            if (pLen > 0)
            {
                unsafe
                {
                    m_SendScratchWriter.WriteBytesSafe(payloadWriter.GetUnsafePtr(), pLen);
                }
            }

            SendScratchToClient(targetClientId, delivery);
        }

        private void ExecuteOrDeferLocalRpc(NetworkBehaviour nb, uint rpcId, FastBufferWriter payloadWriter, __RpcParams rpcParams, bool defer)
        {
            if (defer)
            {
                m_DeferredLocalRpcs.Add(new DeferredRpcItem
                {
                    Target = nb,
                    RpcId = rpcId,
                    Payload = payloadWriter.ToArray(),
                    RpcParams = rpcParams,
                });
                return;
            }

            if (__rpc_func_table.TryGetValue(rpcId, out var handler) && handler != null)
            {
                using var reader = new FastBufferReader(payloadWriter, Allocator.Temp);
                handler.Invoke(nb, reader, rpcParams);
            }
            else
            {
                NetworkLog.LogError($"RPC handler {rpcId} not found in __rpc_func_table.");
            }
        }

        private void FlushDeferredLocalRpcs()
        {
            if (m_DeferredLocalRpcs.Count == 0) return;
            for (int i = 0; i < m_DeferredLocalRpcs.Count; i++)
            {
                var item = m_DeferredLocalRpcs[i];
                if (item.Target != null && item.Target.IsSpawned && __rpc_func_table.TryGetValue(item.RpcId, out var handler))
                {
                    using var reader = new FastBufferReader(item.Payload, Allocator.Temp);
                    handler.Invoke(item.Target, reader, item.RpcParams);
                }
            }
            m_DeferredLocalRpcs.Clear();
        }

        private void HandleRpcMessage(ulong transportSenderId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong netObjId);
            reader.ReadValueSafe(out ushort behaviourId);
            reader.ReadValueSafe(out uint rpcId);
            reader.ReadByteSafe(out byte sendToByte);
            reader.ReadByteSafe(out byte permByte);
            reader.ReadValueSafe(out ulong declaredSenderId);
            reader.ReadValueSafe(out int explicitTargetCount);

            List<ulong> explicitTargets = null;
            if (explicitTargetCount > 0)
            {
                explicitTargets = new List<ulong>(explicitTargetCount);
                for (int i = 0; i < explicitTargetCount; i++)
                {
                    reader.ReadValueSafe(out ulong tid);
                    explicitTargets.Add(tid);
                }
            }

            reader.ReadValueSafe(out int payloadLen);
            int payloadOffset = reader.Position;

            if (!m_SpawnManager.SpawnedObjects.TryGetValue(netObjId, out var obj) || obj == null) return;
            var nb = obj.GetNetworkBehaviourAtOrderIndex(behaviourId);
            if (nb == null) return;

            ulong authenticatedSender = m_IsServer ? transportSenderId : declaredSenderId;
            var invokePerm = (RpcInvokePermission)permByte;
            var sendTo = (SendTo)sendToByte;

            if (m_IsServer)
            {
                // Server-side permission enforcement
                if (invokePerm == RpcInvokePermission.Owner && obj.OwnerClientId != authenticatedSender)
                {
                    NetworkLog.LogWarning($"Server rejected RPC {rpcId} from non-owner client {authenticatedSender}.");
                    return;
                }
                if (invokePerm == RpcInvokePermission.Server && authenticatedSender != ServerClientId)
                {
                    NetworkLog.LogWarning($"Server rejected server-only RPC {rpcId} from client {authenticatedSender}.");
                    return;
                }

                // If the client targeted peers other than just Server (or overrode target via AllowTargetOverride), route to them
                if (sendTo != SendTo.Server || (explicitTargets != null && explicitTargets.Count > 0))
                {
                    m_ScratchIds.Clear();
                    if (explicitTargets != null && explicitTargets.Count > 0)
                    {
                        m_ScratchIds.AddRange(explicitTargets);
                    }
                    else
                    {
                        RpcTarget.ResolveSendTo(this, obj, authenticatedSender, sendTo, m_ScratchIds);
                    }

                    bool executeOnServer = false;
                    for (int i = 0; i < m_ScratchIds.Count; i++)
                    {
                        ulong tid = m_ScratchIds[i];
                        if (tid == m_LocalClientId)
                        {
                            executeOnServer = true;
                            continue;
                        }
                        if (!m_ConnectedClients.ContainsKey(tid)) continue;
                        // Forward raw payload to target client
                        BeginScratchMessage(WireMessageType.RpcMessage);
                        m_SendScratchWriter.WriteValueSafe(in netObjId);
                        m_SendScratchWriter.WriteValueSafe(in behaviourId);
                        m_SendScratchWriter.WriteValueSafe(in rpcId);
                        m_SendScratchWriter.WriteByteSafe(sendToByte);
                        m_SendScratchWriter.WriteByteSafe(permByte);
                        m_SendScratchWriter.WriteValueSafe(in authenticatedSender);
                        int zero = 0;
                        m_SendScratchWriter.WriteValueSafe(in zero);
                        m_SendScratchWriter.WriteValueSafe(in payloadLen);
                        if (payloadLen > 0)
                        {
                            unsafe
                            {
                                m_SendScratchWriter.WriteBytesSafe(reader.GetUnsafePtr() + payloadOffset, payloadLen);
                            }
                        }
                        SendScratchToClient(tid, NetworkDelivery.ReliableSequenced);
                    }

                    if (!executeOnServer) return;
                }
            }

            if (__rpc_func_table.TryGetValue(rpcId, out var handler) && handler != null)
            {
                var rpcParams = new __RpcParams
                {
                    Ext = new RpcParams { Receive = new RpcReceiveParams { SenderClientId = authenticatedSender } },
                    Server = new ServerRpcParams { Receive = new ServerRpcReceiveParams { SenderClientId = authenticatedSender } },
                };
                using var subReader = new FastBufferReader(reader, Allocator.Temp, payloadLen, payloadOffset);
                handler.Invoke(nb, subReader, rpcParams);
            }
            else
            {
                NetworkLog.LogError($"Received unknown RPC handler ID {rpcId}.");
            }
        }

        // ---- Custom Messaging ----

        internal void SendNamedCustomMessage(string messageName, ulong clientId, FastBufferWriter messageStream, NetworkDelivery delivery)
        {
            ulong nameHash = NetcodeHashing.Hash64(messageName);
            if (clientId == m_LocalClientId)
            {
                using var localReader = new FastBufferReader(messageStream, Allocator.Temp);
                m_CustomMessagingManager?.InvokeNamedMessage(nameHash, m_LocalClientId, localReader);
                return;
            }

            BeginScratchMessage(WireMessageType.NamedCustomMessage);
            m_SendScratchWriter.WriteValueSafe(in nameHash);
            int pLen = messageStream.Length;
            m_SendScratchWriter.WriteValueSafe(in pLen);
            if (pLen > 0)
            {
                unsafe
                {
                    m_SendScratchWriter.WriteBytesSafe(messageStream.GetUnsafePtr(), pLen);
                }
            }
            SendScratchToClient(clientId, delivery);
        }

        internal void SendUnnamedCustomMessage(ulong clientId, FastBufferWriter messageStream, NetworkDelivery delivery)
        {
            if (clientId == m_LocalClientId)
            {
                using var localReader = new FastBufferReader(messageStream, Allocator.Temp);
                m_CustomMessagingManager?.InvokeUnnamedMessage(m_LocalClientId, localReader);
                return;
            }

            BeginScratchMessage(WireMessageType.UnnamedCustomMessage);
            int pLen = messageStream.Length;
            m_SendScratchWriter.WriteValueSafe(in pLen);
            if (pLen > 0)
            {
                unsafe
                {
                    m_SendScratchWriter.WriteBytesSafe(messageStream.GetUnsafePtr(), pLen);
                }
            }
            SendScratchToClient(clientId, delivery);
        }

        private void HandleNamedCustomMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong nameHash);
            reader.ReadValueSafe(out int pLen);
            using var subReader = new FastBufferReader(reader, Allocator.Temp, pLen, reader.Position);
            m_CustomMessagingManager?.InvokeNamedMessage(nameHash, senderClientId, subReader);
        }

        private void HandleUnnamedCustomMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int pLen);
            using var subReader = new FastBufferReader(reader, Allocator.Temp, pLen, reader.Position);
            m_CustomMessagingManager?.InvokeUnnamedMessage(senderClientId, subReader);
        }

        // ---- Scene / Transform / Animator Replication ----

        internal void BroadcastSceneLoad(string sceneName, LoadSceneMode mode)
        {
            if (!m_IsServer) return;
            BeginScratchMessage(WireMessageType.SceneLoad);
            m_SendScratchWriter.WriteValueSafe(sceneName);
            m_SendScratchWriter.WriteByteSafe((byte)mode);
            for (int i = 0; i < m_ConnectedClientsIds.Count; i++)
            {
                ulong cid = m_ConnectedClientsIds[i];
                if (cid == m_LocalClientId) continue;
                SendScratchToClient(cid, NetworkDelivery.ReliableSequenced);
            }
        }

        internal void SendNetworkTransformState(
            NetworkTransform nt,
            byte flags,
            Vector3 pos,
            Quaternion rot,
            Vector3 scale,
            double sentTime,
            NetworkDelivery delivery)
        {
            var obj = nt.NetworkObject;
            if (obj == null) return;

            BeginScratchMessage(WireMessageType.NetworkTransformState);
            m_SendScratchWriter.WriteValueSafe(in obj.m_NetworkObjectId);
            m_SendScratchWriter.WriteValueSafe(in nt.m_NetworkBehaviourId);
            m_SendScratchWriter.WriteByteSafe(flags);
            m_SendScratchWriter.WriteValueSafe(in pos);
            m_SendScratchWriter.WriteValueSafe(in rot);
            m_SendScratchWriter.WriteValueSafe(in scale);
            m_SendScratchWriter.WriteValueSafe(in sentTime);

            if (m_IsServer)
            {
                foreach (ulong cid in obj.Observers)
                {
                    if (cid == m_LocalClientId) continue;
                    SendScratchToClient(cid, delivery);
                }
            }
            else
            {
                SendScratchToClient(ServerClientId, delivery);
            }
        }

        private void HandleNetworkTransformMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong netObjId);
            reader.ReadValueSafe(out ushort behaviourId);
            reader.ReadByteSafe(out byte flags);
            reader.ReadValueSafe(out Vector3 pos);
            reader.ReadValueSafe(out Quaternion rot);
            reader.ReadValueSafe(out Vector3 scale);
            reader.ReadValueSafe(out double sentTime);

            if (!m_SpawnManager.SpawnedObjects.TryGetValue(netObjId, out var obj) || obj == null) return;
            if (obj.GetNetworkBehaviourAtOrderIndex(behaviourId) is NetworkTransform nt)
            {
                if (m_IsServer)
                {
                    if (!nt.IsClientAuthoritativeFor(senderClientId)) return;
                    nt.ApplyRemoteTransformState(flags, pos, rot, scale, sentTime);
                    // Relay owner-authoritative transform to other observers
                    BeginScratchMessage(WireMessageType.NetworkTransformState);
                    m_SendScratchWriter.WriteValueSafe(in netObjId);
                    m_SendScratchWriter.WriteValueSafe(in behaviourId);
                    m_SendScratchWriter.WriteByteSafe(flags);
                    m_SendScratchWriter.WriteValueSafe(in pos);
                    m_SendScratchWriter.WriteValueSafe(in rot);
                    m_SendScratchWriter.WriteValueSafe(in scale);
                    m_SendScratchWriter.WriteValueSafe(in sentTime);
                    bool isTeleport = (flags & 0x08) != 0;
                    var relayDelivery = (isTeleport || !nt.UseUnreliableDeltas)
                        ? NetworkDelivery.ReliableSequenced
                        : NetworkDelivery.UnreliableSequenced;
                    foreach (ulong cid in obj.Observers)
                    {
                        if (cid == m_LocalClientId || cid == senderClientId) continue;
                        SendScratchToClient(cid, relayDelivery);
                    }
                }
                else
                {
                    nt.ApplyRemoteTransformState(flags, pos, rot, scale, sentTime);
                }
            }
        }

        internal void SendNetworkAnimatorState(NetworkAnimator na, FastBufferWriter stateWriter)
        {
            var obj = na.NetworkObject;
            if (obj == null) return;

            BeginScratchMessage(WireMessageType.NetworkAnimatorState);
            m_SendScratchWriter.WriteValueSafe(in obj.m_NetworkObjectId);
            m_SendScratchWriter.WriteValueSafe(in na.m_NetworkBehaviourId);
            int pLen = stateWriter.Length;
            m_SendScratchWriter.WriteValueSafe(in pLen);
            if (pLen > 0)
            {
                unsafe
                {
                    m_SendScratchWriter.WriteBytesSafe(stateWriter.GetUnsafePtr(), pLen);
                }
            }

            if (m_IsServer)
            {
                foreach (ulong cid in obj.Observers)
                {
                    if (cid == m_LocalClientId) continue;
                    SendScratchToClient(cid, NetworkDelivery.ReliableSequenced);
                }
            }
            else
            {
                SendScratchToClient(ServerClientId, NetworkDelivery.ReliableSequenced);
            }
        }

        private void HandleNetworkAnimatorMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong netObjId);
            reader.ReadValueSafe(out ushort behaviourId);
            reader.ReadValueSafe(out int pLen);
            int payloadOffset = reader.Position;

            if (!m_SpawnManager.SpawnedObjects.TryGetValue(netObjId, out var obj) || obj == null) return;
            if (obj.GetNetworkBehaviourAtOrderIndex(behaviourId) is NetworkAnimator na)
            {
                if (m_IsServer && !na.IsClientAuthoritativeFor(senderClientId))
                {
                    return;
                }

                using var subReader = new FastBufferReader(reader, Allocator.Temp, pLen, payloadOffset);
                na.ApplyRemoteAnimatorState(subReader);

                // Relay owner-authoritative animator updates from server to other observers
                if (m_IsServer && senderClientId != m_LocalClientId)
                {
                    BeginScratchMessage(WireMessageType.NetworkAnimatorState);
                    m_SendScratchWriter.WriteValueSafe(in netObjId);
                    m_SendScratchWriter.WriteValueSafe(in behaviourId);
                    m_SendScratchWriter.WriteValueSafe(in pLen);
                    if (pLen > 0)
                    {
                        unsafe
                        {
                            m_SendScratchWriter.WriteBytesSafe(reader.GetUnsafePtr() + payloadOffset, pLen);
                        }
                    }
                    foreach (ulong cid in obj.Observers)
                    {
                        if (cid == m_LocalClientId || cid == senderClientId) continue;
                        SendScratchToClient(cid, NetworkDelivery.ReliableSequenced);
                    }
                }
            }
        }
    }
}
