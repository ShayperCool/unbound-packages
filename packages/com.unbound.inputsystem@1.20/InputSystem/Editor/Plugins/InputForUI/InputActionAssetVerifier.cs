#if UNITY_EDITOR
namespace UnityEngine.InputSystem.Editor.Plugins.InputForUI
{
    internal static class InputActionAssetVerifier
    {
        internal static bool Verify(InputActionAsset asset) => asset != null;
    }
}
#endif
