// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial class KerningTable
    {
        public global::System.Collections.Generic.List<global::TMPro.KerningPair> kerningPairs;
        public KerningTable() { }
        public int AddGlyphPairAdjustmentRecord(uint first, global::TMPro.GlyphValueRecord_Legacy firstAdjustments, uint second, global::TMPro.GlyphValueRecord_Legacy secondAdjustments) { return default(int); }
        public void AddKerningPair() {  }
        public int AddKerningPair(uint first, uint second, float offset) { return default(int); }
        public void RemoveKerningPair(int index) {  }
        public void RemoveKerningPair(int left, int right) {  }
        public void SortKerningPairs() {  }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
