// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Serialization;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    public partial struct TableReference : IEquatable<TableReference>, ISerializationCallbackReceiver
    {
        public enum Type
        {
            Empty = 0,
            Guid = 1,
            Name = 2,
        }

        private const string k_GuidPrefix = "GUID:";

        [FormerlySerializedAs("m_TableName")]
        [SerializeField]
        private string m_TableCollectionName;

        [NonSerialized]
        private Guid m_TableCollectionNameGuid;

        public Type ReferenceType
        {
            get
            {
                if (m_TableCollectionNameGuid != Guid.Empty)
                    return Type.Guid;
                if (!string.IsNullOrEmpty(m_TableCollectionName))
                    return Type.Name;
                return Type.Empty;
            }
        }

        public string TableCollectionName => ReferenceType == Type.Name ? m_TableCollectionName : null;

        public Guid TableCollectionNameGuid => m_TableCollectionNameGuid;

        internal static bool TryParseGuidString(string value, out Guid guid)
        {
            if (value != null && value.StartsWith(k_GuidPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var span = value.AsSpan(k_GuidPrefix.Length);
                if (span.Length == 32 && Guid.TryParseExact(span, "N", out guid))
                    return true;
                if (span.Length == 36 && Guid.TryParseExact(span, "D", out guid))
                    return true;
            }
            guid = Guid.Empty;
            return false;
        }

        internal static TableReference TableReferenceFromString(string value)
        {
            if (string.IsNullOrEmpty(value))
                return default;
            if (TryParseGuidString(value, out var g))
                return new TableReference { m_TableCollectionNameGuid = g, m_TableCollectionName = null };
            return new TableReference { m_TableCollectionName = value, m_TableCollectionNameGuid = Guid.Empty };
        }

        internal string ToSerializedString()
        {
            if (m_TableCollectionNameGuid != Guid.Empty)
                return k_GuidPrefix + m_TableCollectionNameGuid.ToString("N");
            return m_TableCollectionName ?? string.Empty;
        }

        internal void Validate()
        {
            if (ReferenceType == Type.Empty)
                throw new ArgumentException("TableReference cannot be empty.");
        }

        public void OnBeforeSerialize()
        {
            if (m_TableCollectionNameGuid != Guid.Empty)
                m_TableCollectionName = k_GuidPrefix + m_TableCollectionNameGuid.ToString("N");
        }

        public void OnAfterDeserialize()
        {
            if (TryParseGuidString(m_TableCollectionName, out var g))
            {
                m_TableCollectionNameGuid = g;
            }
            else
            {
                m_TableCollectionNameGuid = Guid.Empty;
            }
        }

        public bool Equals(TableReference other)
        {
            var t1 = ReferenceType;
            var t2 = other.ReferenceType;
            if (t1 != t2)
                return false;
            switch (t1)
            {
                case Type.Empty:
                    return true;
                case Type.Guid:
                    return m_TableCollectionNameGuid == other.m_TableCollectionNameGuid;
                case Type.Name:
                    return string.Equals(m_TableCollectionName, other.m_TableCollectionName, StringComparison.Ordinal);
                default:
                    return false;
            }
        }

        public override bool Equals(object obj) => obj is TableReference other && Equals(other);

        public override int GetHashCode()
        {
            switch (ReferenceType)
            {
                case Type.Guid:
                    return m_TableCollectionNameGuid.GetHashCode();
                case Type.Name:
                    return m_TableCollectionName != null ? StringComparer.Ordinal.GetHashCode(m_TableCollectionName) : 0;
                default:
                    return 0;
            }
        }

        public override string ToString()
        {
            switch (ReferenceType)
            {
                case Type.Guid:
                    return k_GuidPrefix + m_TableCollectionNameGuid.ToString("N");
                case Type.Name:
                    return m_TableCollectionName;
                default:
                    return string.Empty;
            }
        }

        public static implicit operator TableReference(Guid tableCollectionNameGuid)
        {
            return new TableReference
            {
                m_TableCollectionNameGuid = tableCollectionNameGuid,
                m_TableCollectionName = null
            };
        }

        public static implicit operator TableReference(string tableCollectionName)
        {
            return TableReferenceFromString(tableCollectionName);
        }

        public static implicit operator Guid(TableReference tableReference) => tableReference.TableCollectionNameGuid;
        public static implicit operator string(TableReference tableReference) => tableReference.TableCollectionName;
    }
}
