// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct HighlightState
    {
        public global::UnityEngine.Color32 color;
        public global::TMPro.TMP_Offset padding;

        public HighlightState(global::UnityEngine.Color32 color, global::TMPro.TMP_Offset padding)
        {
            this.color = color;
            this.padding = padding;
        }

        public override bool Equals(object obj)
        {
            return obj is global::TMPro.HighlightState other && Equals(other);
        }

        public bool Equals(global::TMPro.HighlightState other)
        {
            return color.r == other.color.r
                && color.g == other.color.g
                && color.b == other.color.b
                && color.a == other.color.a
                && padding.Equals(other.padding);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int colorHash = (color.r << 24) | (color.g << 16) | (color.b << 8) | color.a;
                return (colorHash * 397) ^ padding.GetHashCode();
            }
        }

        public static bool operator ==(global::TMPro.HighlightState lhs, global::TMPro.HighlightState rhs)
        {
            return lhs.color.r == rhs.color.r
                && lhs.color.g == rhs.color.g
                && lhs.color.b == rhs.color.b
                && lhs.color.a == rhs.color.a
                && lhs.padding == rhs.padding;
        }

        public static bool operator !=(global::TMPro.HighlightState lhs, global::TMPro.HighlightState rhs)
        {
            return !(lhs == rhs);
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
