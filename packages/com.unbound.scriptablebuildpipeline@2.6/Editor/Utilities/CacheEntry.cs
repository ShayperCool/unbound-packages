using System;
using UnityEngine;

namespace UnityEditor.Build.Pipeline.Utilities
{
    internal interface ICachedData
    {
    }

    [Serializable]
    public struct CacheEntry : IEquatable<CacheEntry>
    {
        public enum EntryType
        {
            Asset = 0,
            File = 1,
            Data = 2,
            ScriptType = 3
        }

        private EntryType m_Type;
        private GUID m_Guid;
        private string m_File;
        private string m_ScriptType;
        private int m_Version;
        private Hash128 m_Hash;

        public readonly EntryType Type => m_Type;
        public readonly GUID Guid => m_Guid;
        public readonly string File => m_File;
        public readonly string ScriptType => m_ScriptType;
        public readonly int Version => m_Version;
        public readonly Hash128 Hash => m_Hash;

        internal CacheEntry(EntryType type, GUID guid, string file, string scriptType, int version, Hash128 hash)
        {
            m_Type = type;
            m_Guid = guid;
            m_File = file;
            m_ScriptType = scriptType;
            m_Version = version;
            m_Hash = hash;
        }

        public bool IsValid()
        {
            return m_Hash.isValid && m_Version != 0;
        }

        public override bool Equals(object obj)
        {
            return obj is CacheEntry other && Equals(other);
        }

        public bool Equals(CacheEntry other)
        {
            return m_Type == other.m_Type
                && m_Version == other.m_Version
                && m_Hash == other.m_Hash
                && m_Guid == other.m_Guid
                && string.Equals(m_File, other.m_File, StringComparison.Ordinal)
                && string.Equals(m_ScriptType, other.m_ScriptType, StringComparison.Ordinal);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hashCode = (int)m_Type;
                hashCode = (hashCode * 397) ^ m_Version;
                hashCode = (hashCode * 397) ^ m_Hash.GetHashCode();
                hashCode = (hashCode * 397) ^ m_Guid.GetHashCode();
                hashCode = (hashCode * 397) ^ (m_File != null ? m_File.GetHashCode() : 0);
                hashCode = (hashCode * 397) ^ (m_ScriptType != null ? m_ScriptType.GetHashCode() : 0);
                return hashCode;
            }
        }

        public override string ToString()
        {
            switch (m_Type)
            {
                case EntryType.Asset:
                    return $"Asset({m_Guid}, v{m_Version}, {m_Hash})";
                case EntryType.File:
                    return $"File({m_File}, v{m_Version}, {m_Hash})";
                case EntryType.ScriptType:
                    return $"ScriptType({m_ScriptType}, v{m_Version}, {m_Hash})";
                default:
                    return $"Data(v{m_Version}, {m_Hash})";
            }
        }

        public static bool operator ==(CacheEntry x, CacheEntry y)
        {
            return x.Equals(y);
        }

        public static bool operator !=(CacheEntry x, CacheEntry y)
        {
            return !x.Equals(y);
        }
    }

    [Serializable]
    public class CachedInfo : ICachedData
    {
        public CacheEntry Asset { get; set; }
        public CacheEntry[] Dependencies { get; set; }
        public object[] Data { get; set; }
    }
}
