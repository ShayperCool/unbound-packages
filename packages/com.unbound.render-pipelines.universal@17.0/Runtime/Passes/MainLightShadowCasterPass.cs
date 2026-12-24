// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal.Internal
{
    public partial class MainLightShadowCasterPass : global::UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        public MainLightShadowCasterPass(global::UnityEngine.Rendering.Universal.RenderPassEvent evt) {  }
        public override void Configure(global::UnityEngine.Rendering.CommandBuffer cmd, global::UnityEngine.RenderTextureDescriptor cameraTextureDescriptor) {  }
        public void Dispose() {  }
        public override void Execute(global::UnityEngine.Rendering.ScriptableRenderContext context, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public bool Setup(ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) { return default; }
        public bool Setup(global::UnityEngine.Rendering.Universal.UniversalRenderingData renderingData, global::UnityEngine.Rendering.Universal.UniversalCameraData cameraData, global::UnityEngine.Rendering.Universal.UniversalLightData lightData, global::UnityEngine.Rendering.Universal.UniversalShadowData shadowData) { return default; }
    }

}
