// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public enum TMP_VertexDataUpdateFlags
    {
        None = 0,
        Vertices = 1,
        Uv0 = 2,
        Uv2 = 4,
        Uv4 = 8,
        Colors32 = 16,
        All = 255,
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
