#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.BuildReportVisualizer
{
    public interface IAddressablesBuildReportAsset
    {
        System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle> Bundles { get; }
        UnityEditor.AddressableAssets.Build.Layout.BuildLayout.DataFromOtherAsset DataFromOtherAsset { get; }
        UnityEditor.AddressableAssets.Build.Layout.BuildLayout.ExplicitAsset ExplicitAsset { get; }
        System.UInt64 SizeWDependencies { get; }
    }
}
