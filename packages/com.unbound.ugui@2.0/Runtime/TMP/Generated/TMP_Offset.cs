// Clean-room Unbound UGUI implementation (MIT License)
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
namespace TMPro
{
    public partial struct TMP_Offset
    {
        private float m_Left;
        private float m_Right;
        private float m_Top;
        private float m_Bottom;

        private static readonly global::TMPro.TMP_Offset k_ZeroOffset = new global::TMPro.TMP_Offset(0f, 0f, 0f, 0f);

        public float bottom { get => m_Bottom; set => m_Bottom = value; }
        public float horizontal { get => m_Left; set { m_Left = value; m_Right = value; } }
        public float left { get => m_Left; set => m_Left = value; }
        public float right { get => m_Right; set => m_Right = value; }
        public float top { get => m_Top; set => m_Top = value; }
        public float vertical { get => m_Top; set { m_Top = value; m_Bottom = value; } }
        public static global::TMPro.TMP_Offset zero => k_ZeroOffset;

        public TMP_Offset(float horizontal, float vertical)
        {
            m_Left = horizontal;
            m_Right = horizontal;
            m_Top = vertical;
            m_Bottom = vertical;
        }

        public TMP_Offset(float left, float right, float top, float bottom)
        {
            m_Left = left;
            m_Right = right;
            m_Top = top;
            m_Bottom = bottom;
        }

        public override bool Equals(object obj)
        {
            return obj is global::TMPro.TMP_Offset other && Equals(other);
        }

        public bool Equals(global::TMPro.TMP_Offset other)
        {
            return m_Left.Equals(other.m_Left)
                && m_Right.Equals(other.m_Right)
                && m_Top.Equals(other.m_Top)
                && m_Bottom.Equals(other.m_Bottom);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = m_Left.GetHashCode();
                hash = (hash * 397) ^ m_Right.GetHashCode();
                hash = (hash * 397) ^ m_Top.GetHashCode();
                hash = (hash * 397) ^ m_Bottom.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(global::TMPro.TMP_Offset lhs, global::TMPro.TMP_Offset rhs)
        {
            return lhs.m_Left == rhs.m_Left
                && lhs.m_Right == rhs.m_Right
                && lhs.m_Top == rhs.m_Top
                && lhs.m_Bottom == rhs.m_Bottom;
        }

        public static bool operator !=(global::TMPro.TMP_Offset lhs, global::TMPro.TMP_Offset rhs)
        {
            return !(lhs == rhs);
        }

        public static global::TMPro.TMP_Offset operator *(global::TMPro.TMP_Offset a, float b)
        {
            return new global::TMPro.TMP_Offset(a.m_Left * b, a.m_Right * b, a.m_Top * b, a.m_Bottom * b);
        }
    }
}
#pragma warning restore 0108, 0109, 0114, 0169, 0414, 0649, 0618, 0628
