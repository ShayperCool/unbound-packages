// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct KerningPairKey
    {
        public uint ascii_Left;
        public uint ascii_Right;
        public uint key;
        public KerningPairKey(uint ascii_left, uint ascii_right) { this = default(KerningPairKey); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
