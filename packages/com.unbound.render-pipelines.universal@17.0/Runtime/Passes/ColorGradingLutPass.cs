// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal.Internal
{
    public partial class ColorGradingLutPass : global::UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        public ColorGradingLutPass(global::UnityEngine.Rendering.Universal.RenderPassEvent evt, global::UnityEngine.Rendering.Universal.PostProcessData data) {  }
        public void Cleanup() {  }
        public void ConfigureDescriptor(in global::UnityEngine.Rendering.Universal.PostProcessingData postProcessingData, out global::UnityEngine.RenderTextureDescriptor descriptor, out global::UnityEngine.FilterMode filterMode) { descriptor = default; filterMode = default; }
        public void ConfigureDescriptor(in global::UnityEngine.Rendering.Universal.UniversalPostProcessingData postProcessingData, out global::UnityEngine.RenderTextureDescriptor descriptor, out global::UnityEngine.FilterMode filterMode) { descriptor = default; filterMode = default; }
        public override void Execute(global::UnityEngine.Rendering.ScriptableRenderContext context, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public void Setup(in global::UnityEngine.Rendering.RTHandle internalLut) {  }
    }

}
