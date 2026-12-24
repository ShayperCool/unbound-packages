#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Build.AnalyzeRules
{
    [System.ObsoleteAttribute("This has been made obsolete and is no longer functional.  Analyze result data is handled internally.")]
    [System.Serializable]
    public partial class AnalyzeResultData : UnityEngine.ScriptableObject, UnityEngine.ISerializationCallbackReceiver
    {
        public AnalyzeResultData() {  }
        public void OnAfterDeserialize() {  }
        public void OnBeforeSerialize() {  }
    }
}
