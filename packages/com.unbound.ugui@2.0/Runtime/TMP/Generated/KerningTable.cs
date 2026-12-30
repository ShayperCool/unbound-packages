// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial class KerningTable
    {
        public global::System.Collections.Generic.List<global::TMPro.KerningPair> kerningPairs;
        public KerningTable()
        {
            kerningPairs = new global::System.Collections.Generic.List<global::TMPro.KerningPair>();
        }
        public int AddGlyphPairAdjustmentRecord(uint first, global::TMPro.GlyphValueRecord_Legacy firstAdjustments, uint second, global::TMPro.GlyphValueRecord_Legacy secondAdjustments)
        {
            if (kerningPairs == null) kerningPairs = new global::System.Collections.Generic.List<global::TMPro.KerningPair>();
            for (int i = 0; i < kerningPairs.Count; i++)
            {
                if (kerningPairs[i].firstGlyph == first && kerningPairs[i].secondGlyph == second)
                    return -1;
            }
            kerningPairs.Add(new global::TMPro.KerningPair(first, firstAdjustments, second, secondAdjustments));
            return 0;
        }
        public void AddKerningPair()
        {
            if (kerningPairs == null) kerningPairs = new global::System.Collections.Generic.List<global::TMPro.KerningPair>();
            kerningPairs.Add(new global::TMPro.KerningPair());
        }
        public int AddKerningPair(uint first, uint second, float offset)
        {
            if (kerningPairs == null) kerningPairs = new global::System.Collections.Generic.List<global::TMPro.KerningPair>();
            for (int i = 0; i < kerningPairs.Count; i++)
            {
                if (kerningPairs[i].firstGlyph == first && kerningPairs[i].secondGlyph == second)
                    return -1;
            }
            kerningPairs.Add(new global::TMPro.KerningPair(first, second, offset));
            return 0;
        }
        public void RemoveKerningPair(int index)
        {
            if (kerningPairs != null && index >= 0 && index < kerningPairs.Count)
                kerningPairs.RemoveAt(index);
        }
        public void RemoveKerningPair(int left, int right)
        {
            if (kerningPairs == null) return;
            for (int i = kerningPairs.Count - 1; i >= 0; i--)
            {
                if (kerningPairs[i].firstGlyph == (uint)left && kerningPairs[i].secondGlyph == (uint)right)
                    kerningPairs.RemoveAt(i);
            }
        }
        public void SortKerningPairs()
        {
            if (kerningPairs != null && kerningPairs.Count > 1)
                kerningPairs.Sort((a, b) =>
                {
                    int cmp = a.firstGlyph.CompareTo(b.firstGlyph);
                    return cmp != 0 ? cmp : a.secondGlyph.CompareTo(b.secondGlyph);
                });
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
