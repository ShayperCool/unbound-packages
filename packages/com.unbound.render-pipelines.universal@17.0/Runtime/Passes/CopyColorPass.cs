// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal.Internal
{
    public partial class CopyColorPass : global::UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        public CopyColorPass(global::UnityEngine.Rendering.Universal.RenderPassEvent evt, global::UnityEngine.Material samplingMaterial, global::UnityEngine.Material copyColorMaterial = null, string customPassName = null) {  }
        public static void ConfigureDescriptor(global::UnityEngine.Rendering.Universal.Downsampling downsamplingMethod, ref global::UnityEngine.RenderTextureDescriptor descriptor, out global::UnityEngine.FilterMode filterMode) { filterMode = default; }
        public override void Execute(global::UnityEngine.Rendering.ScriptableRenderContext context, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public override void OnCameraSetup(global::UnityEngine.Rendering.CommandBuffer cmd, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public void Setup(global::UnityEngine.Rendering.RTHandle source, global::UnityEngine.Rendering.RTHandle destination, global::UnityEngine.Rendering.Universal.Downsampling downsampling) {  }
        public void Setup(global::UnityEngine.Rendering.RenderTargetIdentifier source, global::UnityEngine.Rendering.Universal.RenderTargetHandle destination, global::UnityEngine.Rendering.Universal.Downsampling downsampling) {  }
    }

}
