#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build.AnalyzeRules
{
    [System.SerializableAttribute]
    public partial class AnalyzeRule
    {
        [System.SerializableAttribute]
        public partial class AnalyzeResult
        {
            [UnityEngine.SerializeField]
            internal System.String m_ResultName;
            [UnityEngine.SerializeField]
            internal UnityEditor.MessageType m_Severity;
            public System.String resultName { get; set; }
            public UnityEditor.MessageType severity { get; set; }
            public AnalyzeResult() {  }
        }

        public const System.Char kDelimiter = ':';
        protected UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule.AnalyzeResult noErrors;
        [UnityEngine.SerializeField]
        internal System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule.AnalyzeResult> m_Results;
        public virtual System.Boolean CanFix { get; set; }
        public virtual System.String ruleName { get; }
        public AnalyzeRule() {  }
        public virtual void ClearAnalysis() {  }
        public virtual void FixIssues(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) {  }
        public virtual System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule.AnalyzeResult> RefreshAnalysis(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings settings) { return default; }
    }
}
