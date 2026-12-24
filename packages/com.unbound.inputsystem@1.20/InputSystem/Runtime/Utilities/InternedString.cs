// Clean-room Unbound Input System implementation.
using System;
using System.Globalization;

namespace UnityEngine.InputSystem.Utilities
{
    public unsafe partial struct InternedString : IComparable<InternedString>, IEquatable<InternedString>
    {
        private readonly string m_StringOriginalCase;
        private readonly string m_StringLowerCase;

        public int length => m_StringLowerCase?.Length ?? 0;

        public InternedString(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                m_StringOriginalCase = null;
                m_StringLowerCase = null;
            }
            else
            {
                m_StringOriginalCase = string.Intern(text);
                m_StringLowerCase = string.Intern(text.ToLowerInvariant());
            }
        }

        public bool IsEmpty() => m_StringLowerCase == null;

        public string ToLower() => m_StringLowerCase ?? string.Empty;

        public override string ToString() => m_StringOriginalCase ?? string.Empty;

        public bool Equals(InternedString other)
        {
            return ReferenceEquals(m_StringLowerCase, other.m_StringLowerCase)
                || string.Equals(m_StringLowerCase, other.m_StringLowerCase, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            if (obj is InternedString other)
                return Equals(other);
            if (obj is string s)
            {
                if (m_StringLowerCase == null)
                    return string.IsNullOrEmpty(s);
                return string.Equals(m_StringLowerCase, s, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        public int CompareTo(InternedString other)
        {
            return string.Compare(m_StringLowerCase, other.m_StringLowerCase, StringComparison.Ordinal);
        }

        public override int GetHashCode() => m_StringLowerCase?.GetHashCode() ?? 0;

        public static bool operator ==(InternedString a, InternedString b) => a.Equals(b);
        public static bool operator !=(InternedString a, InternedString b) => !a.Equals(b);

        public static bool operator ==(InternedString a, string b)
        {
            if (a.m_StringLowerCase == null)
                return string.IsNullOrEmpty(b);
            return string.Equals(a.m_StringLowerCase, b, StringComparison.OrdinalIgnoreCase);
        }

        public static bool operator !=(InternedString a, string b) => !(a == b);
        public static bool operator ==(string a, InternedString b) => b == a;
        public static bool operator !=(string a, InternedString b) => !(b == a);

        public static bool operator <(InternedString left, InternedString right) => left.CompareTo(right) < 0;
        public static bool operator >(InternedString left, InternedString right) => left.CompareTo(right) > 0;

        public static implicit operator string(InternedString str) => str.ToString();
    }
}
