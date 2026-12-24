using UnityEditor;

namespace Unity.Netcode.Editor.Configuration
{
    public class NetworkPrefabProcessor : AssetPostprocessor
    {
        public static string DefaultNetworkPrefabsPath =>
            NetcodeForGameObjectsProjectSettings.instance != null
                ? NetcodeForGameObjectsProjectSettings.instance.NetworkPrefabsPath
                : "Assets/DefaultNetworkPrefabs.asset";

        public NetworkPrefabProcessor() { }
    }
}
