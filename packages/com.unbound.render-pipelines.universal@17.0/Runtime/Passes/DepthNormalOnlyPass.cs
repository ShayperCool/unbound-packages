// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal.Internal
{
    public partial class DepthNormalOnlyPass : global::UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        public DepthNormalOnlyPass(global::UnityEngine.Rendering.Universal.RenderPassEvent evt, global::UnityEngine.Rendering.RenderQueueRange renderQueueRange, global::UnityEngine.LayerMask layerMask) {  }
        public override void Execute(global::UnityEngine.Rendering.ScriptableRenderContext context, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public static global::UnityEngine.Experimental.Rendering.GraphicsFormat GetGraphicsFormat() { return default; }
        public override void OnCameraCleanup(global::UnityEngine.Rendering.CommandBuffer cmd) {  }
        public override void OnCameraSetup(global::UnityEngine.Rendering.CommandBuffer cmd, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public void Setup(global::UnityEngine.Rendering.RTHandle depthHandle, global::UnityEngine.Rendering.RTHandle normalHandle) {  }
        public void Setup(global::UnityEngine.Rendering.RTHandle depthHandle, global::UnityEngine.Rendering.RTHandle normalHandle, global::UnityEngine.Rendering.RTHandle decalLayerHandle) {  }
    }

}
