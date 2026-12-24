// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal.Internal
{
    public partial class DepthOnlyPass : global::UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        public DepthOnlyPass(global::UnityEngine.Rendering.Universal.RenderPassEvent evt, global::UnityEngine.Rendering.RenderQueueRange renderQueueRange, global::UnityEngine.LayerMask layerMask) {  }
        public override void Execute(global::UnityEngine.Rendering.ScriptableRenderContext context, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public override void OnCameraSetup(global::UnityEngine.Rendering.CommandBuffer cmd, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public void Setup(global::UnityEngine.RenderTextureDescriptor baseDescriptor, global::UnityEngine.Rendering.RTHandle depthAttachmentHandle) {  }
    }

}
