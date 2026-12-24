// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial class TMP_GlyphPairAdjustmentRecord
    {
        [global::UnityEngine.SerializeField]
        internal global::TMPro.TMP_GlyphAdjustmentRecord m_FirstAdjustmentRecord;
        [global::UnityEngine.SerializeField]
        internal global::TMPro.TMP_GlyphAdjustmentRecord m_SecondAdjustmentRecord;
        [global::UnityEngine.SerializeField]
        internal global::TMPro.FontFeatureLookupFlags m_FeatureLookupFlags;
        public global::TMPro.FontFeatureLookupFlags featureLookupFlags { get { return default(global::TMPro.FontFeatureLookupFlags); } set { } }
        public global::TMPro.TMP_GlyphAdjustmentRecord firstAdjustmentRecord { get { return default(global::TMPro.TMP_GlyphAdjustmentRecord); } set { } }
        public global::TMPro.TMP_GlyphAdjustmentRecord secondAdjustmentRecord { get { return default(global::TMPro.TMP_GlyphAdjustmentRecord); } set { } }
        public TMP_GlyphPairAdjustmentRecord(global::TMPro.TMP_GlyphAdjustmentRecord firstAdjustmentRecord, global::TMPro.TMP_GlyphAdjustmentRecord secondAdjustmentRecord) { }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
