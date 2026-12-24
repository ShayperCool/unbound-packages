#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    [System.SerializableAttribute]
    public partial class AddressablesContentState
    {
        public UnityEditor.AddressableAssets.Build.CachedBundleState[] cachedBundles;
        public UnityEditor.AddressableAssets.Build.CachedAssetState[] cachedInfos;
        public System.String editorVersion;
        public System.String playerVersion;
        public System.String remoteCatalogLoadPath;
        public AddressablesContentState() {  }
    }
}
