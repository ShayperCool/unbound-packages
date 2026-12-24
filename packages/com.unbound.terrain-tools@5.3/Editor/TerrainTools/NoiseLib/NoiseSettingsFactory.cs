using UnityEngine;

namespace UnityEditor.TerrainTools
{
    internal static class NoiseSettingsFactory
    {
        [MenuItem("Assets/Create/Noise Settings")]
        private static void CreateNoiseSettingsAsset()
        {
            NoiseSettings asset = ScriptableObject.CreateInstance<NoiseSettings>();
            ProjectWindowUtil.CreateAsset(asset, "NewNoiseSettings.asset");
        }
    }
}
