// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial struct GPUPrefixSum
    {
        public GPUPrefixSum(global::UnityEngine.Rendering.GPUPrefixSum.SystemResources resources) : this() {  }
        public void DispatchDirect(global::UnityEngine.Rendering.CommandBuffer cmdBuffer, in global::UnityEngine.Rendering.GPUPrefixSum.DirectArgs arguments) {  }
        public void DispatchIndirect(global::UnityEngine.Rendering.CommandBuffer cmdBuffer, in global::UnityEngine.Rendering.GPUPrefixSum.IndirectDirectArgs arguments) {  }
        public partial struct DirectArgs
        {
            public bool exclusive;
            public global::UnityEngine.GraphicsBuffer input;
            public int inputCount;
            public global::UnityEngine.Rendering.GPUPrefixSum.SupportResources supportResources;
        }
        public partial struct IndirectDirectArgs
        {
            public bool exclusive;
            public global::UnityEngine.GraphicsBuffer input;
            public global::UnityEngine.ComputeBuffer inputCountBuffer;
            public int inputCountBufferByteOffset;
            public global::UnityEngine.Rendering.GPUPrefixSum.SupportResources supportResources;
        }
        public partial struct LevelOffsets
        {
            public uint count;
            public uint offset;
            public uint parentOffset;
        }
        public partial struct RenderGraphResources
        {
            public global::UnityEngine.Rendering.RenderGraphModule.BufferHandle output { get => default; }
            public static global::UnityEngine.Rendering.GPUPrefixSum.RenderGraphResources Create(int newMaxElementCount, global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, global::UnityEngine.Rendering.RenderGraphModule.RenderGraphBuilder builder, bool outputIsTemp = false) { return default; }
        }
        public partial struct SupportResources
        {
            public global::UnityEngine.GraphicsBuffer output { get => default; }
            public static global::UnityEngine.Rendering.GPUPrefixSum.SupportResources Create(int maxElementCount) { return default; }
            public void Dispose() {  }
            public static global::UnityEngine.Rendering.GPUPrefixSum.SupportResources Load(global::UnityEngine.Rendering.GPUPrefixSum.RenderGraphResources shaderGraphResources) { return default; }
        }
        public partial struct SystemResources
        {
            public global::UnityEngine.ComputeShader computeAsset;
        }
    }
}
