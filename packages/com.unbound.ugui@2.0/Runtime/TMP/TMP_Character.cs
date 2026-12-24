// Clean-room Unbound TMP_Character (MIT License)
using System;
using UnityEngine.TextCore;

namespace TMPro
{
    [Serializable]
    public partial class TMP_Character : TMP_TextElement
    {
        public TMP_Character()
        {
            m_ElementType = TextElementType.Character;
            scale = 1.0f;
        }

        public TMP_Character(uint unicode, Glyph glyph)
        {
            m_ElementType = TextElementType.Character;
            this.unicode = unicode;
            this.textAsset = null;
            this.glyph = glyph;
            this.glyphIndex = glyph != null ? glyph.index : 0u;
            this.scale = 1.0f;
        }

        public TMP_Character(uint unicode, TMP_FontAsset fontAsset, Glyph glyph)
        {
            m_ElementType = TextElementType.Character;
            this.unicode = unicode;
            this.textAsset = fontAsset;
            this.glyph = glyph;
            this.glyphIndex = glyph != null ? glyph.index : 0u;
            this.scale = 1.0f;
        }

        internal TMP_Character(uint unicode, uint glyphIndex)
        {
            m_ElementType = TextElementType.Character;
            this.unicode = unicode;
            this.textAsset = null;
            this.glyph = null;
            this.glyphIndex = glyphIndex;
            this.scale = 1.0f;
        }
    }
}
