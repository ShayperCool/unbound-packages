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
        public uint firstGlyph { get { return default(uint); } set { } }
        public global::TMPro.GlyphValueRecord_Legacy firstGlyphAdjustments { get { return default(global::TMPro.GlyphValueRecord_Legacy); } }
        public bool ignoreSpacingAdjustments { get { return default(bool); } }
        public uint secondGlyph { get { return default(uint); } set { } }
        public global::TMPro.GlyphValueRecord_Legacy secondGlyphAdjustments { get { return default(global::TMPro.GlyphValueRecord_Legacy); } }
        public KerningPair() { }
        public KerningPair(uint left, uint right, float offset) { }
        public KerningPair(uint firstGlyph, global::TMPro.GlyphValueRecord_Legacy firstGlyphAdjustments, uint secondGlyph, global::TMPro.GlyphValueRecord_Legacy secondGlyphAdjustments) { }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
