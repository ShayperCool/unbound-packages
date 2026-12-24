#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build.AnalyzeRules
{
    public partial class BundleRuleBase : UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule
    {
        protected internal partial struct ResultData
        {
            public System.String AssetBundleName;
            public System.String AssetPath;
            public System.String ResourcePath;
        }

        protected internal System.Collections.Generic.List<UnityEditor.AssetBundleBuild> AllBundleInputDefs { get; }
        public override System.Boolean CanFix => default;
        protected UnityEditor.AddressableAssets.Build.BuildPipelineTasks.ExtractDataTask ExtractData { get; }
        protected System.Collections.Generic.Dictionary<System.String, System.Collections.Generic.List<UnityEditor.GUID>> ResourcesToDependencies { get; }
        protected System.Collections.Generic.IEnumerable<UnityEditor.AddressableAssets.Build.AnalyzeRules.BundleRuleBase.ResultData> Results { get; }
        public BundleRuleBase() {  }
        protected UnityEditor.Build.Pipeline.ReturnCode BuildAndGetResourceDependencies(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings, System.String[] builtInResourcesPaths) { return default; }
        protected internal virtual void BuiltInResourcesToDependenciesMap(System.String[] resourcePaths) {  }
        protected System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule.AnalyzeResult> CalculateBuiltInResourceDependenciesToBundleDependecies(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings, System.String[] builtInResourcesPaths) { return default; }
        protected internal void CalculateInputDefinitions(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) {  }
        public override void ClearAnalysis() {  }
        protected System.String ConvertBundleName(System.String bundleName, System.String groupName) { return default; }
        protected internal void ConvertBundleNamesToGroupNames(UnityEditor.AddressableAssets.Build.DataBuilders.AddressableAssetsBuildContext buildContext) {  }
        protected internal static UnityEditor.AssetBundleBuild CreateUniqueBundle(UnityEditor.AssetBundleBuild bid, System.Collections.Generic.Dictionary<System.String, System.String> bundleToAssetGroup) { return default; }
        public override void FixIssues(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) {  }
        protected System.Collections.Generic.List<UnityEditor.GUID> GetAllBundleDependencies() { return default; }
        protected internal UnityEditor.AddressableAssets.Build.DataBuilders.AddressableAssetsBuildContext GetBuildContext(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) { return default; }
        protected internal System.Collections.Generic.Dictionary<UnityEditor.GUID, System.Collections.Generic.List<System.String>> GetImplicitGuidToFilesMap() { return default; }
        protected System.Collections.Generic.List<UnityEditor.GUID> GetImplicitGuidsForBundle(System.String fileName) { return default; }
        protected internal virtual System.String[] GetResourcePaths() { return default; }
        protected internal void IntersectResourcesDepedenciesWithBundleDependencies(System.Collections.Generic.List<UnityEditor.GUID> bundleDependencyGuids) {  }
        protected System.Boolean IsValidPath(System.String path) { return default; }
        public override System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule.AnalyzeResult> RefreshAnalysis(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) { return default; }
        protected internal UnityEditor.Build.Pipeline.ReturnCode RefreshBuild(UnityEditor.AddressableAssets.Build.DataBuilders.AddressableAssetsBuildContext buildContext) { return default; }
    }
}
