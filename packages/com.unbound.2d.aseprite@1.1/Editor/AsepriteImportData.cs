#if UNITY_EDITOR
using UnityEngine;

namespace UnityEditor.U2D.Aseprite
{
    internal class AsepriteImportData : ScriptableObject
    {
        [SerializeField] private int m_ImportedTextureWidth;
        [SerializeField] private int m_ImportedTextureHeight;
        [SerializeField] private int m_TextureActualHeight;
        [SerializeField] private int m_TextureActualWidth;

        public int importedTextureWidth { get => m_ImportedTextureWidth; set => m_ImportedTextureWidth = value; }
        public int importedTextureHeight { get => m_ImportedTextureHeight; set => m_ImportedTextureHeight = value; }
        public int textureActualWidth { get => m_TextureActualWidth; set => m_TextureActualWidth = value; }
        public int textureActualHeight { get => m_TextureActualHeight; set => m_TextureActualHeight = value; }
    }
}
#endif
