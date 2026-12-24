// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.RenderGraphModule
{
    public partial interface IBaseRenderGraphBuilder : global::System.IDisposable
    {
        void AllowGlobalStateModification(bool value);
        void AllowPassCulling(bool value);
        global::UnityEngine.Rendering.RenderGraphModule.BufferHandle CreateTransientBuffer(in global::UnityEngine.Rendering.RenderGraphModule.BufferDesc desc);
        global::UnityEngine.Rendering.RenderGraphModule.BufferHandle CreateTransientBuffer(in global::UnityEngine.Rendering.RenderGraphModule.BufferHandle computebuffer);
        global::UnityEngine.Rendering.RenderGraphModule.TextureHandle CreateTransientTexture(in global::UnityEngine.Rendering.RenderGraphModule.TextureDesc desc);
        global::UnityEngine.Rendering.RenderGraphModule.TextureHandle CreateTransientTexture(in global::UnityEngine.Rendering.RenderGraphModule.TextureHandle texture);
        void EnableAsyncCompute(bool value);
        void EnableFoveatedRasterization(bool value);
        void SetGlobalTextureAfterPass(in global::UnityEngine.Rendering.RenderGraphModule.TextureHandle input, int propertyId);
        void UseAllGlobalTextures(bool enable);
        global::UnityEngine.Rendering.RenderGraphModule.BufferHandle UseBuffer(in global::UnityEngine.Rendering.RenderGraphModule.BufferHandle input, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(1));
        void UseGlobalTexture(int propertyId, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(1));
        void UseRendererList(in global::UnityEngine.Rendering.RenderGraphModule.RendererListHandle input);
        void UseTexture(in global::UnityEngine.Rendering.RenderGraphModule.TextureHandle input, global::UnityEngine.Rendering.RenderGraphModule.AccessFlags flags = (global::UnityEngine.Rendering.RenderGraphModule.AccessFlags)(1));
    }
}
