// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.RenderGraphModule.Util
{
    public static partial class RenderGraphUtils
    {
        public enum BlitFilterMode
        {
            ClampNearest = 0,
            ClampBilinear = 1,
        }
        public partial struct BlitMaterialParameters
        {
            public global::UnityEngine.Rendering.RenderGraphModule.TextureHandle destination;
            public int destinationMip;
            public int destinationSlice;
            public global::UnityEngine.Rendering.RenderGraphModule.Util.RenderGraphUtils.FullScreenGeometryType geometry;
            public global::UnityEngine.Material material;
            public int numMips;
            public int numSlices;
            public global::UnityEngine.Vector2 offset;
            public global::UnityEngine.MaterialPropertyBlock propertyBlock;
            public global::UnityEngine.Vector2 scale;
            public int scaleBiasPropertyID;
            public int shaderPass;
            public global::UnityEngine.Rendering.RenderGraphModule.TextureHandle source;
            public int sourceMip;
            public int sourceMipPropertyID;
            public int sourceSlice;
            public int sourceSlicePropertyID;
            public int sourceTexturePropertyID;
        }
        public enum FullScreenGeometryType
        {
            Mesh = 0,
            ProceduralTriangle = 1,
            ProceduralQuad = 2,
        }
    }
}
