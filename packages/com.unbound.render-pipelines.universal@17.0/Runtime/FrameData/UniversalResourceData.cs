using UnityEngine.Rendering.RenderGraphModule;

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalResourceData : UniversalResourceDataBase
    {
        internal TextureHandle m_ActiveColorTexture;
        internal TextureHandle m_ActiveDepthTexture;
        internal TextureHandle m_BackBufferColor;
        internal TextureHandle m_BackBufferDepth;
        internal bool m_IsActiveTargetBackBuffer = true;

        public TextureHandle activeColorTexture => m_ActiveColorTexture.IsValid() ? m_ActiveColorTexture : cameraColor;
        public TextureHandle activeDepthTexture => m_ActiveDepthTexture.IsValid() ? m_ActiveDepthTexture : cameraDepth;
        public TextureHandle additionalShadowsTexture { get; set; }
        public TextureHandle afterPostProcessColor => activeColorTexture;
        public TextureHandle backBufferColor => m_BackBufferColor;
        public TextureHandle backBufferDepth => m_BackBufferDepth;
        public TextureHandle cameraColor { get; set; }
        public TextureHandle cameraDepth { get; set; }
        public TextureHandle cameraDepthTexture => activeDepthTexture;
        public TextureHandle cameraNormalsTexture => TextureHandle.nullHandle;
        public TextureHandle cameraOpaqueTexture => activeColorTexture;
        public TextureHandle[] dBuffer { get; set; }
        public TextureHandle dBufferDepth { get; set; }
        public TextureHandle[] gBuffer { get; set; }
        public TextureHandle internalColorLut { get; set; }
        public bool isActiveTargetBackBuffer => m_IsActiveTargetBackBuffer;
        public TextureHandle mainShadowsTexture { get; set; }
        public TextureHandle motionVectorColor { get; set; }
        public TextureHandle motionVectorDepth { get; set; }
        public TextureHandle overlayUITexture => TextureHandle.nullHandle;
        public TextureHandle renderingLayersTexture => TextureHandle.nullHandle;
        public TextureHandle ssaoTexture { get; set; }

        public UniversalResourceData() { }

        public override void Reset()
        {
            m_ActiveColorTexture = TextureHandle.nullHandle;
            m_ActiveDepthTexture = TextureHandle.nullHandle;
            m_BackBufferColor = TextureHandle.nullHandle;
            m_BackBufferDepth = TextureHandle.nullHandle;
            m_IsActiveTargetBackBuffer = true;
            cameraColor = TextureHandle.nullHandle;
            cameraDepth = TextureHandle.nullHandle;
            mainShadowsTexture = TextureHandle.nullHandle;
            additionalShadowsTexture = TextureHandle.nullHandle;
            internalColorLut = TextureHandle.nullHandle;
            ssaoTexture = TextureHandle.nullHandle;
            motionVectorColor = TextureHandle.nullHandle;
            motionVectorDepth = TextureHandle.nullHandle;
            dBufferDepth = TextureHandle.nullHandle;
        }
    }
}
