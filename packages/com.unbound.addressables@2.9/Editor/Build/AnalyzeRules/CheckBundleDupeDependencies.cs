#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build.AnalyzeRules
{
    public partial class CheckBundleDupeDependencies : UnityEditor.AddressableAssets.Build.AnalyzeRules.BundleRuleBase
    {
        protected internal partial struct CheckDupeResult
        {
            public System.String AssetPath;
            public System.String DuplicatedFile;
            public UnityEditor.GUID DuplicatedGroupGuid;
            public UnityEditor.AddressableAssets.Settings.AddressableAssetGroup Group;
        }

        protected internal partial struct ExtraCheckBundleDupeData
        {
            public System.Boolean ResultsInverted;
        }

        public override System.Boolean CanFix => default;
        protected System.Collections.Generic.IEnumerable<UnityEditor.AddressableAssets.Build.AnalyzeRules.CheckBundleDupeDependencies.CheckDupeResult> CheckDupeResults { get; }
        public override System.String ruleName => default;
        public CheckBundleDupeDependencies() {  }
        protected internal System.Collections.Generic.IEnumerable<UnityEditor.AddressableAssets.Build.AnalyzeRules.CheckBundleDupeDependencies.CheckDupeResult> CalculateDuplicates(System.Collections.Generic.Dictionary<UnityEditor.GUID, System.Collections.Generic.List<System.String>> implicitGuids, UnityEditor.AddressableAssets.Build.DataBuilders.AddressableAssetsBuildContext aaContext) { return default; }
        protected System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule.AnalyzeResult> CheckForDuplicateDependencies(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) { return default; }
        public override void ClearAnalysis() {  }
        public override void FixIssues(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) {  }
        public override System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule.AnalyzeResult> RefreshAnalysis(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) { return default; }
    }
}
