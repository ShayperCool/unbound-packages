#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.BuildReportVisualizer
{
    [System.SerializableAttribute]
    internal partial class BuildReportWindow : UnityEditor.EditorWindow
    {
        internal enum ContentViewType { Summary = 0, Bundles = 1, Assets = 2 }
        internal enum PotentialIssuesType { None = 0, Duplicates = 1 }

        [UnityEngine.SerializeField]
        internal UnityEngine.UIElements.VisualTreeAsset m_WindowTreeAsset;
        [UnityEngine.SerializeField]
        internal UnityEngine.UIElements.VisualTreeAsset m_ReportListItemTreeAsset;
        [UnityEngine.SerializeField]
        internal UnityEngine.UIElements.VisualTreeAsset m_DetailsPanelSummaryNavigableItemTreeAsset;
        [UnityEngine.SerializeField]
        internal UnityEngine.UIElements.VisualTreeAsset m_DetailsPanelSummaryNavigableBundleTreeAsset;
        [UnityEngine.SerializeField]
        internal ContentViewType m_ActiveContentViewType;
        [UnityEngine.SerializeField]
        internal PotentialIssuesType m_ActivePotentialIssuesViewType;
    }
}
