// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.RenderGraphModule
{
    public partial struct RenderGraphContext : global::UnityEngine.Rendering.RenderGraphModule.IDerivedRendergraphContext
    {
        internal global::UnityEngine.Rendering.RenderGraphModule.RenderGraphDefaultResources m_DefaultResources;
        internal global::UnityEngine.Rendering.RenderGraphModule.RenderGraphObjectPool m_RenderGraphPool;
        public global::UnityEngine.Rendering.RenderGraphModule.RenderGraphDefaultResources defaultResources => m_DefaultResources;
        public global::UnityEngine.Rendering.RenderGraphModule.RenderGraphObjectPool renderGraphPool => m_RenderGraphPool;
        public void FromInternalContext(global::UnityEngine.Rendering.RenderGraphModule.InternalRenderGraphContext context) {  }
    }
}
