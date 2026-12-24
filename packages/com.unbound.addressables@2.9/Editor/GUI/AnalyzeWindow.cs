#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.GUI
{
    [System.Serializable]
    public partial class AnalyzeWindow : UnityEditor.EditorWindow
    {
        [UnityEngine.SerializeField]
        internal UnityEditor.AddressableAssets.GUI.AnalyzeRuleGUI m_AnalyzeEditor;
        public AnalyzeWindow() {  }
        public static void RegisterNewRule<TRule>() where TRule : UnityEditor.AddressableAssets.Build.AnalyzeRules.AnalyzeRule, new() {  }
    }
}
