// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial class TMP_SpriteCharacter : global::TMPro.TMP_TextElement
    {
        [global::UnityEngine.SerializeField]
        private string m_Name;
        public string name { get => m_Name; set => m_Name = value; }
        public TMP_SpriteCharacter()
        {
            m_ElementType = TextElementType.Sprite;
            m_Scale = 1f;
        }
        public TMP_SpriteCharacter(uint unicode, global::TMPro.TMP_SpriteAsset spriteAsset, global::TMPro.TMP_SpriteGlyph glyph)
        {
            m_ElementType = TextElementType.Sprite;
            m_Unicode = unicode;
            m_TextAsset = spriteAsset;
            m_Glyph = glyph;
            m_GlyphIndex = glyph != null ? glyph.index : 0u;
            m_Scale = 1f;
        }
        public TMP_SpriteCharacter(uint unicode, global::TMPro.TMP_SpriteGlyph glyph)
        {
            m_ElementType = TextElementType.Sprite;
            m_Unicode = unicode;
            m_Glyph = glyph;
            m_GlyphIndex = glyph != null ? glyph.index : 0u;
            m_Scale = 1f;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
