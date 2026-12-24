// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct MarkToBaseAdjustmentRecord
    {
        [global::UnityEngine.SerializeField]
        private uint m_BaseGlyphID;
        [global::UnityEngine.SerializeField]
        private global::TMPro.GlyphAnchorPoint m_BaseGlyphAnchorPoint;
        [global::UnityEngine.SerializeField]
        private uint m_MarkGlyphID;
        [global::UnityEngine.SerializeField]
        private global::TMPro.MarkPositionAdjustment m_MarkPositionAdjustment;
        public global::TMPro.GlyphAnchorPoint baseGlyphAnchorPoint { get => m_BaseGlyphAnchorPoint; set => m_BaseGlyphAnchorPoint = value; }
        public uint baseGlyphID { get => m_BaseGlyphID; set => m_BaseGlyphID = value; }
        public uint markGlyphID { get => m_MarkGlyphID; set => m_MarkGlyphID = value; }
        public global::TMPro.MarkPositionAdjustment markPositionAdjustment { get => m_MarkPositionAdjustment; set => m_MarkPositionAdjustment = value; }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
