// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial struct OccluderParameters
    {
        public bool depthIsArray;
        public global::UnityEngine.Vector2Int depthSize;
        public global::UnityEngine.Rendering.RenderGraphModule.TextureHandle depthTexture;
        public int subviewCount;
        public int viewInstanceID;
        public OccluderParameters(int viewInstanceID) : this()
        {
            this.viewInstanceID = viewInstanceID;
            subviewCount = 1;
        }
    }
}
