// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace UnityEngine.UI
{
    public partial interface ILayoutElement
    {
        float flexibleHeight { get; }
        float flexibleWidth { get; }
        int layoutPriority { get; }
        float minHeight { get; }
        float minWidth { get; }
        float preferredHeight { get; }
        float preferredWidth { get; }
        void CalculateLayoutInputHorizontal();
        void CalculateLayoutInputVertical();
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
