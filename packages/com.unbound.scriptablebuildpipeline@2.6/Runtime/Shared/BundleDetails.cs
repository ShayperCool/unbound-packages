using System;

namespace UnityEngine.Build.Pipeline
{
    [Serializable]
    public struct BundleDetails : IEquatable<BundleDetails>
    {
        [SerializeField]
        private string m_FileName;

        [SerializeField]
        private uint m_Crc;

        [SerializeField]
        private string m_Hash;

        [SerializeField]
        private string[] m_Dependencies;

        public string FileName
        {
            get => m_FileName;
            set => m_FileName = value;
        }

        public uint Crc
        {
            get => m_Crc;
            set => m_Crc = value;
        }

        public Hash128 Hash
        {
            get => string.IsNullOrEmpty(m_Hash) ? default : Hash128.Parse(m_Hash);
            set => m_Hash = value.ToString();
        }

        public string[] Dependencies
        {
            get => m_Dependencies;
            set => m_Dependencies = value;
        }

        public override bool Equals(object obj)
        {
            return obj is BundleDetails other && Equals(other);
        }

        public bool Equals(BundleDetails other)
        {
            return m_Crc == other.m_Crc
                && ReferenceEquals(m_Dependencies, other.m_Dependencies)
                && string.Equals(m_FileName, other.m_FileName, StringComparison.Ordinal)
                && HashStringsEqual(m_Hash, other.m_Hash);
        }

        private static bool HashStringsEqual(string a, string b)
        {
            if (string.Equals(a, b, StringComparison.Ordinal))
                return true;
            Hash128 ha = string.IsNullOrEmpty(a) ? default : Hash128.Parse(a);
            Hash128 hb = string.IsNullOrEmpty(b) ? default : Hash128.Parse(b);
            return ha == hb;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hashCode = m_FileName != null ? m_FileName.GetHashCode() : 0;
                hashCode = (hashCode * 397) ^ (int)m_Crc;
                hashCode = (hashCode * 397) ^ Hash.GetHashCode();
                hashCode = (hashCode * 397) ^ (m_Dependencies != null ? m_Dependencies.GetHashCode() : 0);
                return hashCode;
            }
        }

        public static bool operator ==(BundleDetails a, BundleDetails b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(BundleDetails a, BundleDetails b)
        {
            return !a.Equals(b);
        }
    }
}
