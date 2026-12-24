#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets
{
    [UnityEngine.CreateAssetMenuAttribute(fileName = "BinaryCatalogInitialization.asset", menuName = "Addressables/Initialization/Binary Catalog Initialization Settings")]
    [System.Serializable]
    public partial class BinaryCatalogInitializationSettings : UnityEngine.ScriptableObject, UnityEngine.ResourceManagement.Util.IObjectInitializationDataProvider
    {
        public System.Int32 BinaryStorageBufferCacheSize;
        public System.Int32 CatalogLocationCacheSize;
        public System.String Name { get; }
        public BinaryCatalogInitializationSettings() {  }
        public UnityEngine.ResourceManagement.Util.ObjectInitializationData CreateObjectInitializationData() { return default; }
    }
}
