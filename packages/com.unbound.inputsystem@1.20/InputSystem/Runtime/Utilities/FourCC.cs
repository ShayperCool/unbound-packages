// Clean-room Unbound Input System implementation.
using System;

namespace UnityEngine.InputSystem.Utilities
{
    [Serializable]
    public unsafe partial struct FourCC : IEquatable<FourCC>
    {
        private int m_Code;

        public FourCC(int code)
        {
            m_Code = code;
        }

        public FourCC(char a, char b = ' ', char c = ' ', char d = ' ')
        {
            m_Code = ((a & 0xFF) << 24) | ((b & 0xFF) << 16) | ((c & 0xFF) << 8) | (d & 0xFF);
        }

        public FourCC(string str)
        {
            if (string.IsNullOrEmpty(str))
                throw new ArgumentException("FourCC string cannot be null or empty.", nameof(str));
            if (str.Length > 4)
                throw new ArgumentException($"FourCC string '{str}' cannot exceed 4 characters.", nameof(str));
            char a = str[0];
            char b = str.Length > 1 ? str[1] : ' ';
            char c = str.Length > 2 ? str[2] : ' ';
            char d = str.Length > 3 ? str[3] : ' ';
            m_Code = ((a & 0xFF) << 24) | ((b & 0xFF) << 16) | ((c & 0xFF) << 8) | (d & 0xFF);
        }

        public static implicit operator int(FourCC fourCC) => fourCC.m_Code;
        public static implicit operator FourCC(int i) => new FourCC(i);

        public static int ToInt32(FourCC fourCC) => fourCC.m_Code;
        public static FourCC FromInt32(int i) => new FourCC(i);

        public bool Equals(FourCC other) => m_Code == other.m_Code;
        public override bool Equals(object obj) => obj is FourCC other && m_Code == other.m_Code;
        public override int GetHashCode() => m_Code;

        public static bool operator ==(FourCC left, FourCC right) => left.m_Code == right.m_Code;
        public static bool operator !=(FourCC left, FourCC right) => left.m_Code != right.m_Code;

        public override string ToString()
        {
            return new string(new[]
            {
                (char)((m_Code >> 24) & 0xFF),
                (char)((m_Code >> 16) & 0xFF),
                (char)((m_Code >> 8) & 0xFF),
                (char)(m_Code & 0xFF),
            });
        }
    }
}
