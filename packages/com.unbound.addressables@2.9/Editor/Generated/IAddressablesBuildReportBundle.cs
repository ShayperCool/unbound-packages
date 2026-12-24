#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.BuildReportVisualizer
{
    public interface IAddressablesBuildReportBundle
    {
        UnityEditor.AddressableAssets.Build.Layout.BuildLayout.Bundle Bundle { get; }
    }
}
