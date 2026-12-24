// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct MarkToMarkAdjustmentRecord
    {
        [global::UnityEngine.SerializeField]
        private uint m_BaseMarkGlyphID;
        [global::UnityEngine.SerializeField]
        private global::TMPro.GlyphAnchorPoint m_BaseMarkGlyphAnchorPoint;
        [global::UnityEngine.SerializeField]
        private uint m_CombiningMarkGlyphID;
        [global::UnityEngine.SerializeField]
        private global::TMPro.MarkPositionAdjustment m_CombiningMarkPositionAdjustment;
        public global::TMPro.GlyphAnchorPoint baseMarkGlyphAnchorPoint { get => m_BaseMarkGlyphAnchorPoint; set => m_BaseMarkGlyphAnchorPoint = value; }
        public uint baseMarkGlyphID { get => m_BaseMarkGlyphID; set => m_BaseMarkGlyphID = value; }
        public uint combiningMarkGlyphID { get => m_CombiningMarkGlyphID; set => m_CombiningMarkGlyphID = value; }
        public global::TMPro.MarkPositionAdjustment combiningMarkPositionAdjustment { get => m_CombiningMarkPositionAdjustment; set => m_CombiningMarkPositionAdjustment = value; }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
