#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build.DataBuilders
{
    public interface IBuildLayoutParameters : UnityEditor.Build.Pipeline.Interfaces.IContextObject
    {
        System.String BuildResultHash { get; }
        System.Collections.Generic.Dictionary<System.String, System.String> BundleNameRemap { get; set; }
        System.String CatalogHash { get; }
    }
}
