// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace UnityEngine.UI
{
    public partial interface IClippable
    {
        global::UnityEngine.GameObject gameObject { get; }
        global::UnityEngine.RectTransform rectTransform { get; }
        void Cull(global::UnityEngine.Rect clipRect, bool validRect);
        void RecalculateClipping();
        void SetClipRect(global::UnityEngine.Rect value, bool validRect);
        void SetClipSoftness(global::UnityEngine.Vector2 clipSoftness);
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
