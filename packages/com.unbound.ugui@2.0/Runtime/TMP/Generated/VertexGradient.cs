// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    [global::System.Serializable]
    public partial struct VertexGradient
    {
        public global::UnityEngine.Color bottomLeft;
        public global::UnityEngine.Color bottomRight;
        public global::UnityEngine.Color topLeft;
        public global::UnityEngine.Color topRight;
        public VertexGradient(global::UnityEngine.Color color) { this = default(VertexGradient); }
        public VertexGradient(global::UnityEngine.Color color0, global::UnityEngine.Color color1, global::UnityEngine.Color color2, global::UnityEngine.Color color3) { this = default(VertexGradient); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
