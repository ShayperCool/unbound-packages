// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial class DynamicResolutionHandler
    {
        public static void ClearSelectedCamera() {  }
        public float GetLowResMultiplier(float targetLowRes) { return default; }
        public float GetLowResMultiplier(float targetLowRes, float minimumThreshold) { return default; }
        public static void SetActiveDynamicScalerSlot(global::UnityEngine.Rendering.DynamicResScalerSlot slot) {  }
        public void SetCurrentCameraRequest(bool cameraRequest) {  }
        public static void SetDynamicResScaler(global::UnityEngine.Rendering.PerformDynamicRes scaler, global::UnityEngine.Rendering.DynamicResScalePolicyType scalerType = (global::UnityEngine.Rendering.DynamicResScalePolicyType)(1)) {  }
        public static void SetSystemDynamicResScaler(global::UnityEngine.Rendering.PerformDynamicRes scaler, global::UnityEngine.Rendering.DynamicResScalePolicyType scalerType = (global::UnityEngine.Rendering.DynamicResScalePolicyType)(1)) {  }
        public static void SetUpscaleFilter(global::UnityEngine.Camera camera, global::UnityEngine.Rendering.DynamicResUpscaleFilter filter) {  }
        public enum UpsamplerScheduleType
        {
            BeforePost = 0,
            AfterDepthOfField = 1,
            AfterPost = 2,
        }
    }
}
