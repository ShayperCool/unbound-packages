#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    public enum LastProcessingStep
    {
        None = 0,
        InputAssets = 10,
        GenerateDependencyGraph = 11,
        GenerateSubGraphs = 12,
        GenerateGroupLayout = 13,
        GenerateAddressableGroups = 14,
        Cleanup = 15,
        All = 100,
    }
}
