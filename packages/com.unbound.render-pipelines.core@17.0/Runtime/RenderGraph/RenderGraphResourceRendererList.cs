// Clean-room RendererListHandle implicit conversions to int and UnityEngine.Rendering.RendererList.
namespace UnityEngine.Rendering.RenderGraphModule
{
    public partial struct RendererListHandle
    {
        public static implicit operator int(RendererListHandle handle) => handle.m_Index;
        public static implicit operator global::UnityEngine.Rendering.RendererList(RendererListHandle rendererList)
            => rendererList.m_Graph != null ? rendererList.m_Graph.GetRendererListInternal(rendererList.m_Index) : default;
    }
}
