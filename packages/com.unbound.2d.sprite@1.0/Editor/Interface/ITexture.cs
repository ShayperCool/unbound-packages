#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Sprites
{
    internal interface ITexture2D
    {
        int width { get; }
        int height { get; }
        TextureFormat format { get; }
        FilterMode filterMode { get; set; }
        string name { get; }
        Color32[] GetPixels32();
    }

    internal class Texture2DWrapper : ITexture2D
    {
        private readonly Texture2D m_Texture;

        public Texture2DWrapper(Texture2D texture)
        {
            m_Texture = texture;
        }

        public Texture2D texture => m_Texture;
        public int width => m_Texture != null ? m_Texture.width : 0;
        public int height => m_Texture != null ? m_Texture.height : 0;
        public TextureFormat format => m_Texture != null ? m_Texture.format : TextureFormat.RGBA32;

        public FilterMode filterMode
        {
            get => m_Texture != null ? m_Texture.filterMode : FilterMode.Point;
            set
            {
                if (m_Texture != null)
                    m_Texture.filterMode = value;
            }
        }

        public string name => m_Texture != null ? m_Texture.name : string.Empty;

        public Color32[] GetPixels32()
        {
            return m_Texture != null ? m_Texture.GetPixels32() : System.Array.Empty<Color32>();
        }

        public static implicit operator Texture2D(Texture2DWrapper wrapper)
        {
            return wrapper != null ? wrapper.m_Texture : null;
        }
    }
}
#endif
