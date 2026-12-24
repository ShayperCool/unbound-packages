// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.SmartFormat.Core.Formatting;

namespace UnityEngine.Localization.Tables
{
    public enum MissingEntryAction
    {
        Nothing = 0,
        AddEntriesToSharedData = 1,
        RemoveEntriesFromTable = 2,
    }

    public partial class TableEntry : IMetadataCollection
    {
        internal TableEntryData Data { get; private set; }
        private LocalizationTable m_Table;

        public LocalizationTable Table => m_Table;
        public long KeyId => Data != null ? Data.m_Id : SharedTableData.EmptyId;
        public string LocalizedValue => Data != null ? Data.m_Localized : null;

        public SharedTableData.SharedTableEntry SharedEntry =>
            m_Table != null && m_Table.SharedData != null && Data != null
                ? m_Table.SharedData.GetEntry(Data.m_Id)
                : null;

        public string Key
        {
            get => SharedEntry?.Key;
            set
            {
                if (m_Table != null && m_Table.SharedData != null && Data != null)
                    m_Table.SharedData.RenameKey(Data.m_Id, value);
            }
        }

        public IList<IMetadata> MetadataEntries
        {
            get
            {
                if (Data == null)
                    Data = new TableEntryData();
                if (Data.m_Metadata == null)
                    Data.m_Metadata = new MetadataCollection();
                return Data.m_Metadata.MetadataEntries;
            }
        }

        public TableEntry()
        {
            Data = new TableEntryData();
        }

        internal virtual void Bind(LocalizationTable table, TableEntryData data)
        {
            m_Table = table;
            Data = data ?? new TableEntryData();
        }

        internal virtual void OnValueModified() { }

        public void AddMetadata(IMetadata md)
        {
            if (Data == null)
                Data = new TableEntryData();
            if (Data.m_Metadata == null)
                Data.m_Metadata = new MetadataCollection();
            Data.m_Metadata.AddMetadata(md);
            OnMetadataChanged();
        }

        public bool RemoveMetadata(IMetadata md)
        {
            bool removed = Data?.m_Metadata != null && Data.m_Metadata.RemoveMetadata(md);
            if (removed)
                OnMetadataChanged();
            return removed;
        }

        public bool Contains(IMetadata md)
        {
            return Data?.m_Metadata != null && Data.m_Metadata.Contains(md);
        }

        public TObject GetMetadata<TObject>() where TObject : IMetadata
        {
            return Data?.m_Metadata != null ? Data.m_Metadata.GetMetadata<TObject>() : default;
        }

        public IList<TObject> GetMetadatas<TObject>() where TObject : IMetadata
        {
            return Data?.m_Metadata != null ? Data.m_Metadata.GetMetadatas<TObject>() : new List<TObject>();
        }

        public void GetMetadatas<TObject>(IList<TObject> foundItems) where TObject : IMetadata
        {
            Data?.m_Metadata?.GetMetadatas(foundItems);
        }

        public void AddSharedMetadata(SharedTableCollectionMetadata md) => m_Table?.SharedData?.Metadata?.AddMetadata(md);
        public void AddSharedMetadata(SharedTableEntryMetadata md) => SharedEntry?.Metadata?.AddMetadata(md);
        public void RemoveSharedMetadata(SharedTableCollectionMetadata md) => m_Table?.SharedData?.Metadata?.RemoveMetadata(md);
        public void RemoveSharedMetadata(SharedTableEntryMetadata md) => SharedEntry?.Metadata?.RemoveMetadata(md);

        public void AddTagMetadata<T>() where T : SharedTableEntryMetadata, new()
        {
            if (!HasTagMetadata<T>())
                AddMetadata(new T());
        }

        public bool HasTagMetadata<T>() where T : SharedTableEntryMetadata
        {
            return GetMetadata<T>() != null || (SharedEntry?.Metadata?.HasMetadata<T>() ?? false);
        }

        public void RemoveTagMetadata<T>() where T : SharedTableEntryMetadata
        {
            var local = GetMetadata<T>();
            if (local != null)
                RemoveMetadata(local);
            var shared = SharedEntry?.Metadata?.GetMetadata<T>();
            if (shared != null)
                SharedEntry.Metadata.RemoveMetadata(shared);
        }

