// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.RenderGraphModule
{
    public partial interface IRasterRenderGraphBuilder : global::UnityEngine.Rendering.RenderGraphModule.IBaseRenderGraphBuilder
    {
        void SetInputAttachment(global::UnityEngine.Rendering.RenderGraphModule.TextureHandle tex, int index, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(1)) {  }
        void SetInputAttachment(global::UnityEngine.Rendering.RenderGraphModule.TextureHandle tex, int index, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags, int mipLevel, int depthSlice);
        global::UnityEngine.Rendering.RenderGraphModule.TextureHandle SetRandomAccessAttachment(global::UnityEngine.Rendering.RenderGraphModule.TextureHandle tex, int index, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(3));
        void SetRenderAttachmentDepth(global::UnityEngine.Rendering.RenderGraphModule.TextureHandle tex, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(2)) {  }
        void SetRenderAttachmentDepth(global::UnityEngine.Rendering.RenderGraphModule.TextureHandle tex, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags, int mipLevel, int depthSlice);
        void SetRenderAttachment(global::UnityEngine.Rendering.RenderGraphModule.TextureHandle tex, int index, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(2)) {  }
        void SetRenderAttachment(global::UnityEngine.Rendering.RenderGraphModule.TextureHandle tex, int index, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags, int mipLevel, int depthSlice);
        void SetRenderFunc<PassData>(global::UnityEngine.Rendering.RenderGraphModule.BaseRenderFunc<PassData, global::UnityEngine.Rendering.RenderGraphModule.RasterGraphContext> renderFunc) where PassData : class, new();
        global::UnityEngine.Rendering.RenderGraphModule.BufferHandle UseBufferRandomAccess(global::UnityEngine.Rendering.RenderGraphModule.BufferHandle tex, int index, bool preserveCounterValue, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(1));
        global::UnityEngine.Rendering.RenderGraphModule.BufferHandle UseBufferRandomAccess(global::UnityEngine.Rendering.RenderGraphModule.BufferHandle tex, int index, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(1));
    }
}
