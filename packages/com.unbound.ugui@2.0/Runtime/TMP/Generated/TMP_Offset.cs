// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct TMP_Offset
    {
        public float bottom { get { return default(float); } set { } }
        public float horizontal { get { return default(float); } set { } }
        public float left { get { return default(float); } set { } }
        public float right { get { return default(float); } set { } }
        public float top { get { return default(float); } set { } }
        public float vertical { get { return default(float); } set { } }
        public static global::TMPro.TMP_Offset zero { get { return default(global::TMPro.TMP_Offset); } }
        public TMP_Offset(float horizontal, float vertical) { this = default(TMP_Offset); }
        public TMP_Offset(float left, float right, float top, float bottom) { this = default(TMP_Offset); }
        public override bool Equals(object obj) { return default(bool); }
        public bool Equals(global::TMPro.TMP_Offset other) { return default(bool); }
        public override int GetHashCode() { return default(int); }
        public static bool operator ==(global::TMPro.TMP_Offset lhs, global::TMPro.TMP_Offset rhs) { return default(bool); }
        public static bool operator !=(global::TMPro.TMP_Offset lhs, global::TMPro.TMP_Offset rhs) { return default(bool); }
        public static global::TMPro.TMP_Offset operator *(global::TMPro.TMP_Offset a, float b) { return default(global::TMPro.TMP_Offset); }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
