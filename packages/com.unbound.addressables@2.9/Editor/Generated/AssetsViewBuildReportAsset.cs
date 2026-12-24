#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.BuildReportVisualizer
{
    public partial class AssetsViewBuildReportAsset : UnityEditor.AddressableAssets.BuildReportVisualizer.AssetsViewBuildReportItem, UnityEditor.AddressableAssets.BuildReportVisualizer.IAddressablesBuildReportAsset
    {
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset> ExternallyReferencedAssets { get; }
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.DataFromOtherAsset> ImplicitDependencies { get; }
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset> InternallyReferencedAssets { get; }
        public AssetsViewBuildReportAsset(UnityEditor.AddressableAssets.Build.Layout.BuildLayout.DataFromOtherAsset asset) {  }
        public AssetsViewBuildReportAsset(UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset asset) {  }
    }
}
