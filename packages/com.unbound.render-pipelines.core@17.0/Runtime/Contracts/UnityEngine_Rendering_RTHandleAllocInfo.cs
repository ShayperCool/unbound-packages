using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    public partial struct RTHandleAllocInfo
    {
        private int m_Slices;
        private GraphicsFormat m_Format;
        private FilterMode m_FilterMode;
        private TextureWrapMode m_WrapModeU;
        private TextureWrapMode m_WrapModeV;
        private TextureWrapMode m_WrapModeW;
        private TextureDimension m_Dimension;
        private bool m_EnableRandomWrite;
        private bool m_UseMipMap;
        private bool m_AutoGenerateMips;
        private int m_AnisoLevel;
        private float m_MipMapBias;
        private MSAASamples m_MsaaSamples;
        private bool m_BindTextureMS;
        private bool m_UseDynamicScale;
        private RenderTextureMemoryless m_Memoryless;
        private VRTextureUsage m_VrUsage;
        private string m_Name;

        public RTHandleAllocInfo(string name = "")
        {
            m_Slices = 1;
            m_Format = GraphicsFormat.R8G8B8A8_SRGB;
            m_FilterMode = FilterMode.Point;
            m_WrapModeU = TextureWrapMode.Repeat;
            m_WrapModeV = TextureWrapMode.Repeat;
            m_WrapModeW = TextureWrapMode.Repeat;
            m_Dimension = TextureDimension.Tex2D;
            m_EnableRandomWrite = false;
            m_UseMipMap = false;
            m_AutoGenerateMips = true;
            m_AnisoLevel = 1;
            m_MipMapBias = 0f;
            m_MsaaSamples = MSAASamples.None;
            m_BindTextureMS = false;
            m_UseDynamicScale = false;
            m_Memoryless = RenderTextureMemoryless.None;
            m_VrUsage = VRTextureUsage.None;
            m_Name = name ?? string.Empty;
        }

        public int slices { get => m_Slices > 0 ? m_Slices : 1; set => m_Slices = value; }
        public GraphicsFormat format { get => m_Format; set => m_Format = value; }
        public FilterMode filterMode { get => m_FilterMode; set => m_FilterMode = value; }
        public TextureWrapMode wrapModeU { get => m_WrapModeU; set => m_WrapModeU = value; }
        public TextureWrapMode wrapModeV { get => m_WrapModeV; set => m_WrapModeV = value; }
        public TextureWrapMode wrapModeW { get => m_WrapModeW; set => m_WrapModeW = value; }
        public TextureDimension dimension { get => m_Dimension != TextureDimension.Unknown ? m_Dimension : TextureDimension.Tex2D; set => m_Dimension = value; }
        public bool enableRandomWrite { get => m_EnableRandomWrite; set => m_EnableRandomWrite = value; }
        public bool useMipMap { get => m_UseMipMap; set => m_UseMipMap = value; }
        public bool autoGenerateMips { get => m_AutoGenerateMips; set => m_AutoGenerateMips = value; }
        public int anisoLevel { get => m_AnisoLevel; set => m_AnisoLevel = value; }
        public float mipMapBias { get => m_MipMapBias; set => m_MipMapBias = value; }
        public MSAASamples msaaSamples { get => m_MsaaSamples != 0 ? m_MsaaSamples : MSAASamples.None; set => m_MsaaSamples = value; }
        public bool bindTextureMS { get => m_BindTextureMS; set => m_BindTextureMS = value; }
        public bool useDynamicScale { get => m_UseDynamicScale; set => m_UseDynamicScale = value; }
        public RenderTextureMemoryless memoryless { get => m_Memoryless; set => m_Memoryless = value; }
        public VRTextureUsage vrUsage { get => m_VrUsage; set => m_VrUsage = value; }
        public string name { get => m_Name ?? string.Empty; set => m_Name = value; }
    }
}
