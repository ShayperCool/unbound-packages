// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace UnityEditor.Localization
{
    [Serializable]
    public abstract partial class LocalizationTableCollection : ScriptableObject, ISerializationCallbackReceiver
    {
        public partial class Row<TEntry> where TEntry : TableEntry
        {
            public SharedTableData.SharedTableEntry KeyEntry { get; internal set; }
            public TEntry[] TableEntries { get; internal set; }
            public LocaleIdentifier[] TableEntriesReference { get; internal set; }

            public Row() { }
        }

        [SerializeField]
        private SharedTableData m_SharedTableData;

        [SerializeField]
        private List<LazyLoadReference<LocalizationTable>> m_Tables = new List<LazyLoadReference<LocalizationTable>>();

        [SerializeField]
        [SerializeReference]
        private List<CollectionExtension> m_Extensions = new List<CollectionExtension>();

        [SerializeField]
        private string m_Group;

        protected internal abstract string DefaultGroupName { get; }
        protected internal abstract Type RequiredExtensionAttribute { get; }
        protected internal abstract Type TableType { get; }

        public virtual ReadOnlyCollection<CollectionExtension> Extensions
        {
            get
            {
                if (m_Extensions == null)
                    m_Extensions = new List<CollectionExtension>();
                return m_Extensions.AsReadOnly();
            }
        }

        public string Group
        {
            get => string.IsNullOrEmpty(m_Group) ? DefaultGroupName : m_Group;
            set => m_Group = value;
        }

        public virtual SharedTableData SharedData
        {
            get
            {
                if (m_SharedTableData == null)
                    m_SharedTableData = CreateInstance<SharedTableData>();
                return m_SharedTableData;
            }
            internal set => m_SharedTableData = value;
        }

        public virtual string TableCollectionName
        {
            get => m_SharedTableData != null ? m_SharedTableData.TableCollectionName : name;
            set
            {
                if (SharedData != null)
                    SharedData.TableCollectionName = value;
                name = value;
            }
        }

        public TableReference TableCollectionNameReference =>
            SharedData != null ? (TableReference)SharedData.TableCollectionNameGuid : default;

        public ReadOnlyCollection<LazyLoadReference<LocalizationTable>> Tables
        {
            get
            {
                if (m_Tables == null)
                    m_Tables = new List<LazyLoadReference<LocalizationTable>>();
                return m_Tables.AsReadOnly();
            }
        }

        protected List<LazyLoadReference<LocalizationTable>> TablesInternal
        {
            get
            {
                if (m_Tables == null)
                    m_Tables = new List<LazyLoadReference<LocalizationTable>>();
                return m_Tables;
            }
        }

        public void AddExtension(CollectionExtension extension)
        {
            if (extension == null)
                return;
            if (m_Extensions == null)
                m_Extensions = new List<CollectionExtension>();
            if (!m_Extensions.Contains(extension))
                m_Extensions.Add(extension);
        }

        public void RemoveExtension(CollectionExtension extension)
        {
            m_Extensions?.Remove(extension);
        }

        public virtual LocalizationTable AddNewTable(LocaleIdentifier localeIdentifier) =>
            AddNewTable(localeIdentifier, null);

        public virtual LocalizationTable AddNewTable(LocaleIdentifier localeIdentifier, string path)
        {
            var table = CreateInstance(TableType) as LocalizationTable;
            if (table != null)
            {
                table.LocaleIdentifier = localeIdentifier;
                table.SharedData = SharedData;
                AddTable(table);
            }
            return table;
        }

        public virtual void AddTable(LocalizationTable table, bool createUndo = false, bool postEvent = true)
        {
            if (table == null)
                return;
            if (!ContainsTable(table))
                TablesInternal.Add(new LazyLoadReference<LocalizationTable>(table));
        }

        public virtual void RemoveTable(LocalizationTable table, bool createUndo = false, bool postEvent = true)
        {
            if (table == null || m_Tables == null)
                return;
            for (int i = m_Tables.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(m_Tables[i].asset, table))
                    m_Tables.RemoveAt(i);
            }
        }

        public bool ContainsTable(LocaleIdentifier localeIdentifier) => GetTable(localeIdentifier) != null;

        public virtual bool ContainsTable(LocalizationTable table)
        {
            if (table == null || m_Tables == null)
                return false;
            for (int i = 0; i < m_Tables.Count; i++)
            {
                if (ReferenceEquals(m_Tables[i].asset, table))
                    return true;
            }
            return false;
        }

        public virtual LocalizationTable GetTable(LocaleIdentifier localeIdentifier)
        {
            if (m_Tables == null)
                return null;
            for (int i = 0; i < m_Tables.Count; i++)
            {
                var t = m_Tables[i].asset;
                if (t != null && t.LocaleIdentifier == localeIdentifier)
                    return t;
            }
            return null;
        }

        public virtual void ClearAllEntries()
        {
            SharedData?.Clear();
        }

        public abstract void RemoveEntry(TableEntryReference entryReference);

        protected static IEnumerable<Row<TEntry>> GetRowEnumeratorUnsorted<TTable, TEntry>(IList<TTable> tables)
            where TTable : DetailedLocalizationTable<TEntry>
            where TEntry : TableEntry
        {
            if (tables == null || tables.Count == 0)
                yield break;
            var shared = tables[0]?.SharedData;
            if (shared == null)
                yield break;
            var ids = new LocaleIdentifier[tables.Count];
            for (int i = 0; i < tables.Count; i++)
                ids[i] = tables[i] != null ? tables[i].LocaleIdentifier : default;

            for (int k = 0; k < shared.Entries.Count; k++)
            {
                var ke = shared.Entries[k];
                var entries = new TEntry[tables.Count];
                for (int i = 0; i < tables.Count; i++)
                    entries[i] = tables[i]?.GetEntry(ke.Id);
                yield return new Row<TEntry> { KeyEntry = ke, TableEntries = entries, TableEntriesReference = ids };
            }
        }

        protected static IEnumerable<Row<TEntry>> GetRowEnumerator<TTable, TEntry>(IEnumerable<TTable> tables)
            where TTable : DetailedLocalizationTable<TEntry>
            where TEntry : TableEntry
        {
            var list = tables != null ? new List<TTable>(tables) : new List<TTable>();
            return GetRowEnumeratorUnsorted<TTable, TEntry>(list);
        }

        protected internal virtual void AddSharedTableDataToAddressables() { }
        protected virtual void AddTableToAddressables(LocalizationTable table, bool createUndo) { }
        protected internal virtual void ImportCollectionIntoProject() { }
        public virtual bool IsPreloadTableFlagSet() => false;
        public void RefreshAddressables(bool createUndo = false) { }
        protected internal virtual void RemoveCollectionFromProject() { }
        protected virtual void RemoveTableFromAddressables(LocalizationTable table, bool createUndo) { }
        public virtual void SetPreloadTableFlag(bool preload, bool createUndo = false) { }

        public void SetTableCollectionName(string name, bool createUndo = false)
        {
            TableCollectionName = name;
        }

        protected virtual void OnEnable() { }
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }

        public new virtual string ToString() => TableCollectionName ?? base.ToString();
    }
}
