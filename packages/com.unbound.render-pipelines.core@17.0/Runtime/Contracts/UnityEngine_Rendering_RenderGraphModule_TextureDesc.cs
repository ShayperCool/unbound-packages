// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.RenderGraphModule
{
    public partial struct TextureDesc
    {
        public int anisoLevel;
        public bool autoGenerateMips;
        public bool bindTextureMS;
        public bool clearBuffer;
        public global::UnityEngine.Color clearColor;
        public global::UnityEngine.Rendering.TextureDimension dimension;
        public bool disableFallBackToImportedTexture;
        public bool discardBuffer;
        public bool enableRandomWrite;
        public bool fallBackToBlackTexture;
        public global::UnityEngine.Rendering.RenderGraphModule.FastMemoryDesc fastMemoryDesc;
        public global::UnityEngine.FilterMode filterMode;
        public global::UnityEngine.Experimental.Rendering.GraphicsFormat format;
        public global::UnityEngine.Rendering.ScaleFunc func;
        public int height;
        public bool isShadowMap;
        public global::UnityEngine.RenderTextureMemoryless memoryless;
        public float mipMapBias;
        public global::UnityEngine.Rendering.MSAASamples msaaSamples;
        public string name;
        public global::UnityEngine.Vector2 scale;
        public global::UnityEngine.Rendering.RenderGraphModule.TextureSizeMode sizeMode;
        public int slices;
        public bool useDynamicScale;
        public bool useDynamicScaleExplicit;
        public bool useMipMap;
        public global::UnityEngine.VRTextureUsage vrUsage;
        public int width;
        public global::UnityEngine.TextureWrapMode wrapMode;
    }
}
