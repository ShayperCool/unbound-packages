using System;
using UnityEngine;

namespace Unity.Netcode.Transports.SinglePlayer
{
    [AddComponentMenu("Netcode/Single Player Transport")]
    [HelpURL("https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@latest/?subfolder=/api/Unity.Netcode.Transports.SinglePlayer.SinglePlayerTransport.html")]
    public class SinglePlayerTransport : NetworkTransport
    {
        public override ulong ServerClientId => 0UL;

        public SinglePlayerTransport() { }

        public override void Initialize(NetworkManager networkManager = null)
        {
        }

        public override bool StartServer() => true;

        public override bool StartClient() => false;

        public override void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery networkDelivery)
        {
            // Single-player host executes locally; no remote peers exist.
        }

        public override NetworkEvent PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime)
        {
            clientId = 0UL;
            payload = default;
            receiveTime = 0f;
            return NetworkEvent.Nothing;
        }

        public override void DisconnectRemoteClient(ulong clientId)
        {
        }

        public override void DisconnectLocalClient()
        {
        }

        public override ulong GetCurrentRtt(ulong clientId) => 0UL;

        public override void Shutdown()
        {
        }

        protected override NetworkTopologyTypes OnCurrentTopology()
        {
            return NetworkTopologyTypes.ClientServer;
        }
    }
}