        protected virtual void OnMetadataChanged() { }

        public override string ToString() => $"{Key} = {LocalizedValue}";
    }

    public partial class StringTableEntry : TableEntry
    {
        private bool m_IsSmartCached;
        private FormatCache m_FormatCache;

        public FormatCache FormatCache
        {
            get => m_FormatCache;
            set => m_FormatCache = value;
        }

        public string Value
        {
            get => Data != null ? Data.m_Localized : null;
            set
            {
                if (Data == null)
                    return;
                if (!string.Equals(Data.m_Localized, value, StringComparison.Ordinal))
                {
                    Data.m_Localized = value;
                    m_FormatCache = null;
                }
            }
        }

        public bool IsSmart
        {
            get => m_IsSmartCached;
            set
            {
                if (m_IsSmartCached == value)
                    return;
                if (value)
                    AddTagMetadata<SmartFormatTag>();
                else
                    RemoveTagMetadata<SmartFormatTag>();
                m_IsSmartCached = value;
                m_FormatCache = null;
            }
        }

        internal override void Bind(LocalizationTable table, TableEntryData data)
        {
            base.Bind(table, data);
            RefreshSmartFlag();
        }

        internal override void OnValueModified()
        {
            m_FormatCache = null;
        }

        protected override void OnMetadataChanged()
        {
            RefreshSmartFlag();
        }

        private void RefreshSmartFlag()
        {
            m_IsSmartCached = HasTagMetadata<SmartFormatTag>();
        }

        public string GetLocalizedString()
        {
            if (!m_IsSmartCached)
                return Data?.m_Localized ?? string.Empty;
            return GetLocalizedString((IFormatProvider)null, (IList<object>)null, null);
        }

        public string GetLocalizedString(IList<object> args)
        {
            if (!m_IsSmartCached)
                return Data?.m_Localized ?? string.Empty;
            return GetLocalizedString((IFormatProvider)null, args, null);
        }

        public string GetLocalizedString(params object[] args)
        {
            if (!m_IsSmartCached)
                return Data?.m_Localized ?? string.Empty;
            return GetLocalizedString((IFormatProvider)null, (IList<object>)args, null);
        }

        public string GetLocalizedString(IFormatProvider formatProvider, IList<object> args)
        {
            return GetLocalizedString(formatProvider, args, null);
        }

        public string GetLocalizedString(IFormatProvider formatProvider, IList<object> args, PseudoLocale pseudoLocale)
        {
            string raw = Data?.m_Localized;
            if (string.IsNullOrEmpty(raw))
                return string.Empty;

            var effectivePseudo = pseudoLocale ?? (formatProvider as PseudoLocale);
            string result = raw;
            if (m_IsSmartCached)
            {
                var formatter = LocalizationSettings.Instance?.GetStringDatabase()?.SmartFormatter
                    ?? SmartFormat.Smart.Default;
                result = formatter.FormatWithCache(ref m_FormatCache, raw, formatProvider, args);
            }

            if (effectivePseudo != null)
                result = effectivePseudo.GetPseudoString(result);

            return result;
        }

        public void RemoveFromTable()
        {
            if (Table is StringTable st)
                st.RemoveEntry(KeyId);
        }
    }

    public partial class AssetTableEntry : TableEntry
    {
        internal Object AssetOverride { get; private set; }

        public string Address
        {
            get => Data != null ? Data.m_Localized : null;
            set
            {
                if (Data != null)
                    Data.m_Localized = value;
            }
        }

        public string Guid
        {
            get
            {
                string addr = Address;
                if (string.IsNullOrEmpty(addr))
                    return string.Empty;
                int bracket = addr.IndexOf('[');
                return bracket >= 0 ? addr.Substring(0, bracket) : addr;
            }
            set
            {
                if (Data == null)
                    return;
                string sub = SubAssetName;
                Data.m_Localized = string.IsNullOrEmpty(sub) ? value : $"{value}[{sub}]";
            }
        }

