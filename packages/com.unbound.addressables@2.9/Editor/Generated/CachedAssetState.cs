#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    [System.SerializableAttribute]
    public partial class CachedAssetState : System.IEquatable<UnityEditor.AddressableAssets.Build.CachedAssetState>
    {
        public UnityEditor.AddressableAssets.Build.AssetState asset;
        public System.String bundleFileId;
        [System.NonSerialized]
        public System.Object data;
        public UnityEditor.AddressableAssets.Build.AssetState[] dependencies;
        public System.String groupGuid;
        public CachedAssetState() {  }
        public System.Boolean Equals(UnityEditor.AddressableAssets.Build.CachedAssetState other) { return default; }
    }
}
