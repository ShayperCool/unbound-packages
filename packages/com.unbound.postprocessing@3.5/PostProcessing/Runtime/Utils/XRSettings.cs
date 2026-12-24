// Platform-agnostic XR helper stub for conditional XR module compilation.
namespace UnityEngine.Rendering.PostProcessing
{
    static class XRSettingsHelper
    {
        internal static bool enabled
        {
            get
            {
#if ENABLE_VR_MODULE && ENABLE_XR_MODULE
                return UnityEngine.XR.XRSettings.enabled;
#else
                return false;
#endif
            }
        }
    }
}
