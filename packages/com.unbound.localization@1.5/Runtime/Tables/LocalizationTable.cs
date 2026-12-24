// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using UnityEngine.Localization.Metadata;
using UnityEngine.Serialization;

namespace UnityEngine.Localization.Tables
{
    [Serializable]
    public abstract partial class LocalizationTable : ScriptableObject, IComparable<LocalizationTable>, IMetadataCollection
    {
        [SerializeField]
        private LocaleIdentifier m_LocaleId;

        [FormerlySerializedAs("m_KeyDatabase")]
        [SerializeField]
        private SharedTableData m_SharedData;

        [SerializeField]
        private MetadataCollection m_Metadata = new MetadataCollection();

        [SerializeField]
        internal List<TableEntryData> m_TableData = new List<TableEntryData>();

        public LocaleIdentifier LocaleIdentifier
        {
            get => m_LocaleId;
            set => m_LocaleId = value;
        }

        public SharedTableData SharedData
        {
            get => m_SharedData;
            set => m_SharedData = value;
        }

        public string TableCollectionName => m_SharedData != null ? m_SharedData.TableCollectionName : string.Empty;

        public IList<IMetadata> MetadataEntries
        {
            get
            {
                if (m_Metadata == null)
                    m_Metadata = new MetadataCollection();
                return m_Metadata.MetadataEntries;
            }
        }

        public void AddMetadata(IMetadata md)
        {
            if (m_Metadata == null)
                m_Metadata = new MetadataCollection();
            m_Metadata.AddMetadata(md);
        }

        public bool RemoveMetadata(IMetadata md)
        {
            return m_Metadata != null && m_Metadata.RemoveMetadata(md);
        }

        public bool Contains(IMetadata md)
        {
            return m_Metadata != null && m_Metadata.Contains(md);
        }

        public TObject GetMetadata<TObject>() where TObject : IMetadata
        {
            return m_Metadata != null ? m_Metadata.GetMetadata<TObject>() : default;
        }

        public IList<TObject> GetMetadatas<TObject>() where TObject : IMetadata
        {
            return m_Metadata != null ? m_Metadata.GetMetadatas<TObject>() : new List<TObject>();
        }

        public void GetMetadatas<TObject>(IList<TObject> foundItems) where TObject : IMetadata
        {
            m_Metadata?.GetMetadatas(foundItems);
        }

        public abstract void CreateEmpty(TableEntryReference entryReference);

        protected long FindKeyId(string key, bool addKey)
        {
            if (m_SharedData == null || string.IsNullOrEmpty(key))
                return SharedTableData.EmptyId;
            return m_SharedData.GetId(key, addKey);
        }

        public int CompareTo(LocalizationTable other)
        {
            if (ReferenceEquals(this, other))
                return 0;
            if (other == null)
                return 1;
            int cmp = string.CompareOrdinal(TableCollectionName, other.TableCollectionName);
            if (cmp != 0)
                return cmp;
            return m_LocaleId.CompareTo(other.m_LocaleId);
        }

        public override string ToString() => $"{TableCollectionName} ({m_LocaleId})";
    }
}
