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

        public float xAdvance { get => m_XAdvance; set => m_XAdvance = value; }
        public float xPlacement { get => m_XPlacement; set => m_XPlacement = value; }
        public float yAdvance { get => m_YAdvance; set => m_YAdvance = value; }
        public float yPlacement { get => m_YPlacement; set => m_YPlacement = value; }

        public TMP_GlyphValueRecord(float xPlacement, float yPlacement, float xAdvance, float yAdvance)
        {
            m_XPlacement = xPlacement;
            m_YPlacement = yPlacement;
            m_XAdvance = xAdvance;
            m_YAdvance = yAdvance;
        }

        public static global::TMPro.TMP_GlyphValueRecord operator +(global::TMPro.TMP_GlyphValueRecord a, global::TMPro.TMP_GlyphValueRecord b)
        {
            return new global::TMPro.TMP_GlyphValueRecord(
                a.m_XPlacement + b.m_XPlacement,
                a.m_YPlacement + b.m_YPlacement,
                a.m_XAdvance + b.m_XAdvance,
                a.m_YAdvance + b.m_YAdvance);
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
