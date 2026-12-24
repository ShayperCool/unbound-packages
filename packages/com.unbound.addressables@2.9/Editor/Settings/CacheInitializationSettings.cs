#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Settings
{
    [UnityEngine.CreateAssetMenuAttribute(fileName = "CacheInitializationSettings.asset", menuName = "Addressables/Initialization/Cache Initialization Settings")]
    [System.Serializable]
    public partial class CacheInitializationSettings : UnityEngine.ScriptableObject, UnityEngine.ResourceManagement.Util.IObjectInitializationDataProvider
    {
        [UnityEngine.SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("m_data")]
        internal UnityEngine.AddressableAssets.Initialization.CacheInitializationData m_Data;
        public UnityEngine.AddressableAssets.Initialization.CacheInitializationData Data { get; set; }
        public System.String Name { get; }
        public CacheInitializationSettings() {  }
        public UnityEngine.ResourceManagement.Util.ObjectInitializationData CreateObjectInitializationData() { return default; }
    }
}
