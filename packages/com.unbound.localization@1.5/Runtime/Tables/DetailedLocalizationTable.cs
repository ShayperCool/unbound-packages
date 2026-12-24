// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    public abstract partial class DetailedLocalizationTable<TEntry> : LocalizationTable, IDictionary<long, TEntry>, ISerializationCallbackReceiver
        where TEntry : TableEntry
    {
        [NonSerialized]
        private Dictionary<long, TEntry> m_TableEntries;

        private Dictionary<long, TEntry> TableEntries
        {
            get
            {
                if (m_TableEntries == null)
                    RebuildEntries();
                return m_TableEntries;
            }
        }

        public int Count => TableEntries.Count;
        public bool IsReadOnly => false;
        ICollection<long> IDictionary<long, TEntry>.Keys => TableEntries.Keys;
        public ICollection<TEntry> Values => TableEntries.Values;

        public TEntry this[long key]
        {
            get => GetEntry(key);
            set
            {
                if (value == null)
                    RemoveEntry(key);
                else
                    AddOrReplaceEntry(key, value);
            }
        }

        public TEntry this[string keyName]
        {
            get => GetEntry(keyName);
            set
            {
                long id = FindKeyId(keyName, value != null);
                if (id != SharedTableData.EmptyId)
                    this[id] = value;
            }
        }

        public abstract TEntry CreateTableEntry();

        private void RebuildEntries()
        {
            int cap = m_TableData != null ? m_TableData.Count : 0;
            if (m_TableEntries == null)
                m_TableEntries = new Dictionary<long, TEntry>(cap);
            else
                m_TableEntries.Clear();

            if (m_TableData == null)
                return;

            for (int i = 0; i < m_TableData.Count; i++)
            {
                var data = m_TableData[i];
                if (data == null || data.m_Id == SharedTableData.EmptyId)
                    continue;
                var entry = CreateTableEntry();
                entry.Bind(this, data);
                m_TableEntries[data.m_Id] = entry;
            }
        }

        private void AddOrReplaceEntry(long keyId, TEntry entry)
        {
            if (keyId == SharedTableData.EmptyId || entry == null)
                return;
            var entries = TableEntries;
            if (m_TableData == null)
                m_TableData = new List<TableEntryData>();
            if (entries.TryGetValue(keyId, out var existing))
            {
                m_TableData.Remove(existing.Data);
            }
            if (entry.Data == null)
                entry.Bind(this, new TableEntryData(keyId, string.Empty));
            else
            {
                entry.Data.m_Id = keyId;
                entry.Bind(this, entry.Data);
            }
            entries[keyId] = entry;
            m_TableData.Add(entry.Data);
        }

        public virtual TEntry AddEntry(long keyId, string localized)
        {
            if (keyId == SharedTableData.EmptyId)
                return null;
            var entries = TableEntries;
            if (entries.TryGetValue(keyId, out var existing))
            {
                existing.Data.m_Localized = localized;
                existing.OnValueModified();
                return existing;
            }

            if (m_TableData == null)
                m_TableData = new List<TableEntryData>();
            var data = new TableEntryData(keyId, localized);
            m_TableData.Add(data);
            var entry = CreateTableEntry();
            entry.Bind(this, data);
            entries[keyId] = entry;
            return entry;
        }

        public TEntry AddEntry(string key, string localized)
        {
            if (string.IsNullOrEmpty(key))
                return null;
            long id = FindKeyId(key, true);
            if (id == SharedTableData.EmptyId)
                return null;
            return AddEntry(id, localized);
        }

        public TEntry AddEntryFromReference(TableEntryReference entryReference, string localized)
        {
            switch (entryReference.ReferenceType)
            {
                case TableEntryReference.Type.Id:
                    return AddEntry(entryReference.KeyId, localized);
                case TableEntryReference.Type.Name:
                    return AddEntry(entryReference.Key, localized);
                default:
                    return null;
            }
        }

        public virtual TEntry GetEntry(long keyId)
        {
            if (keyId == SharedTableData.EmptyId)
                return null;
            return TableEntries.TryGetValue(keyId, out var entry) ? entry : null;
        }

        public TEntry GetEntry(string key)
        {
            if (string.IsNullOrEmpty(key) || SharedData == null)
                return null;
            long id = SharedData.GetId(key);
            return id != SharedTableData.EmptyId ? GetEntry(id) : null;
        }

        public TEntry GetEntryFromReference(TableEntryReference entryReference)
        {
            switch (entryReference.ReferenceType)
            {
                case TableEntryReference.Type.Id:
                    return GetEntry(entryReference.KeyId);
                case TableEntryReference.Type.Name:
                    return GetEntry(entryReference.Key);
                default:
                    return null;
            }
        }

        public virtual bool RemoveEntry(long keyId)
        {
            if (keyId == SharedTableData.EmptyId)
                return false;
            var entries = TableEntries;
            if (!entries.TryGetValue(keyId, out var entry))
                return false;
            entries.Remove(keyId);
            if (m_TableData != null && entry.Data != null)
                m_TableData.Remove(entry.Data);
            return true;
        }

        public bool RemoveEntry(string key)
        {
            if (string.IsNullOrEmpty(key) || SharedData == null)
                return false;
            long id = SharedData.GetId(key);
            return id != SharedTableData.EmptyId && RemoveEntry(id);
        }

        public override void CreateEmpty(TableEntryReference entryReference)
        {
            AddEntryFromReference(entryReference, string.Empty);
        }

        public void Add(KeyValuePair<long, TEntry> item) => AddOrReplaceEntry(item.Key, item.Value);
        public void Add(long keyId, TEntry value) => AddOrReplaceEntry(keyId, value);

        public void Clear()
        {
            m_TableEntries?.Clear();
            m_TableData?.Clear();
        }

        public bool ContainsKey(long keyId) => keyId != SharedTableData.EmptyId && TableEntries.ContainsKey(keyId);

        public bool ContainsValue(string localized)
        {
            foreach (var kv in TableEntries)
            {
                if (string.Equals(kv.Value.LocalizedValue, localized, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public bool Contains(KeyValuePair<long, TEntry> item)
        {
            return TableEntries.TryGetValue(item.Key, out var e) && ReferenceEquals(e, item.Value);
        }

        public void CopyTo(KeyValuePair<long, TEntry>[] array, int arrayIndex)
        {
            ((ICollection<KeyValuePair<long, TEntry>>)TableEntries).CopyTo(array, arrayIndex);
        }

        public bool Remove(KeyValuePair<long, TEntry> item) => Contains(item) && RemoveEntry(item.Key);
        public bool Remove(long keyId) => RemoveEntry(keyId);

        public bool TryGetValue(long keyId, out TEntry value)
        {
            if (keyId == SharedTableData.EmptyId)
            {
                value = null;
                return false;
            }
            return TableEntries.TryGetValue(keyId, out value);
        }

        public IList<TEntry> CheckForMissingSharedTableDataEntries(MissingEntryAction action = MissingEntryAction.Nothing)
        {
            var missing = new List<TEntry>();
            if (SharedData == null)
                return missing;
            foreach (var kv in TableEntries)
            {
                if (!SharedData.Contains(kv.Key))
                    missing.Add(kv.Value);
            }
            if (action == MissingEntryAction.RemoveEntriesFromTable)
            {
                for (int i = 0; i < missing.Count; i++)
                    RemoveEntry(missing[i].KeyId);
            }
            else if (action == MissingEntryAction.AddEntriesToSharedData)
            {
                for (int i = 0; i < missing.Count; i++)
                    SharedData.AddKey(missing[i].KeyId.ToString(), missing[i].KeyId);
            }
            return missing;
        }

        public IEnumerator<KeyValuePair<long, TEntry>> GetEnumerator() => TableEntries.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => TableEntries.GetEnumerator();

        public void OnBeforeSerialize()
        {
            if (m_TableEntries != null && (m_TableData == null || m_TableData.Count != m_TableEntries.Count))
            {
                if (m_TableData == null)
                    m_TableData = new List<TableEntryData>(m_TableEntries.Count);
                else
                    m_TableData.Clear();
                foreach (var kv in m_TableEntries)
                {
                    if (kv.Value?.Data != null)
                        m_TableData.Add(kv.Value.Data);
                }
            }
        }

        public void OnAfterDeserialize()
        {
            RebuildEntries();
        }

        public override string ToString() => $"{TableCollectionName} ({LocaleIdentifier}, {Count} entries)";
    }
}
