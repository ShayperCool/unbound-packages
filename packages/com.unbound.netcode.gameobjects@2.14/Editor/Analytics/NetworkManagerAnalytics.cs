using System;

namespace Unity.Netcode.Editor
{
    [Serializable]
    internal struct NetworkManagerAnalytics
    {
        public bool IsDistributedAuthority;
        public bool WasServer;
        public bool WasClient;
        public bool UsedCMBService;
        public bool IsUsingMultiplayerSDK;
        public string NetworkTransport;
        public bool EnableSceneManagement;
        public int TickRate;
    }
}
