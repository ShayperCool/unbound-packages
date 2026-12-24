#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [System.FlagsAttribute]
    public enum ProcessStepReport
    {
        InputAssets = 1,
        DependencyGraph = 2,
        SubGraphs = 4,
        GroupLayout = 8,
        AddressableGroups = 16,
        Cleanup = 32,
    }
}
