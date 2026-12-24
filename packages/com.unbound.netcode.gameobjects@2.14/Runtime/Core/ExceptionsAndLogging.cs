using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace Unity.Netcode
{
    public enum LogLevel
    {
        Developer = 0,
        Normal = 1,
        Error = 2,
        Nothing = 3,
    }

    public enum NetworkTopologyTypes
    {
        ClientServer = 0,
        DistributedAuthority = 1,
    }

    public enum ConnectionEvent
    {
        ClientConnected = 0,
        PeerConnected = 1,
        ClientDisconnected = 2,
        PeerDisconnected = 3,
    }

    public struct ConnectionEventData
    {
        public ConnectionEvent EventType;
        public ulong ClientId;
        public NativeArray<ulong> PeerClientIds;
    }

    public static class NetworkLog
    {
        public static LogLevel CurrentLogLevel => NetworkManager.Singleton != null ? NetworkManager.Singleton.LogLevel : LogLevel.Normal;

        public static void LogInfo(string message)
        {
            if (CurrentLogLevel <= LogLevel.Normal)
            {
                Debug.Log($"[Netcode] {message}");
            }
        }

        public static void LogWarning(string message)
        {
            if (CurrentLogLevel <= LogLevel.Normal)
            {
                Debug.LogWarning($"[Netcode] {message}");
            }
        }

        public static void LogError(string message)
        {
            if (CurrentLogLevel <= LogLevel.Error)
            {
                Debug.LogError($"[Netcode] {message}");
            }
        }

        public static void LogInfoServer(string message) => LogInfo(message);
        public static void LogInfoSessionOwner(string message) => LogInfo(message);
        public static void LogWarningServer(string message) => LogWarning(message);
        public static void LogErrorServer(string message) => LogError(message);
    }

    public class CommandLineOptions
    {
        private static CommandLineOptions s_Instance;
        public static CommandLineOptions Instance => s_Instance ??= new CommandLineOptions();

        private readonly Dictionary<string, string> m_Args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public CommandLineOptions()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.IsNullOrEmpty(a)) continue;
                int eq = a.IndexOf('=');
                if (eq > 0)
                {
                    m_Args[a.Substring(0, eq)] = a.Substring(eq + 1);
                }
                else if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                {
                    m_Args[a] = args[i + 1];
                }
                else
                {
                    m_Args[a] = string.Empty;
                }
            }
        }

        public string GetArg(string arg)
        {
            return arg != null && m_Args.TryGetValue(arg, out var val) ? val : null;
        }

        public static bool TryGetArg(string arg, out string argValue)
        {
            if (arg != null && Instance.m_Args.TryGetValue(arg, out argValue))
            {
                return true;
            }
            argValue = null;
            return false;
        }
    }

    [Obsolete("Not used anymore.")]
    public class NotListeningException : Exception
    {
        public NotListeningException() { }
        public NotListeningException(string message) : base(message) { }
        public NotListeningException(string message, Exception inner) : base(message, inner) { }
    }

    public class NotServerException : Exception
    {
        public NotServerException() { }
        public NotServerException(string message) : base(message) { }
        public NotServerException(string message, Exception inner) : base(message, inner) { }
    }

    public class SpawnStateException : Exception
    {
        public SpawnStateException() { }
        public SpawnStateException(string message) : base(message) { }
        public SpawnStateException(string message, Exception inner) : base(message, inner) { }
    }

    public class VisibilityChangeException : Exception
    {
        public VisibilityChangeException() { }
        public VisibilityChangeException(string message) : base(message) { }
        public VisibilityChangeException(string message, Exception inner) : base(message, inner) { }
    }

    public class RpcException : Exception
    {
        public RpcException(string message) : base(message) { }
    }

    public class InvalidChannelException : Exception
    {
        public InvalidChannelException(string message) : base(message) { }
    }

    public class InvalidParentException : Exception
    {
        public InvalidParentException() { }
        public InvalidParentException(string message) : base(message) { }
        public InvalidParentException(string message, Exception innerException) : base(message, innerException) { }
    }

    public class NetworkConfigurationException : Exception
    {
        public NetworkConfigurationException() { }
        public NetworkConfigurationException(string message) : base(message) { }
        public NetworkConfigurationException(string message, Exception inner) : base(message, inner) { }
    }

    public class NetworkClient
    {
        public ulong ClientId;
        public NetworkObject PlayerObject;

        internal NetworkManager NetworkManager;
        internal bool InternalIsSessionOwner;
        internal bool InternalDAHost;

        public bool DAHost => InternalDAHost;
        public bool IsSessionOwner => InternalIsSessionOwner;
        public NetworkTopologyTypes NetworkTopologyType => NetworkManager != null && NetworkManager.NetworkConfig != null
            ? NetworkManager.NetworkConfig.NetworkTopology
            : NetworkTopologyTypes.ClientServer;

        public NetworkObject[] OwnedObjects
        {
            get
            {
                if (NetworkManager == null || NetworkManager.SpawnManager == null)
                {
                    return Array.Empty<NetworkObject>();
                }
                return NetworkManager.SpawnManager.GetClientOwnedObjects(ClientId);
            }
        }

        public NetworkClient() { }
    }

    public class PendingClient
    {
        public enum State
        {
            PendingConnection = 0,
            PendingApproval = 1,
        }

        internal ulong InternalClientId;
        internal State InternalState;
        internal float ConnectStartTime;

        public ulong ClientId => InternalClientId;
        public State ConnectionState => InternalState;

        public PendingClient() { }
    }

    public sealed class NetworkConnectionManager
    {
        internal bool InternalIsListening;
        internal string InternalDisconnectReason = string.Empty;

        public bool IsListening => InternalIsListening;
        public string DisconnectReason => InternalDisconnectReason;

        public event Action<ulong> OnClientConnectedCallback;
        public event Action<ulong> OnClientDisconnectCallback;
        public event Action<NetworkManager, ConnectionEventData> OnConnectionEvent;
        public event Action OnTransportFailure;

        public NetworkConnectionManager() { }

        internal void InvokeClientConnected(ulong clientId) => OnClientConnectedCallback?.Invoke(clientId);
        internal void InvokeClientDisconnected(ulong clientId) => OnClientDisconnectCallback?.Invoke(clientId);
        internal void InvokeConnectionEvent(NetworkManager nm, ConnectionEventData data) => OnConnectionEvent?.Invoke(nm, data);
        internal void InvokeTransportFailure() => OnTransportFailure?.Invoke();
    }
}
