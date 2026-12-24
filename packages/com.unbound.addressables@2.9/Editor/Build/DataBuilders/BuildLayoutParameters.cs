#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build.DataBuilders
{
    public partial class BuildLayoutParameters : UnityEditor.AddressableAssets.Build.DataBuilders.IBuildLayoutParameters
    {
        public System.String BuildResultHash { get; }
        public System.Collections.Generic.Dictionary<System.String, System.String> BundleNameRemap { get; set; }
        public System.String CatalogHash { get; }
        public BuildLayoutParameters(System.Collections.Generic.Dictionary<System.String, System.String> bundleNameRemap) {  }
        public BuildLayoutParameters(System.Collections.Generic.Dictionary<System.String, System.String> bundleNameRemap, UnityEngine.AddressableAssets.ResourceLocators.ContentCatalogData contentCatalogData) {  }
    }
}
