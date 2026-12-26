// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct Mesh_Extents
    {
        public global::UnityEngine.Vector2 max;
        public global::UnityEngine.Vector2 min;

        public Mesh_Extents(global::UnityEngine.Vector2 min, global::UnityEngine.Vector2 max)
        {
            this.min = min;
            this.max = max;
        }

        public override string ToString()
        {
            var inv = global::System.Globalization.CultureInfo.InvariantCulture;
            return "Min (" + min.x.ToString("f2", inv) + ", " + min.y.ToString("f2", inv) + ")   Max (" + max.x.ToString("f2", inv) + ", " + max.y.ToString("f2", inv) + ")";
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
