using System;
using UnityEngine;

namespace Unity.Netcode
{
    public enum NetworkDelivery
    {
        Unreliable = 0,
        UnreliableSequenced = 1,
        Reliable = 2,
        ReliableSequenced = 3,
        ReliableFragmentedSequenced = 4,
    }

    public enum NetworkEvent
    {
        Data = 0,
        Connect = 1,
        Disconnect = 2,
        TransportFailure = 3,
        Nothing = 4,
    }

    public abstract class NetworkTransport : MonoBehaviour
    {
        public enum DisconnectEvents
        {
            TransportShutdown = 0,
            Disconnected = 1,
            ProtocolTimeout = 2,
            MaxConnectionAttempts = 3,
            ClosedByRemote = 4,
            ClosedRemoteConnection = 5,
            AuthenticationFailure = 6,
            ProtocolError = 7,
        }

        public delegate void TransportEventDelegate(NetworkEvent eventType, ulong clientId, ArraySegment<byte> payload, float receiveTime);

        public event TransportEventDelegate OnTransportEvent;

        private DisconnectEvents m_DisconnectEvent = DisconnectEvents.TransportShutdown;
        private string m_DisconnectEventMessage;

        public DisconnectEvents DisconnectEvent => m_DisconnectEvent;
        public string DisconnectEventMessage => m_DisconnectEventMessage ?? GetDisconnectEventMessage(m_DisconnectEvent);
        public virtual bool IsSupported => true;
        public abstract ulong ServerClientId { get; }

        public abstract void Initialize(NetworkManager networkManager = null);
        public abstract bool StartServer();
        public abstract bool StartClient();
        public abstract void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery networkDelivery);
        public abstract NetworkEvent PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime);
        public abstract void DisconnectRemoteClient(ulong clientId);
        public abstract void DisconnectLocalClient();
        public abstract ulong GetCurrentRtt(ulong clientId);
        public abstract void Shutdown();

        public void EarlyUpdate()
        {
            OnEarlyUpdate();
        }

        public void PostLateUpdate()
        {
            OnPostLateUpdate();
        }

        protected virtual void OnEarlyUpdate()
        {
        }

        protected virtual void OnPostLateUpdate()
        {
        }

        protected virtual NetworkTopologyTypes OnCurrentTopology()
        {
            return NetworkTopologyTypes.ClientServer;
        }

        protected virtual string GetDisconnectEventMessage(DisconnectEvents disconnectEvent)
        {
            return disconnectEvent.ToString();
        }

        protected void SetDisconnectEvent(DisconnectEvents disconnectEvent, string message = null)
        {
            m_DisconnectEvent = disconnectEvent;
            m_DisconnectEventMessage = message;
        }

        protected void InvokeOnTransportEvent(NetworkEvent eventType, ulong clientId, ArraySegment<byte> payload, float receiveTime)
        {
            OnTransportEvent?.Invoke(eventType, clientId, payload, receiveTime);
        }
    }

    public abstract class TestingNetworkTransport : NetworkTransport
    {
    }
}
