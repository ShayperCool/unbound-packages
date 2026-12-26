// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct TMP_GlyphAdjustmentRecord
    {
        [global::UnityEngine.SerializeField]
        internal uint m_GlyphIndex;
        [global::UnityEngine.SerializeField]
        internal global::TMPro.TMP_GlyphValueRecord m_GlyphValueRecord;

        public uint glyphIndex { get => m_GlyphIndex; set => m_GlyphIndex = value; }
        public global::TMPro.TMP_GlyphValueRecord glyphValueRecord { get => m_GlyphValueRecord; set => m_GlyphValueRecord = value; }

        public TMP_GlyphAdjustmentRecord(uint glyphIndex, global::TMPro.TMP_GlyphValueRecord glyphValueRecord)
        {
            m_GlyphIndex = glyphIndex;
            m_GlyphValueRecord = glyphValueRecord;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
