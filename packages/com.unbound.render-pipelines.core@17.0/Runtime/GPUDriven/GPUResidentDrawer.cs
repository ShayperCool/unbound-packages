// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial class GPUResidentDrawer
    {
        public static void InstanceOcclusionTest(global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, in global::UnityEngine.Rendering.OcclusionCullingSettings settings, global::System.ReadOnlySpan<global::UnityEngine.Rendering.SubviewOcclusionTest> subviewOcclusionTests) {  }
        public static void RenderDebugOccluderOverlay(global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, global::UnityEngine.Rendering.DebugDisplayGPUResidentDrawer debugSettings, global::UnityEngine.Vector2 screenPos, float maxHeight, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle colorBuffer) {  }
        public static void RenderDebugOcclusionTestOverlay(global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, global::UnityEngine.Rendering.DebugDisplayGPUResidentDrawer debugSettings, int viewInstanceID, global::UnityEngine.Rendering.RenderGraphModule.TextureHandle colorBuffer) {  }
        public static void UpdateInstanceOccluders(global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, in global::UnityEngine.Rendering.OccluderParameters occluderParameters, global::System.ReadOnlySpan<global::UnityEngine.Rendering.OccluderSubviewUpdate> occluderSubviewUpdates) {  }
    }
}
