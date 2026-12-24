// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.Metadata;
using UnityEngine.Serialization;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    public partial class SharedTableData : ScriptableObject, ISerializationCallbackReceiver
    {
        public const long EmptyId = 0L;

        [Serializable]
        public partial class SharedTableEntry
        {
            [SerializeField]
            private long m_Id;

            [SerializeField]
            private string m_Key;

            [SerializeField]
            private MetadataCollection m_Metadata = new MetadataCollection();

            public long Id
            {
                get => m_Id;
                internal set => m_Id = value;
            }

            public string Key
            {
                get => m_Key;
                internal set => m_Key = value;
            }

            public MetadataCollection Metadata
            {
                get
                {
                    if (m_Metadata == null)
                        m_Metadata = new MetadataCollection();
                    return m_Metadata;
                }
                set => m_Metadata = value ?? new MetadataCollection();
            }

            public SharedTableEntry() { }

            internal SharedTableEntry(long id, string key)
            {
                m_Id = id;
                m_Key = key;
                m_Metadata = new MetadataCollection();
            }

            public override string ToString() => $"{m_Key} ({m_Id})";
        }

        [FormerlySerializedAs("m_TableName")]
        [SerializeField]
        private string m_TableCollectionName;

        [FormerlySerializedAs("m_TableNameGuidString")]
        [SerializeField]
        private string m_TableCollectionNameGuidString;

        [SerializeField]
        private List<SharedTableEntry> m_Entries = new List<SharedTableEntry>();

        [SerializeField]
        private MetadataCollection m_Metadata = new MetadataCollection();

        [SerializeField]
        [SerializeReference]
        private IKeyGenerator m_KeyGenerator;

        [NonSerialized]
        private Guid m_TableCollectionNameGuid;

        [NonSerialized]
        private bool m_GuidParsed;

        [NonSerialized]
        private Dictionary<long, SharedTableEntry> m_IdDictionary;

        [NonSerialized]
        private Dictionary<string, SharedTableEntry> m_KeyDictionary;

        public string TableCollectionName
        {
            get => m_TableCollectionName;
            set => m_TableCollectionName = value;
        }

        public Guid TableCollectionNameGuid
        {
            get
            {
                if (!m_GuidParsed)
                {
                    if (!string.IsNullOrEmpty(m_TableCollectionNameGuidString) &&
                        Guid.TryParse(m_TableCollectionNameGuidString, out var parsed))
                    {
                        m_TableCollectionNameGuid = parsed;
                    }
                    else
                    {
                        m_TableCollectionNameGuid = Guid.NewGuid();
                        m_TableCollectionNameGuidString = m_TableCollectionNameGuid.ToString("N");
                    }
                    m_GuidParsed = true;
                }
                return m_TableCollectionNameGuid;
            }
            internal set
            {
                m_TableCollectionNameGuid = value;
                m_TableCollectionNameGuidString = value.ToString("N");
                m_GuidParsed = true;
            }
        }

        public List<SharedTableEntry> Entries
        {
            get
            {
                if (m_Entries == null)
                    m_Entries = new List<SharedTableEntry>();
                return m_Entries;
            }
            set
            {
                m_Entries = value ?? new List<SharedTableEntry>();
                RebuildDictionaries();
            }
        }

        public MetadataCollection Metadata
        {
            get
            {
                if (m_Metadata == null)
                    m_Metadata = new MetadataCollection();
                return m_Metadata;
            }
            set => m_Metadata = value ?? new MetadataCollection();
        }

        public IKeyGenerator KeyGenerator
        {
            get
            {
                if (m_KeyGenerator == null)
                    m_KeyGenerator = new DistributedUIDGenerator();
                return m_KeyGenerator;
            }
            set => m_KeyGenerator = value;
        }

        public SharedTableData()
        {
            m_Entries = new List<SharedTableEntry>();
            m_Metadata = new MetadataCollection();
        }

        private void EnsureDictionaries()
        {
            if (m_IdDictionary == null || m_KeyDictionary == null)
                RebuildDictionaries();
        }

        private void RebuildDictionaries()
        {
            int cap = m_Entries != null ? m_Entries.Count : 0;
            if (m_IdDictionary == null)
                m_IdDictionary = new Dictionary<long, SharedTableEntry>(cap);
            else
                m_IdDictionary.Clear();

            if (m_KeyDictionary == null)
                m_KeyDictionary = new Dictionary<string, SharedTableEntry>(cap, StringComparer.Ordinal);
            else
                m_KeyDictionary.Clear();

            if (m_Entries == null)
                return;

            for (int i = 0; i < m_Entries.Count; i++)
            {
                var e = m_Entries[i];
                if (e == null)
                    continue;
                if (e.Id != EmptyId)
                    m_IdDictionary[e.Id] = e;
                if (e.Key != null && !m_KeyDictionary.ContainsKey(e.Key))
                    m_KeyDictionary[e.Key] = e;
            }
        }

        private string MakeUniqueKeyName(string baseKey)
        {
            if (string.IsNullOrEmpty(baseKey))
                baseKey = "New Entry";
            EnsureDictionaries();
            if (!m_KeyDictionary.ContainsKey(baseKey))
                return baseKey;
            int suffix = 1;
            while (true)
            {
                string candidate = $"{baseKey} {suffix}";
                if (!m_KeyDictionary.ContainsKey(candidate))
                    return candidate;
                suffix++;
            }
        }

        private long GenerateUniqueId()
        {
            EnsureDictionaries();
            var gen = KeyGenerator;
            for (int i = 0; i < 1024; i++)
            {
                long id = gen.GetNextKey();
                if (id != EmptyId && !m_IdDictionary.ContainsKey(id))
                    return id;
            }
            long fallback = DateTime.UtcNow.Ticks;
            while (fallback == EmptyId || m_IdDictionary.ContainsKey(fallback))
                fallback++;
            return fallback;
        }

        public SharedTableEntry AddKey(string key = null)
        {
            EnsureDictionaries();
            string uniqueKey = MakeUniqueKeyName(key);
            long id = GenerateUniqueId();
            var entry = new SharedTableEntry(id, uniqueKey);
            if (m_Entries == null)
                m_Entries = new List<SharedTableEntry>();
            m_Entries.Add(entry);
            m_IdDictionary[id] = entry;
            m_KeyDictionary[uniqueKey] = entry;
            return entry;
        }

        public SharedTableEntry AddKey(string key, long id)
        {
            if (id == EmptyId)
                return null;
            EnsureDictionaries();
            if (m_IdDictionary.ContainsKey(id))
                return null;
            string uniqueKey = MakeUniqueKeyName(key);
            var entry = new SharedTableEntry(id, uniqueKey);
            if (m_Entries == null)
                m_Entries = new List<SharedTableEntry>();
            m_Entries.Add(entry);
            m_IdDictionary[id] = entry;
            m_KeyDictionary[uniqueKey] = entry;
            return entry;
        }

        public bool Contains(long id)
        {
            if (id == EmptyId)
                return false;
            EnsureDictionaries();
            return m_IdDictionary.ContainsKey(id);
        }

        public bool Contains(string key)
        {
            if (string.IsNullOrEmpty(key))
                return false;
            EnsureDictionaries();
            return m_KeyDictionary.ContainsKey(key);
        }

        public SharedTableEntry GetEntry(long id)
        {
            if (id == EmptyId)
                return null;
            EnsureDictionaries();
            return m_IdDictionary.TryGetValue(id, out var entry) ? entry : null;
        }

        public SharedTableEntry GetEntry(string key)
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            if (key.Length == 0)
                return null;
            EnsureDictionaries();
            return m_KeyDictionary.TryGetValue(key, out var entry) ? entry : null;
        }

        public SharedTableEntry GetEntryFromReference(TableEntryReference tableEntryReference)
        {
            switch (tableEntryReference.ReferenceType)
            {
                case TableEntryReference.Type.Id:
                    return GetEntry(tableEntryReference.KeyId);
                case TableEntryReference.Type.Name:
                    return GetEntry(tableEntryReference.Key);
                default:
                    return null;
            }
        }

        public long GetId(string key)
        {
            if (string.IsNullOrEmpty(key))
                return EmptyId;
            EnsureDictionaries();
            return m_KeyDictionary.TryGetValue(key, out var entry) ? entry.Id : EmptyId;
        }

        public long GetId(string key, bool addNewKey)
        {
            if (string.IsNullOrEmpty(key))
                return EmptyId;
            EnsureDictionaries();
            if (m_KeyDictionary.TryGetValue(key, out var entry))
                return entry.Id;
            if (!addNewKey)
                return EmptyId;
            var added = AddKey(key);
            return added != null ? added.Id : EmptyId;
        }

        public string GetKey(long id)
        {
            var entry = GetEntry(id);
            return entry != null ? entry.Key : null;
        }

        public void RenameKey(long id, string newValue)
        {
            if (string.IsNullOrEmpty(newValue))
                return;
            EnsureDictionaries();
            if (!m_IdDictionary.TryGetValue(id, out var entry))
                return;
            if (string.Equals(entry.Key, newValue, StringComparison.Ordinal))
                return;
            if (entry.Key != null)
                m_KeyDictionary.Remove(entry.Key);
            string uniqueKey = MakeUniqueKeyName(newValue);
            entry.Key = uniqueKey;
            m_KeyDictionary[uniqueKey] = entry;
        }

        public void RenameKey(string oldValue, string newValue)
        {
            if (string.IsNullOrEmpty(oldValue) || string.IsNullOrEmpty(newValue))
                return;
            long id = GetId(oldValue);
            if (id != EmptyId)
                RenameKey(id, newValue);
        }

        public void RemoveKey(long id)
        {
            if (id == EmptyId)
                return;
            EnsureDictionaries();
            if (!m_IdDictionary.TryGetValue(id, out var entry))
                return;
            m_IdDictionary.Remove(id);
            if (entry.Key != null)
                m_KeyDictionary.Remove(entry.Key);
            m_Entries?.Remove(entry);
        }

        public void RemoveKey(string key)
        {
            if (string.IsNullOrEmpty(key))
                return;
            EnsureDictionaries();
            if (!m_KeyDictionary.TryGetValue(key, out var entry))
                return;
            m_KeyDictionary.Remove(key);
            m_IdDictionary.Remove(entry.Id);
            m_Entries?.Remove(entry);
        }

        public bool RemapId(long currentId, long newId)
        {
            if (currentId == EmptyId || newId == EmptyId || currentId == newId)
                return false;
            EnsureDictionaries();
            if (!m_IdDictionary.TryGetValue(currentId, out var entry))
                return false;
            if (m_IdDictionary.ContainsKey(newId))
                return false;
            m_IdDictionary.Remove(currentId);
            entry.Id = newId;
            m_IdDictionary[newId] = entry;
            return true;
        }

        public SharedTableEntry FindSimilarKey(string text, out int distance)
        {
            distance = int.MaxValue;
            if (string.IsNullOrEmpty(text) || m_Entries == null || m_Entries.Count == 0)
                return null;

            SharedTableEntry best = null;
            for (int i = 0; i < m_Entries.Count; i++)
            {
                var entry = m_Entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.Key))
                    continue;
                int d = ComputeLevenshteinDistance(text, entry.Key);
                if (d < distance)
                {
                    distance = d;
                    best = entry;
                    if (d == 0)
                        break;
                }
            }
            return best;
        }

        private static int ComputeLevenshteinDistance(string s, string t)
        {
            int n = s.Length;
            int m = t.Length;
            if (n == 0) return m;
            if (m == 0) return n;

            int[] prev = new int[m + 1];
            int[] curr = new int[m + 1];
            for (int j = 0; j <= m; j++)
                prev[j] = j;

            for (int i = 1; i <= n; i++)
            {
                curr[0] = i;
                char sc = s[i - 1];
                for (int j = 1; j <= m; j++)
                {
                    int cost = sc == t[j - 1] ? 0 : 1;
                    int del = prev[j] + 1;
                    int ins = curr[j - 1] + 1;
                    int sub = prev[j - 1] + cost;
                    int min = del < ins ? del : ins;
                    curr[j] = min < sub ? min : sub;
                }
                var tmp = prev;
                prev = curr;
                curr = tmp;
            }
            return prev[m];
        }

        public void Clear()
        {
            m_Entries?.Clear();
            m_IdDictionary?.Clear();
            m_KeyDictionary?.Clear();
        }

        public void OnBeforeSerialize()
        {
            if (m_GuidParsed && m_TableCollectionNameGuid != Guid.Empty)
                m_TableCollectionNameGuidString = m_TableCollectionNameGuid.ToString("N");
        }

        public void OnAfterDeserialize()
        {
            m_GuidParsed = false;
            if (!string.IsNullOrEmpty(m_TableCollectionNameGuidString) &&
                Guid.TryParse(m_TableCollectionNameGuidString, out var parsed))
            {
                m_TableCollectionNameGuid = parsed;
                m_GuidParsed = true;
            }
            if (m_Metadata == null)
                m_Metadata = new MetadataCollection();
            RebuildDictionaries();
        }

        public override string ToString() => $"{m_TableCollectionName} ({m_Entries?.Count ?? 0} entries)";
    }
}
