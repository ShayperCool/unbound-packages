// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct GlyphValueRecord_Legacy
    {
        public float xAdvance;
        public float xPlacement;
        public float yAdvance;
        public float yPlacement;
        public static global::TMPro.GlyphValueRecord_Legacy operator +(global::TMPro.GlyphValueRecord_Legacy a, global::TMPro.GlyphValueRecord_Legacy b)
        {
            return new global::TMPro.GlyphValueRecord_Legacy
            {
                xPlacement = a.xPlacement + b.xPlacement,
                yPlacement = a.yPlacement + b.yPlacement,
                xAdvance = a.xAdvance + b.xAdvance,
                yAdvance = a.yAdvance + b.yAdvance
            };
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
