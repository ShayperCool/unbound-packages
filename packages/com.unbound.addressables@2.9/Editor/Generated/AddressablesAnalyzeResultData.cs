#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build.AnalyzeRules
{
    [System.SerializableAttribute]
    public partial class AddressablesAnalyzeResultData : UnityEngine.ISerializationCallbackReceiver
    {
        [System.SerializableAttribute]
        internal partial class RuleToResults
        {
            [UnityEngine.SerializeField]
            internal System.String RuleName;
            [UnityEngine.SerializeField]
            internal System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule.AnalyzeResult> Results;
        }

        [UnityEngine.SerializeField]
        internal System.Collections.Generic.List<UnityEditor.AddressableAssets.Build.AnalyzeRules.AddressablesAnalyzeResultData.RuleToResults> m_RuleToResults;
        public AddressablesAnalyzeResultData() {  }
        public void OnAfterDeserialize() {  }
        public void OnBeforeSerialize() {  }
    }
}
