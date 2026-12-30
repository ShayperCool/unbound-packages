// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial class KerningPair
    {
        [global::UnityEngine.Serialization.FormerlySerializedAs("XadvanceOffset")]
        public float xOffset;
        [global::UnityEngine.Serialization.FormerlySerializedAs("AscII_Left")]
        [global::UnityEngine.SerializeField]
        private uint m_FirstGlyph;
        [global::UnityEngine.SerializeField]
        private global::TMPro.GlyphValueRecord_Legacy m_FirstGlyphAdjustments;
        [global::UnityEngine.Serialization.FormerlySerializedAs("AscII_Right")]
        [global::UnityEngine.SerializeField]
        private uint m_SecondGlyph;
        [global::UnityEngine.SerializeField]
        private global::TMPro.GlyphValueRecord_Legacy m_SecondGlyphAdjustments;
        [global::UnityEngine.SerializeField]
        private bool m_IgnoreSpacingAdjustments;
        public uint firstGlyph { get => m_FirstGlyph; set => m_FirstGlyph = value; }
        public global::TMPro.GlyphValueRecord_Legacy firstGlyphAdjustments => m_FirstGlyphAdjustments;
        public bool ignoreSpacingAdjustments => m_IgnoreSpacingAdjustments;
        public uint secondGlyph { get => m_SecondGlyph; set => m_SecondGlyph = value; }
        public global::TMPro.GlyphValueRecord_Legacy secondGlyphAdjustments => m_SecondGlyphAdjustments;
        public KerningPair() { }
        public KerningPair(uint left, uint right, float offset)
        {
            m_FirstGlyph = left;
            m_SecondGlyph = right;
            xOffset = offset;
            m_FirstGlyphAdjustments.xAdvance = offset;
        }
        public KerningPair(uint firstGlyph, global::TMPro.GlyphValueRecord_Legacy firstGlyphAdjustments, uint secondGlyph, global::TMPro.GlyphValueRecord_Legacy secondGlyphAdjustments)
        {
            m_FirstGlyph = firstGlyph;
            m_FirstGlyphAdjustments = firstGlyphAdjustments;
            m_SecondGlyph = secondGlyph;
            m_SecondGlyphAdjustments = secondGlyphAdjustments;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
