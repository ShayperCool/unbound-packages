#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.BuildReportVisualizer
{
    public partial class AssetsViewBuildReportItem : UnityEditor.AddressableAssets.BuildReportVisualizer.IAddressablesBuildReportItem
    {
        public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle Bundle { get; set; }
        public System.String BundleName { get; set; }
        public System.UInt64 BundleSize { get; set; }
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle> Bundles { get; set; }
        public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.DataFromOtherAsset DataFromOtherAsset { get; set; }
        public UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset ExplicitAsset { get; set; }
        public System.UInt64 FileSizePlusRefs { get; set; }
        public System.UInt64 FileSizeUncompressed { get; set; }
        public System.String GroupName { get; set; }
        public System.String Name { get; set; }
        public System.Int32 RefsBy { get; set; }
        public System.Int32 RefsTo { get; set; }
        public System.UInt64 SizeWDependencies { get; }
        public AssetsViewBuildReportItem() {  }
        public virtual void CreateGUI(UnityEngine.UIElements.VisualElement rootVisualElement) {  }
        public virtual System.String GetCellContent(System.String colName) { return default; }
        public System.String GetSortContent(System.String colName) { return default; }
    }
}
