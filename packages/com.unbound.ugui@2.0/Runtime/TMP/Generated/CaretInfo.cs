// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct CaretInfo
    {
        public int index;
        public global::TMPro.CaretPosition position;

        public CaretInfo(int index, global::TMPro.CaretPosition position)
        {
            this.index = index;
            this.position = position;
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
