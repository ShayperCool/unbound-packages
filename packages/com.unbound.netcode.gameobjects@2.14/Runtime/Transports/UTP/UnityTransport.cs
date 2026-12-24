using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace Unity.Netcode.Transports.UTP
{
    public static class ErrorUtilities
    {
        public static string ErrorToString(StatusCode error, ulong connectionId)
        {
            return $"Transport error {error} ({(int)error}) on connection {connectionId}";
        }
    }

    public interface INetworkStreamDriverConstructor
    {
        void CreateDriver(
            UnityTransport transport,
            out NetworkDriver driver,
            out NetworkPipeline unreliableFragmentedPipeline,
            out NetworkPipeline unreliableSequencedFragmentedPipeline,
            out NetworkPipeline reliableSequencedPipeline);
    }

    public struct NetworkMetricsContext
    {
        public uint PacketReceivedCount;
        public uint PacketSentCount;
    }

    [BurstCompile]
    public unsafe struct NetworkMetricsPipelineStage : INetworkPipelineStage
    {
        public int StaticSize => 0;

        public NetworkPipelineStage StaticInitialize(byte* staticInstanceBuffer, int staticInstanceBufferLength, NetworkSettings settings)
        {
            return default;
        }
    }

    [AddComponentMenu("Netcode/Unity Transport")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/api/Unity.Netcode.Transports.UTP.UnityTransport.html")]
    public class UnityTransport : NetworkTransport, INetworkStreamDriverConstructor
    {
        public const int InitialMaxPacketQueueSize = 128;
        public const int InitialMaxPayloadSize = 6144;
        public const int InitialMaxSendQueueSize = 98304;

        public enum ProtocolType
        {
            UnityTransport = 0,
            RelayUnityTransport = 1,
        }

        [Serializable]
        public struct ConnectionAddressData
        {
            [SerializeField] public string Address;
            [SerializeField] public ushort Port;
            [SerializeField] public string WebSocketPath;
            [SerializeField] public string ServerListenAddress;
            [SerializeField] public ushort ClientBindPort;

            public bool IsIpv6 => !string.IsNullOrEmpty(Address) && Address.IndexOf(':') >= 0;

            public NetworkEndpoint ServerEndPoint
            {
                get
                {
                    string addr = string.IsNullOrEmpty(Address) ? "127.0.0.1" : Address;
                    return NetworkEndpoint.TryParse(addr, Port, out var ep) ? ep : NetworkEndpoint.LoopbackIpv4.WithPort(Port);
                }
            }

            public NetworkEndpoint ListenEndPoint
            {
                get
                {
                    if (!string.IsNullOrEmpty(ServerListenAddress))
                    {
                        if (NetworkEndpoint.TryParse(ServerListenAddress, Port, out var ep))
                        {
                            return ep;
                        }
                    }
                    return IsIpv6 ? NetworkEndpoint.AnyIpv6.WithPort(Port) : NetworkEndpoint.AnyIpv4.WithPort(Port);
                }
            }
        }

        [Serializable]
        public struct SimulatorParameters
        {
            [SerializeField] public int PacketDelayMS;
            [SerializeField] public int PacketJitterMS;
            [SerializeField] public int PacketDropRate;
        }

        public static INetworkStreamDriverConstructor s_DriverConstructor;

        [SerializeField] private ProtocolType m_ProtocolType = ProtocolType.UnityTransport;
        [SerializeField] private bool m_UseWebSockets;
        [SerializeField] private bool m_UseEncryption;
        [SerializeField] private int m_MaxPacketQueueSize = InitialMaxPacketQueueSize;
        [SerializeField] private int m_MaxPayloadSize = InitialMaxPayloadSize;
        [SerializeField] private int m_HeartbeatTimeoutMS = 500;
        [SerializeField] private int m_ConnectTimeoutMS = 1000;
        [SerializeField] private int m_MaxConnectAttempts = 60;
        [SerializeField] private int m_DisconnectTimeoutMS = 30000;

        public ConnectionAddressData ConnectionData = new ConnectionAddressData
        {
            Address = "127.0.0.1",
            Port = 7777,
            ServerListenAddress = string.Empty,
            WebSocketPath = string.Empty,
            ClientBindPort = 0,
        };

        public SimulatorParameters DebugSimulator;

        protected NetworkDriver m_Driver;
        protected NetworkManager m_NetworkManager;

        private NetworkPipeline m_UnreliableFragmentedPipeline;
        private NetworkPipeline m_UnreliableSequencedFragmentedPipeline;
        private NetworkPipeline m_ReliableSequencedPipeline;

        private int m_MaxSendQueueSize = InitialMaxSendQueueSize;
        private bool m_IsServer;
        private bool m_IsStarted;
        private ulong m_NextClientId = 1UL;
        private NetworkConnection m_ClientConnection;

        private readonly Dictionary<ulong, NetworkConnection> m_ClientIdToConnection = new Dictionary<ulong, NetworkConnection>(16);
        private readonly Dictionary<NetworkConnection, ulong> m_ConnectionToClientId = new Dictionary<NetworkConnection, ulong>(16);
        private readonly Queue<ulong> m_PendingConnectIds = new Queue<ulong>(8);
        private byte[] m_ReceiveBuffer;

        private RelayServerData m_RelayServerData;
        private bool m_HasRelayData;
        private string m_ServerCertificate;
        private string m_ServerPrivateKey;
        private string m_ServerCommonName;
        private string m_ClientCA;

        public ProtocolType Protocol => m_ProtocolType;
        public override ulong ServerClientId => 0UL;
        public INetworkStreamDriverConstructor DriverConstructor => s_DriverConstructor ?? this;

        public bool UseWebSockets
        {
            get => m_UseWebSockets;
            set => m_UseWebSockets = value;
        }

        public bool UseEncryption
        {
            get => m_UseEncryption;
            set => m_UseEncryption = value;
        }

        public int MaxPacketQueueSize
        {
            get => m_MaxPacketQueueSize;
            set => m_MaxPacketQueueSize = value;
        }

        public int MaxPayloadSize
        {
            get => m_MaxPayloadSize;
            set => m_MaxPayloadSize = value;
        }

        public int MaxSendQueueSize
        {
            get => m_MaxSendQueueSize;
            set => m_MaxSendQueueSize = value;
        }

        public int HeartbeatTimeoutMS
        {
            get => m_HeartbeatTimeoutMS;
            set => m_HeartbeatTimeoutMS = value;
        }

        public int ConnectTimeoutMS
        {
            get => m_ConnectTimeoutMS;
            set => m_ConnectTimeoutMS = value;
        }

        public int MaxConnectAttempts
        {
            get => m_MaxConnectAttempts;
            set => m_MaxConnectAttempts = value;
        }

        public int DisconnectTimeoutMS
        {
            get => m_DisconnectTimeoutMS;
            set => m_DisconnectTimeoutMS = value;
        }

        public UnityTransport() { }

        public override void Initialize(NetworkManager networkManager = null)
        {
            m_NetworkManager = networkManager;
        }

        public NetworkSettings GetDefaultNetworkSettings()
        {
            var settings = new NetworkSettings(Allocator.Temp);
            int payloadCap = Math.Max(4096, m_MaxPayloadSize);
            int queueCap = Math.Max(64, m_MaxPacketQueueSize);
            settings.WithNetworkConfigParameters(
                connectTimeoutMS: Math.Max(100, m_ConnectTimeoutMS),
                maxConnectAttempts: Math.Max(1, m_MaxConnectAttempts),
                disconnectTimeoutMS: Math.Max(1000, m_DisconnectTimeoutMS),
                heartbeatTimeoutMS: Math.Max(50, m_HeartbeatTimeoutMS),
                receiveQueueCapacity: queueCap,
                sendQueueCapacity: queueCap);
            settings.WithFragmentationStageParameters(payloadCapacity: payloadCap);
            settings.WithReliableStageParameters(windowSize: 64);

            if (DebugSimulator.PacketDelayMS > 0 || DebugSimulator.PacketJitterMS > 0 || DebugSimulator.PacketDropRate > 0)
            {
                settings.WithSimulatorStageParameters(
                    maxPacketCount: Math.Max(64, queueCap),
                    packetDelayMs: Math.Max(0, DebugSimulator.PacketDelayMS),
                    packetJitterMs: Math.Max(0, DebugSimulator.PacketJitterMS),
                    packetDropPercentage: Math.Clamp(DebugSimulator.PacketDropRate, 0, 100));
            }

            if (m_UseWebSockets)
            {
                settings.WithWebSocketParameters(string.IsNullOrEmpty(ConnectionData.WebSocketPath) ? "/" : ConnectionData.WebSocketPath);
            }

            if (m_ProtocolType == ProtocolType.RelayUnityTransport && m_HasRelayData)
            {
                settings.WithRelayParameters(ref m_RelayServerData);
            }

            return settings;
        }

        public void GetDefaultPipelineConfigurations(
            out NativeArray<NetworkPipelineStageId> unreliableFragmentedPipelineStages,
            out NativeArray<NetworkPipelineStageId> unreliableSequencedFragmentedPipelineStages,
            out NativeArray<NetworkPipelineStageId> reliableSequencedPipelineStages)
        {
            GetDefaultPipelineConfigurations(ref m_Driver, out unreliableFragmentedPipelineStages, out unreliableSequencedFragmentedPipelineStages, out reliableSequencedPipelineStages);
        }

        public void GetDefaultPipelineConfigurations(
            ref NetworkDriver driver,
            out NativeArray<NetworkPipelineStageId> unreliableFragmentedPipelineStages,
            out NativeArray<NetworkPipelineStageId> unreliableSequencedFragmentedPipelineStages,
            out NativeArray<NetworkPipelineStageId> reliableSequencedPipelineStages)
        {
            bool useSim = DebugSimulator.PacketDelayMS > 0 || DebugSimulator.PacketJitterMS > 0 || DebugSimulator.PacketDropRate > 0;
            if (useSim)
            {
                unreliableFragmentedPipelineStages = new NativeArray<NetworkPipelineStageId>(2, Allocator.Temp);
                unreliableFragmentedPipelineStages[0] = NetworkPipelineStageId.Get<FragmentationPipelineStage>();
                unreliableFragmentedPipelineStages[1] = NetworkPipelineStageId.Get<SimulatorPipelineStage>();

                unreliableSequencedFragmentedPipelineStages = new NativeArray<NetworkPipelineStageId>(3, Allocator.Temp);
                unreliableSequencedFragmentedPipelineStages[0] = NetworkPipelineStageId.Get<FragmentationPipelineStage>();
                unreliableSequencedFragmentedPipelineStages[1] = NetworkPipelineStageId.Get<UnreliableSequencedPipelineStage>();
                unreliableSequencedFragmentedPipelineStages[2] = NetworkPipelineStageId.Get<SimulatorPipelineStage>();

                reliableSequencedPipelineStages = new NativeArray<NetworkPipelineStageId>(3, Allocator.Temp);
                reliableSequencedPipelineStages[0] = NetworkPipelineStageId.Get<FragmentationPipelineStage>();
                reliableSequencedPipelineStages[1] = NetworkPipelineStageId.Get<ReliableSequencedPipelineStage>();
                reliableSequencedPipelineStages[2] = NetworkPipelineStageId.Get<SimulatorPipelineStage>();
            }
            else
            {
                unreliableFragmentedPipelineStages = new NativeArray<NetworkPipelineStageId>(1, Allocator.Temp);
                unreliableFragmentedPipelineStages[0] = NetworkPipelineStageId.Get<FragmentationPipelineStage>();

                unreliableSequencedFragmentedPipelineStages = new NativeArray<NetworkPipelineStageId>(2, Allocator.Temp);
                unreliableSequencedFragmentedPipelineStages[0] = NetworkPipelineStageId.Get<FragmentationPipelineStage>();
                unreliableSequencedFragmentedPipelineStages[1] = NetworkPipelineStageId.Get<UnreliableSequencedPipelineStage>();

                reliableSequencedPipelineStages = new NativeArray<NetworkPipelineStageId>(2, Allocator.Temp);
                reliableSequencedPipelineStages[0] = NetworkPipelineStageId.Get<FragmentationPipelineStage>();
                reliableSequencedPipelineStages[1] = NetworkPipelineStageId.Get<ReliableSequencedPipelineStage>();
            }
        }

        public void CreateDriver(
            UnityTransport transport,
            out NetworkDriver driver,
            out NetworkPipeline unreliableFragmentedPipeline,
            out NetworkPipeline unreliableSequencedFragmentedPipeline,
            out NetworkPipeline reliableSequencedPipeline)
        {
            using var settings = transport.GetDefaultNetworkSettings();
            if (transport.UseWebSockets)
            {
                driver = NetworkDriver.Create(new WebSocketNetworkInterface(), settings);
            }
            else
            {
                driver = NetworkDriver.Create(new UDPNetworkInterface(), settings);
            }

            transport.GetDefaultPipelineConfigurations(
                ref driver,
                out var unrelFragStages,
                out var unrelSeqFragStages,
                out var relSeqStages);

            try
            {
                unreliableFragmentedPipeline = driver.CreatePipeline(unrelFragStages);
                unreliableSequencedFragmentedPipeline = driver.CreatePipeline(unrelSeqFragStages);
                reliableSequencedPipeline = driver.CreatePipeline(relSeqStages);
            }
            finally
            {
                if (unrelFragStages.IsCreated) unrelFragStages.Dispose();
                if (unrelSeqFragStages.IsCreated) unrelSeqFragStages.Dispose();
                if (relSeqStages.IsCreated) relSeqStages.Dispose();
            }
        }

        private void EnsureReceiveBuffer(int minSize)
        {
            int target = Math.Max(minSize, Math.Max(65536, m_MaxPayloadSize + 1024));
            if (m_ReceiveBuffer == null || m_ReceiveBuffer.Length < target)
            {
                m_ReceiveBuffer = new byte[target];
            }
        }

        private void InitDriver()
        {
            if (m_Driver.IsCreated)
            {
                Shutdown();
            }

            DriverConstructor.CreateDriver(
                this,
                out m_Driver,
                out m_UnreliableFragmentedPipeline,
                out m_UnreliableSequencedFragmentedPipeline,
                out m_ReliableSequencedPipeline);

            EnsureReceiveBuffer(m_MaxPayloadSize + 1024);
            m_ClientIdToConnection.Clear();
            m_ConnectionToClientId.Clear();
            m_PendingConnectIds.Clear();
            m_NextClientId = 1UL;
            m_ClientConnection = default;
        }

        public override bool StartServer()
        {
            InitDriver();
            m_IsServer = true;

            NetworkEndpoint listenEndpoint = ConnectionData.ListenEndPoint;
            int bindResult = m_Driver.Bind(listenEndpoint);
            if (bindResult != 0)
            {
                Debug.LogError($"UnityTransport failed to bind server endpoint {listenEndpoint} (error {bindResult}).");
                Shutdown();
                return false;
            }

            int listenResult = m_Driver.Listen();
            if (listenResult != 0)
            {
                Debug.LogError($"UnityTransport failed to listen on endpoint {listenEndpoint} (error {listenResult}).");
                Shutdown();
                return false;
            }

            m_IsStarted = true;
            return true;
        }

        public override bool StartClient()
        {
            InitDriver();
            m_IsServer = false;

            NetworkEndpoint serverEndpoint = ConnectionData.ServerEndPoint;
            if (ConnectionData.ClientBindPort != 0)
            {
                var bindEp = serverEndpoint.Family == NetworkFamily.Ipv6
                    ? NetworkEndpoint.AnyIpv6.WithPort(ConnectionData.ClientBindPort)
                    : NetworkEndpoint.AnyIpv4.WithPort(ConnectionData.ClientBindPort);
                m_Driver.Bind(bindEp);
            }

            m_ClientConnection = Connect(serverEndpoint);
            if (!m_ClientConnection.IsCreated)
            {
                Debug.LogError($"UnityTransport failed to connect to {serverEndpoint}.");
                Shutdown();
                return false;
            }

            m_ClientIdToConnection[ServerClientId] = m_ClientConnection;
            m_ConnectionToClientId[m_ClientConnection] = ServerClientId;
            m_IsStarted = true;
            return true;
        }

        protected virtual NetworkConnection Connect(NetworkEndpoint serverEndpoint)
        {
            return m_Driver.Connect(serverEndpoint);
        }

        private NetworkPipeline SelectPipeline(NetworkDelivery delivery)
        {
            return delivery switch
            {
                NetworkDelivery.Unreliable => NetworkPipeline.Null,
                NetworkDelivery.UnreliableSequenced => m_UnreliableSequencedFragmentedPipeline,
                NetworkDelivery.Reliable => m_ReliableSequencedPipeline,
                NetworkDelivery.ReliableSequenced => m_ReliableSequencedPipeline,
                NetworkDelivery.ReliableFragmentedSequenced => m_ReliableSequencedPipeline,
                _ => m_ReliableSequencedPipeline,
            };
        }

        public override void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery networkDelivery)
        {
            if (!m_IsStarted || !m_Driver.IsCreated || payload.Array == null || payload.Count <= 0)
            {
                return;
            }

            if (!m_ClientIdToConnection.TryGetValue(clientId, out var conn) || !conn.IsCreated)
            {
                return;
            }

            var pipeline = SelectPipeline(networkDelivery);
            int status = m_Driver.BeginSend(pipeline, conn, out var writer, payload.Count);
            if (status != 0)
            {
                // Fallback to fragmented pipeline if unreliable payload exceeds single datagram MTU
                if (pipeline == NetworkPipeline.Null)
                {
                    status = m_Driver.BeginSend(m_UnreliableFragmentedPipeline, conn, out writer, payload.Count);
                }
                if (status != 0)
                {
                    return;
                }
            }

            writer.WriteBytes(new Span<byte>(payload.Array, payload.Offset, payload.Count));
            m_Driver.EndSend(writer);
        }

        protected override void OnEarlyUpdate()
        {
            if (!m_IsStarted || !m_Driver.IsCreated) return;

            m_Driver.ScheduleUpdate().Complete();

            if (m_IsServer)
            {
                NetworkConnection accepted;
                while ((accepted = m_Driver.Accept()) != default)
                {
                    ulong newClientId = m_NextClientId++;
                    m_ClientIdToConnection[newClientId] = accepted;
                    m_ConnectionToClientId[accepted] = newClientId;
                    m_PendingConnectIds.Enqueue(newClientId);
                }
            }

            NetworkEvent ev;
            while ((ev = PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime)) != NetworkEvent.Nothing)
            {
                InvokeOnTransportEvent(ev, clientId, payload, receiveTime);
                if (!m_IsStarted || !m_Driver.IsCreated)
                {
                    break;
                }
            }
        }

        protected override void OnPostLateUpdate()
        {
            if (!m_IsStarted || !m_Driver.IsCreated) return;
            m_Driver.ScheduleFlushSend(default).Complete();
        }

        public override NetworkEvent PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime)
        {
            clientId = 0UL;
            payload = default;
            receiveTime = Time.realtimeSinceStartup;

            if (!m_IsStarted || !m_Driver.IsCreated)
            {
                return NetworkEvent.Nothing;
            }

            if (m_PendingConnectIds.Count > 0)
            {
                clientId = m_PendingConnectIds.Dequeue();
                return NetworkEvent.Connect;
            }

            while (true)
            {
                var evType = m_Driver.PopEvent(out var conn, out var reader);
                if (evType == Unity.Networking.Transport.NetworkEvent.Type.Empty)
                {
                    return NetworkEvent.Nothing;
                }

                if (!m_ConnectionToClientId.TryGetValue(conn, out clientId))
                {
                    if (!m_IsServer && conn == m_ClientConnection)
                    {
                        clientId = ServerClientId;
                    }
                    else
                    {
                        continue;
                    }
                }

                switch (evType)
                {
                    case Unity.Networking.Transport.NetworkEvent.Type.Connect:
                        return NetworkEvent.Connect;

                    case Unity.Networking.Transport.NetworkEvent.Type.Data:
                    {
                        int len = reader.Length;
                        EnsureReceiveBuffer(len);
                        if (len > 0)
                        {
                            reader.ReadBytes(new Span<byte>(m_ReceiveBuffer, 0, len));
                        }
                        payload = new ArraySegment<byte>(m_ReceiveBuffer, 0, len);
                        return NetworkEvent.Data;
                    }

                    case Unity.Networking.Transport.NetworkEvent.Type.Disconnect:
                    {
                        if (reader.Length > 0)
                        {
                            byte reasonByte = reader.ReadByte();
                            SetDisconnectEvent(MapDisconnectReason((DisconnectReason)reasonByte));
                        }
                        else
                        {
                            SetDisconnectEvent(DisconnectEvents.ClosedByRemote);
                        }
                        m_ClientIdToConnection.Remove(clientId);
                        m_ConnectionToClientId.Remove(conn);
                        if (!m_IsServer && conn == m_ClientConnection)
                        {
                            m_ClientConnection = default;
                        }
                        return NetworkEvent.Disconnect;
                    }
                }
            }
        }

        private static DisconnectEvents MapDisconnectReason(DisconnectReason reason)
        {
            return reason switch
            {
                DisconnectReason.Timeout => DisconnectEvents.ProtocolTimeout,
                DisconnectReason.MaxConnectionAttempts => DisconnectEvents.MaxConnectionAttempts,
                DisconnectReason.ClosedByRemote => DisconnectEvents.ClosedByRemote,
                DisconnectReason.AuthenticationFailure => DisconnectEvents.AuthenticationFailure,
                DisconnectReason.ProtocolError => DisconnectEvents.ProtocolError,
                _ => DisconnectEvents.Disconnected,
            };
        }

        public override void DisconnectRemoteClient(ulong clientId)
        {
            if (!m_IsStarted || !m_Driver.IsCreated) return;
            if (m_ClientIdToConnection.TryGetValue(clientId, out var conn))
            {
                m_Driver.Disconnect(conn);
                m_Driver.ScheduleUpdate().Complete();
                m_ClientIdToConnection.Remove(clientId);
                m_ConnectionToClientId.Remove(conn);
            }
        }

        public override void DisconnectLocalClient()
        {
            if (!m_IsStarted || !m_Driver.IsCreated) return;
            if (m_ClientConnection.IsCreated)
            {
                m_Driver.Disconnect(m_ClientConnection);
                m_Driver.ScheduleUpdate().Complete();
                m_ClientIdToConnection.Remove(ServerClientId);
                m_ConnectionToClientId.Remove(m_ClientConnection);
                m_ClientConnection = default;
            }
        }

        public override ulong GetCurrentRtt(ulong clientId)
        {
            return 0UL;
        }

        public override void Shutdown()
        {
            m_IsStarted = false;
            if (m_Driver.IsCreated)
            {
                foreach (var kv in m_ClientIdToConnection)
                {
                    if (kv.Value.IsCreated)
                    {
                        m_Driver.Disconnect(kv.Value);
                    }
                }
                m_Driver.ScheduleUpdate().Complete();
                m_Driver.Dispose();
                m_Driver = default;
            }
            m_ClientIdToConnection.Clear();
            m_ConnectionToClientId.Clear();
            m_PendingConnectIds.Clear();
            m_ClientConnection = default;
            SetDisconnectEvent(DisconnectEvents.TransportShutdown);
        }

        private void OnDestroy()
        {
            if (m_Driver.IsCreated)
            {
                Shutdown();
            }
        }

        public NetworkDriver GetNetworkDriver() => m_Driver;

        public NetworkEndpoint GetLocalEndpoint()
        {
            return m_Driver.IsCreated ? m_Driver.GetLocalEndpoint() : default;
        }

        public NetworkEndpoint GetEndpoint(ulong clientId)
        {
            if (m_Driver.IsCreated && m_ClientIdToConnection.TryGetValue(clientId, out var conn) && conn.IsCreated)
            {
                return m_Driver.GetRemoteEndpoint(conn);
            }
            return default;
        }

        public void SetConnectionData(string ipv4Address, ushort port, string listenAddress = null)
        {
            SetConnectionData(false, ipv4Address, port, listenAddress);
        }

        public void SetConnectionData(bool forceOverrideCommandLineArgs, string ipv4Address, ushort port, string listenAddress = null)
        {
            m_ProtocolType = ProtocolType.UnityTransport;
            ConnectionData.Address = ipv4Address ?? "127.0.0.1";
            ConnectionData.Port = port;
            ConnectionData.ServerListenAddress = listenAddress ?? string.Empty;
        }

        public void SetConnectionData(NetworkEndpoint endPoint, NetworkEndpoint listenEndPoint = default)
        {
            m_ProtocolType = ProtocolType.UnityTransport;
            ConnectionData.Address = endPoint.ToFixedStringNoPort().ToString();
            ConnectionData.Port = endPoint.Port;
            ConnectionData.ServerListenAddress = listenEndPoint.IsValid ? listenEndPoint.ToFixedStringNoPort().ToString() : string.Empty;
        }

        public void SetDebugSimulatorParameters(int packetDelay, int packetJitter, int dropRate)
        {
            DebugSimulator.PacketDelayMS = packetDelay;
            DebugSimulator.PacketJitterMS = packetJitter;
            DebugSimulator.PacketDropRate = dropRate;
        }

        public void SetRelayServerData(RelayServerData serverData)
        {
            m_ProtocolType = ProtocolType.RelayUnityTransport;
            m_RelayServerData = serverData;
            m_HasRelayData = true;
        }

        public void SetRelayServerData(string ipv4Address, ushort port, byte[] allocationIdBytes, byte[] keyBytes, byte[] connectionDataBytes, byte[] hostConnectionDataBytes = null, bool isSecure = false)
        {
            m_ProtocolType = ProtocolType.RelayUnityTransport;
            m_RelayServerData = new RelayServerData(ipv4Address, port, allocationIdBytes, connectionDataBytes, hostConnectionDataBytes ?? connectionDataBytes, keyBytes, isSecure);
            m_HasRelayData = true;
        }

        public void SetHostRelayData(string ipAddress, ushort port, byte[] allocationId, byte[] key, byte[] connectionData, bool isSecure = false)
        {
            SetRelayServerData(ipAddress, port, allocationId, key, connectionData, connectionData, isSecure);
        }

        public void SetClientRelayData(string ipAddress, ushort port, byte[] allocationId, byte[] key, byte[] connectionData, byte[] hostConnectionData, bool isSecure = false)
        {
            SetRelayServerData(ipAddress, port, allocationId, key, connectionData, hostConnectionData, isSecure);
        }

        public void SetServerSecrets(string serverCertificate, string serverPrivateKey)
        {
            m_ServerCertificate = serverCertificate;
            m_ServerPrivateKey = serverPrivateKey;
            m_UseEncryption = !string.IsNullOrEmpty(serverCertificate) && !string.IsNullOrEmpty(serverPrivateKey);
        }

        public void SetClientSecrets(string serverCommonName, string caCertificate = null)
        {
            m_ServerCommonName = serverCommonName;
            m_ClientCA = caCertificate;
            m_UseEncryption = !string.IsNullOrEmpty(serverCommonName);
        }

        protected override string GetDisconnectEventMessage(DisconnectEvents disconnectEvent)
        {
            return disconnectEvent.ToString();
        }

        protected override NetworkTopologyTypes OnCurrentTopology()
        {
            return m_NetworkManager != null && m_NetworkManager.NetworkConfig != null
                ? m_NetworkManager.NetworkConfig.NetworkTopology
                : NetworkTopologyTypes.ClientServer;
        }
    }
}