        public bool IsEmpty => string.IsNullOrEmpty(Address);

        public bool IsSubAsset
        {
            get
            {
                string addr = Address;
                return !string.IsNullOrEmpty(addr) && addr.IndexOf('[') >= 0 && addr.EndsWith("]", StringComparison.Ordinal);
            }
        }

        public string SubAssetName
        {
            get
            {
                string addr = Address;
                if (string.IsNullOrEmpty(addr))
                    return string.Empty;
                int open = addr.IndexOf('[');
                if (open < 0 || !addr.EndsWith("]", StringComparison.Ordinal))
                    return string.Empty;
                return addr.Substring(open + 1, addr.Length - open - 2);
            }
        }

        public void SetAssetOverride<T>(T asset) where T : Object
        {
            AssetOverride = asset;
        }

        public void RemoveFromTable()
        {
            if (Table is AssetTable at)
                at.RemoveEntry(KeyId);
        }
    }

    [Serializable]
    public partial struct TableEntryReference : IEquatable<TableEntryReference>, ISerializationCallbackReceiver
    {
        public enum Type
        {
            Empty = 0,
            Name = 1,
            Id = 2,
        }

        [SerializeField]
        private long m_KeyId;

        [SerializeField]
        private string m_Key;

        public long KeyId => m_KeyId;
        public string Key => m_Key;

        public Type ReferenceType
        {
            get
            {
                if (m_KeyId != SharedTableData.EmptyId)
                    return Type.Id;
                if (!string.IsNullOrEmpty(m_Key))
                    return Type.Name;
                return Type.Empty;
            }
        }

        internal void Validate()
        {
            if (ReferenceType == Type.Empty)
                throw new ArgumentException("TableEntryReference cannot be empty.");
        }

        public string ResolveKeyName(SharedTableData sharedData)
        {
            switch (ReferenceType)
            {
                case Type.Id:
                    return sharedData != null ? sharedData.GetKey(m_KeyId) : null;
                case Type.Name:
                    return m_Key;
                default:
                    return null;
            }
        }

        public void OnBeforeSerialize()
        {
            if (m_KeyId != SharedTableData.EmptyId)
                m_Key = null;
        }

        public void OnAfterDeserialize()
        {
            if (m_KeyId != SharedTableData.EmptyId)
                m_Key = null;
        }

        public bool Equals(TableEntryReference other)
        {
            var t1 = ReferenceType;
            var t2 = other.ReferenceType;
            if (t1 != t2)
                return false;
            switch (t1)
            {
                case Type.Empty:
                    return true;
                case Type.Id:
                    return m_KeyId == other.m_KeyId;
                case Type.Name:
                    return string.Equals(m_Key, other.m_Key, StringComparison.Ordinal);
                default:
                    return false;
            }
        }

        public override bool Equals(object obj) => obj is TableEntryReference other && Equals(other);

        public override int GetHashCode()
        {
            switch (ReferenceType)
            {
                case Type.Id:
                    return m_KeyId.GetHashCode();
                case Type.Name:
                    return m_Key != null ? StringComparer.Ordinal.GetHashCode(m_Key) : 0;
                default:
                    return 0;
            }
        }

        public override string ToString()
        {
            switch (ReferenceType)
            {
                case Type.Id:
                    return $"Id({m_KeyId})";
                case Type.Name:
                    return m_Key;
                default:
                    return string.Empty;
            }
        }

        public string ToString(TableReference tableReference)
        {
            return $"{tableReference}/{ToString()}";
        }

        public static implicit operator TableEntryReference(long keyId)
        {
            return new TableEntryReference { m_KeyId = keyId, m_Key = null };
        }

        public static implicit operator TableEntryReference(string key)
        {
            return new TableEntryReference { m_KeyId = SharedTableData.EmptyId, m_Key = string.IsNullOrEmpty(key) ? null : key };
        }

        public static implicit operator long(TableEntryReference tableEntryReference) => tableEntryReference.KeyId;
        public static implicit operator string(TableEntryReference tableEntryReference) => tableEntryReference.Key;
    }
}
