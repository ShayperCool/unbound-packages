#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    public interface IDataBuilderResult
    {
        System.Double Duration { get; set; }
        System.String Error { get; set; }
        UnityEditor.AddressableAssets.Build.FileRegistry FileRegistry { get; set; }
        System.Int32 LocationCount { get; set; }
        System.String OutputPath { get; set; }
    }
}
