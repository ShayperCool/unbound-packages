#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build
{
    public partial class EditorBuildSettingsProvider : UnityEditor.AddressableAssets.Build.IBuildSettingsProvider
    {
        public static readonly UnityEditor.AddressableAssets.Build.EditorBuildSettingsProvider Default;
        public UnityEditor.BuildTarget activeBuildTarget { get; }
        public System.Boolean development { get; }
        public System.String[] extraScriptingDefines { get; }
        public EditorBuildSettingsProvider() {  }
    }
}
