// Clean-room RenderGraphDefaultResources with lazy 1x1 fallback textures imported per frame (0 B steady-state).
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering.RenderGraphModule
{
    public partial class RenderGraphDefaultResources
    {
        private RTHandle m_BlackTexture2D;
        private RTHandle m_WhiteTexture2D;
        private RTHandle m_ClearTexture2D;
        private RTHandle m_MagentaTexture2D;
        private RTHandle m_DefaultShadowTexture;
        private RTHandle m_BlackTexture3D;

        private TextureHandle m_BlackHandle;
        private TextureHandle m_WhiteHandle;
        private TextureHandle m_ClearHandle;
        private TextureHandle m_MagentaHandle;
        private TextureHandle m_ShadowHandle;
        private TextureHandle m_Black3DHandle;

        internal RenderGraphDefaultResources() { }

        private static Texture2D CreateSolid2D(Color c, string name)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = name, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixel(0, 0, c);
            tex.Apply(false, false);
            return tex;
        }

        private void EnsureAllocated()
        {
            if (m_BlackTexture2D == null)
                m_BlackTexture2D = RTHandles.Alloc(Texture2D.blackTexture);
            if (m_WhiteTexture2D == null)
                m_WhiteTexture2D = RTHandles.Alloc(Texture2D.whiteTexture);
            if (m_ClearTexture2D == null)
                m_ClearTexture2D = RTHandles.Alloc(CreateSolid2D(Color.clear, "RG_DefaultClear"));
            if (m_MagentaTexture2D == null)
                m_MagentaTexture2D = RTHandles.Alloc(CreateSolid2D(Color.magenta, "RG_DefaultMagenta"));
            if (m_DefaultShadowTexture == null)
            {
                var rt = new RenderTexture(1, 1, GraphicsFormat.None, GraphicsFormat.D16_UNorm)
                {
                    name = "RG_DefaultShadow",
                    hideFlags = HideFlags.HideAndDontSave,
                };
                rt.Create();
                m_DefaultShadowTexture = RTHandles.Alloc(rt, transferOwnership: true);
            }
            if (m_BlackTexture3D == null)
                m_BlackTexture3D = RTHandles.Alloc(CoreUtils.blackVolumeTexture);
        }

        internal void InitializeForExecution(RenderGraph graph)
        {
            EnsureAllocated();
            m_BlackHandle = graph.ImportTexture(m_BlackTexture2D);
            m_WhiteHandle = graph.ImportTexture(m_WhiteTexture2D);
            m_ClearHandle = graph.ImportTexture(m_ClearTexture2D);
            m_MagentaHandle = graph.ImportTexture(m_MagentaTexture2D);
            m_ShadowHandle = graph.ImportTexture(m_DefaultShadowTexture);
            m_Black3DHandle = graph.ImportTexture(m_BlackTexture3D);
        }

        internal void Cleanup()
        {
            m_BlackTexture2D?.Release(); m_BlackTexture2D = null;
            m_WhiteTexture2D?.Release(); m_WhiteTexture2D = null;
            if (m_ClearTexture2D != null) { var t = m_ClearTexture2D.externalTexture; m_ClearTexture2D.Release(); CoreUtils.Destroy(t); m_ClearTexture2D = null; }
            if (m_MagentaTexture2D != null) { var t = m_MagentaTexture2D.externalTexture; m_MagentaTexture2D.Release(); CoreUtils.Destroy(t); m_MagentaTexture2D = null; }
            m_DefaultShadowTexture?.Release(); m_DefaultShadowTexture = null;
            m_BlackTexture3D?.Release(); m_BlackTexture3D = null;
        }

        public TextureHandle blackTexture => m_BlackHandle;
        public TextureHandle blackTexture3DXR => m_Black3DHandle;
        public TextureHandle blackTextureArrayXR => m_BlackHandle;
        public TextureHandle blackTextureXR => m_BlackHandle;
        public TextureHandle blackUIntTextureXR => m_BlackHandle;
        public TextureHandle clearTextureXR => m_ClearHandle;
        public TextureHandle defaultShadowTexture => m_ShadowHandle;
        public TextureHandle magentaTextureXR => m_MagentaHandle;
        public TextureHandle whiteTexture => m_WhiteHandle;
        public TextureHandle whiteTextureXR => m_WhiteHandle;
    }
}
