// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace UnityEngine.UI
{
    public partial interface IMask
    {
        global::UnityEngine.RectTransform rectTransform { get; }
        bool Enabled();
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
