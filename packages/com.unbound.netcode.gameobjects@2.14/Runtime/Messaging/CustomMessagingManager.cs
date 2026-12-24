using System;
using System.Collections.Generic;
using Unity.Collections;

namespace Unity.Netcode
{
    public class CustomMessagingManager
    {
        public delegate void HandleNamedMessageDelegate(ulong senderClientId, FastBufferReader messagePayload);
        public delegate void UnnamedMessageDelegate(ulong clientId, FastBufferReader reader);

        private readonly NetworkManager m_NetworkManager;
        private readonly Dictionary<ulong, HandleNamedMessageDelegate> m_NamedHandlers = new Dictionary<ulong, HandleNamedMessageDelegate>(16);

        public event UnnamedMessageDelegate OnUnnamedMessage;

        internal CustomMessagingManager(NetworkManager networkManager)
        {
            m_NetworkManager = networkManager;
        }

        public void RegisterNamedMessageHandler(string name, HandleNamedMessageDelegate callback)
        {
            if (string.IsNullOrEmpty(name)) return;
            ulong hash = NetcodeHashing.Hash64(name);
            m_NamedHandlers[hash] = callback;
        }

        public void UnregisterNamedMessageHandler(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            ulong hash = NetcodeHashing.Hash64(name);
            m_NamedHandlers.Remove(hash);
        }

        public void SendNamedMessage(string messageName, ulong clientId, FastBufferWriter messageStream, NetworkDelivery networkDelivery = NetworkDelivery.ReliableSequenced)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || string.IsNullOrEmpty(messageName)) return;
            m_NetworkManager.SendNamedCustomMessage(messageName, clientId, messageStream, networkDelivery);
        }

        public void SendNamedMessage(string messageName, IReadOnlyList<ulong> clientIds, FastBufferWriter messageStream, NetworkDelivery networkDelivery = NetworkDelivery.ReliableSequenced)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || string.IsNullOrEmpty(messageName) || clientIds == null) return;
            for (int i = 0; i < clientIds.Count; i++)
            {
                m_NetworkManager.SendNamedCustomMessage(messageName, clientIds[i], messageStream, networkDelivery);
            }
        }

        public void SendNamedMessageToAll(string messageName, FastBufferWriter messageStream, NetworkDelivery networkDelivery = NetworkDelivery.ReliableSequenced)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || string.IsNullOrEmpty(messageName)) return;
            if (m_NetworkManager.IsServer)
            {
                var ids = m_NetworkManager.ConnectedClientsIds;
                for (int i = 0; i < ids.Count; i++)
                {
                    m_NetworkManager.SendNamedCustomMessage(messageName, ids[i], messageStream, networkDelivery);
                }
            }
            else
            {
                m_NetworkManager.SendNamedCustomMessage(messageName, NetworkManager.ServerClientId, messageStream, networkDelivery);
            }
        }

        public void SendUnnamedMessage(ulong clientId, FastBufferWriter messageBuffer, NetworkDelivery networkDelivery = NetworkDelivery.ReliableSequenced)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening) return;
            m_NetworkManager.SendUnnamedCustomMessage(clientId, messageBuffer, networkDelivery);
        }

        public void SendUnnamedMessage(IReadOnlyList<ulong> clientIds, FastBufferWriter messageBuffer, NetworkDelivery networkDelivery = NetworkDelivery.ReliableSequenced)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening || clientIds == null) return;
            for (int i = 0; i < clientIds.Count; i++)
            {
                m_NetworkManager.SendUnnamedCustomMessage(clientIds[i], messageBuffer, networkDelivery);
            }
        }

        public void SendUnnamedMessageToAll(FastBufferWriter messageBuffer, NetworkDelivery networkDelivery = NetworkDelivery.ReliableSequenced)
        {
            if (m_NetworkManager == null || !m_NetworkManager.IsListening) return;
            if (m_NetworkManager.IsServer)
            {
                var ids = m_NetworkManager.ConnectedClientsIds;
                for (int i = 0; i < ids.Count; i++)
                {
                    m_NetworkManager.SendUnnamedCustomMessage(ids[i], messageBuffer, networkDelivery);
                }
            }
            else
            {
                m_NetworkManager.SendUnnamedCustomMessage(NetworkManager.ServerClientId, messageBuffer, networkDelivery);
            }
        }

        internal void InvokeNamedMessage(ulong nameHash, ulong senderClientId, FastBufferReader payload)
        {
            if (m_NamedHandlers.TryGetValue(nameHash, out var handler) && handler != null)
            {
                handler.Invoke(senderClientId, payload);
            }
        }

        internal void InvokeUnnamedMessage(ulong senderClientId, FastBufferReader payload)
        {
            OnUnnamedMessage?.Invoke(senderClientId, payload);
        }

        internal void Clear()
        {
            m_NamedHandlers.Clear();
        }
    }
}
