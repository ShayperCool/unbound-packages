#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.BuildReportVisualizer
{
    public interface IAddressablesBuildReportItem
    {
        System.String Name { get; }
        void CreateGUI(UnityEngine.UIElements.VisualElement rootVisualElement);
        System.String GetCellContent(System.String colName);
        System.String GetSortContent(System.String colName);
    }
}
