#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Settings
{
    [System.SerializableAttribute]
    public partial class AddressableAssetBuildSettings
    {
        [UnityEngine.SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("m_logResourceManagerExceptions")]
        internal System.Boolean m_LogResourceManagerExceptions;
        [UnityEngine.SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("m_bundleBuildPath")]
        internal System.String m_BundleBuildPath;
        public System.Boolean LogResourceManagerExceptions { get => m_LogResourceManagerExceptions; set => m_LogResourceManagerExceptions = value; }
        public System.String bundleBuildPath { get => m_BundleBuildPath; set => m_BundleBuildPath = value; }
        public AddressableAssetBuildSettings() {  }
    }
}
