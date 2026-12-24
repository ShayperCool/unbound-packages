// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct TMP_GlyphValueRecord
    {
        [global::UnityEngine.SerializeField]
        internal float m_XPlacement;
        [global::UnityEngine.SerializeField]
        internal float m_YPlacement;
        [global::UnityEngine.SerializeField]
        internal float m_XAdvance;
        [global::UnityEngine.SerializeField]
        internal float m_YAdvance;
        public float xAdvance { get { return default(float); } set { } }
        public float xPlacement { get { return default(float); } set { } }
        public float yAdvance { get { return default(float); } set { } }
        public float yPlacement { get { return default(float); } set { } }
        public TMP_GlyphValueRecord(float xPlacement, float yPlacement, float xAdvance, float yAdvance) { this = default(TMP_GlyphValueRecord); }
        public static global::TMPro.TMP_GlyphValueRecord operator +(global::TMPro.TMP_GlyphValueRecord a, global::TMPro.TMP_GlyphValueRecord b) { return default(global::TMPro.TMP_GlyphValueRecord); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
