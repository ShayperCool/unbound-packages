using UnityEngine;

namespace Unity.Netcode.Editor
{
    public class NetworkManagerHelper : NetworkManager.INetworkManagerHelper
    {
        public NetworkManagerHelper() { }

        public string NetworkManagerAndNetworkObjectNotAllowedMessage()
        {
            return "NetworkManager cannot have a NetworkObject component attached to the same GameObject.";
        }

        public void CheckAndNotifyUserNetworkObjectRemoved(NetworkManager networkManager, bool editorTest = false)
        {
            if (networkManager == null) return;
            if (networkManager.TryGetComponent<NetworkObject>(out var no))
            {
                if (!editorTest)
                {
                    Debug.LogError(NetworkManagerAndNetworkObjectNotAllowedMessage());
                }
                UnityEngine.Object.DestroyImmediate(no);
            }
        }

        public bool NotifyUserOfNestedNetworkManager(NetworkManager networkManager, bool ignoreNetworkManagerCache = false, bool editorTest = false)
        {
            if (networkManager == null) return false;
            bool nested = networkManager.transform.parent != null;
            if (nested && !editorTest)
            {
                Debug.LogWarning("NetworkManager should be placed on a root GameObject.");
            }
            return nested;
        }

        NetworkManager.NetcodeAnalytics NetworkManager.INetworkManagerHelper.Analytics()
        {
            return new NetworkManager.NetcodeAnalytics();
        }
    }
}
