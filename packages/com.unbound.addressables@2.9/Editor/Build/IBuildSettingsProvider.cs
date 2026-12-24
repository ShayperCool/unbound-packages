#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    public interface IBuildSettingsProvider
    {
        UnityEditor.BuildTarget activeBuildTarget { get; }
        System.Boolean development { get; }
        System.String[] extraScriptingDefines { get; }
    }
}
