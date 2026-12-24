// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial interface ITextElement
    {
        global::UnityEngine.Material sharedMaterial { get; }
        int GetInstanceID();
        void Rebuild(global::UnityEngine.UI.CanvasUpdate update);
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
