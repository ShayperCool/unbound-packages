// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial struct RTHandleStaticHelpers
    {
        public static global::UnityEngine.Rendering.RTHandle s_RTHandleWrapper;

        public static void SetRTHandleStaticWrapper(global::UnityEngine.Rendering.RenderTargetIdentifier rtId)
        {
            if (s_RTHandleWrapper == null)
                s_RTHandleWrapper = global::UnityEngine.Rendering.RTHandles.Alloc(rtId);
            else
                s_RTHandleWrapper.SetTexture(rtId, "");
        }

        public static void SetRTHandleUserManagedWrapper(ref global::UnityEngine.Rendering.RTHandle rtWrapper, global::UnityEngine.Rendering.RenderTargetIdentifier rtId)
        {
            if (rtWrapper == null)
                return;
            rtWrapper.SetTexture(rtId, "");
        }
    }
}
