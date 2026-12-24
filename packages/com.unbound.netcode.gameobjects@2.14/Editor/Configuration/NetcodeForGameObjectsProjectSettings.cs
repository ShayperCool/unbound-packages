using UnityEditor;
using UnityEngine;

namespace Unity.Netcode.Editor.Configuration
{
    [FilePath("ProjectSettings/NetcodeForGameObjects.asset", FilePathAttribute.Location.ProjectFolder)]
    public class NetcodeForGameObjectsProjectSettings : ScriptableSingleton<NetcodeForGameObjectsProjectSettings>
    {
        public string NetworkPrefabsPath = "Assets/DefaultNetworkPrefabs.asset";
        public string TempNetworkPrefabsPath = string.Empty;
        public bool GenerateDefaultNetworkPrefabs = true;

        public NetcodeForGameObjectsProjectSettings() { }
    }
}
