// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct TMP_FontStyleStack
    {
        public byte bold;
        public byte highlight;
        public byte italic;
        public byte lowercase;
        public byte smallcaps;
        public byte strikethrough;
        public byte subscript;
        public byte superscript;
        public byte underline;
        public byte uppercase;
        public byte Add(global::TMPro.FontStyles style) { return default(byte); }
        public void Clear() {  }
        public byte Remove(global::TMPro.FontStyles style) { return default(byte); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
