#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    [UnityEngine.CreateAssetMenuAttribute(menuName = "Addressables/Auto Group Generator/Settings")]
    [System.Serializable]
    public partial class AutoGroupGeneratorSettings : UnityEngine.ScriptableObject
    {
        public System.Collections.Generic.List<AutoGroupGenerator.InputRule> InputRules;
        public System.Collections.Generic.List<AutoGroupGenerator.OutputRule> OutputRules;
        [UnityEngine.SerializeField]
        internal System.Boolean m_RemoveUnnecessaryEntries;
        [UnityEngine.SerializeField]
        internal System.Boolean m_RemoveEmptyGroups;
        [UnityEngine.SerializeField]
        internal System.Boolean m_RemoveAddressableScenesFromBuildProfile;
        [UnityEngine.SerializeField]
        internal System.Boolean m_SortAddressableGroups;
        [UnityEngine.SerializeField]
        internal System.Boolean m_ScanForUnsupportedFiles;
        [UnityEngine.SerializeField]
        internal AutoGroupGenerator.LastProcessingStep m_LastProcessingStep;
        [UnityEngine.SerializeField]
        internal AutoGroupGenerator.ProcessStepReport m_ProcessReport;
        [UnityEngine.SerializeField]
        internal AutoGroupGenerator.LogLevelID m_LogLevel;
        public AutoGroupGenerator.LastProcessingStep LastProcessingStep { get; }
        public AutoGroupGenerator.LogLevelID LogLevel { get; }
        public AutoGroupGenerator.ProcessStepReport ProcessReport { get; }
        public System.Boolean RemoveAddressableScenesFromBuildProfile { get; }
        public System.Boolean RemoveEmptyGroups { get; }
        public System.Boolean RemoveUnnecessaryEntries { get; }
        public System.Boolean SaveGraphOnDisk { get; }
        public System.Boolean ScanForUnsupportedFiles { get; }
        public System.Boolean SortAddressableGroups { get; }
        public AutoGroupGeneratorSettings() {  }
        public void Validate() {  }
    }
}
