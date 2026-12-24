// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial struct GPUSort
    {
        public GPUSort(global::UnityEngine.Rendering.GPUSort.SystemResources resources) : this() {  }
        public void Dispatch(global::UnityEngine.Rendering.CommandBuffer cmd, global::UnityEngine.Rendering.GPUSort.Args args) {  }
        public partial struct Args
        {
            public uint count;
            public global::UnityEngine.GraphicsBuffer inputKeys;
            public global::UnityEngine.GraphicsBuffer inputValues;
            public uint maxDepth;
            public global::UnityEngine.Rendering.GPUSort.SupportResources resources;
        }
        public partial struct RenderGraphResources
        {
            public global::UnityEngine.Rendering.RenderGraphModule.BufferHandle sortBufferKeys;
            public global::UnityEngine.Rendering.RenderGraphModule.BufferHandle sortBufferValues;
            public static global::UnityEngine.Rendering.GPUSort.RenderGraphResources Create(int count, global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, global::UnityEngine.Rendering.RenderGraphModule.RenderGraphBuilder builder) { return default; }
        }
        public partial struct SupportResources
        {
            public global::UnityEngine.GraphicsBuffer sortBufferKeys;
            public global::UnityEngine.GraphicsBuffer sortBufferValues;
            public void Dispose() {  }
            public static global::UnityEngine.Rendering.GPUSort.SupportResources Load(global::UnityEngine.Rendering.GPUSort.RenderGraphResources renderGraphResources) { return default; }
        }
        public partial struct SystemResources
        {
            public global::UnityEngine.ComputeShader computeAsset;
        }
    }
}
