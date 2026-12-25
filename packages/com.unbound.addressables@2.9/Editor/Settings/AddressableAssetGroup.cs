#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace UnityEditor.AddressableAssets.Settings
{
    [Serializable]
    public partial class AddressableAssetGroup : ScriptableObject, IComparer<AddressableAssetEntry>, ISerializationCallbackReceiver
    {
        [SerializeField]
        [FormerlySerializedAs("m_name")]
        internal string m_GroupName;

        [SerializeField]
        [FormerlySerializedAs("m_guid")]
        internal string m_GUID;

        [SerializeField]
        [FormerlySerializedAs("m_serializeEntries")]
        internal List<AddressableAssetEntry> m_SerializeEntries = new List<AddressableAssetEntry>();

        [SerializeField]
        [FormerlySerializedAs("m_readOnly")]
        internal bool m_ReadOnly;

        [SerializeField]
        [FormerlySerializedAs("m_settings")]
        internal AddressableAssetSettings m_Settings;

        [SerializeField]
        [FormerlySerializedAs("m_schemaSet")]
        internal AddressableAssetGroupSchemaSet m_SchemaSet = new AddressableAssetGroupSchemaSet();

        [NonSerialized]
        private Dictionary<string, AddressableAssetEntry> m_EntryMap;

        public bool AllowNestedFolders => m_Settings != null && m_Settings.AllowNestedBundleFolders;
        public virtual bool Default => m_Settings != null && m_Settings.DefaultGroup == this;
        public bool FlaggedDuringContentUpdateRestriction
        {
            get
            {
                foreach (var e in entries)
                {
                    if (e.FlaggedDuringContentUpdateRestriction)
                        return true;
                }
                return false;
            }
        }

        public virtual string Guid
        {
            get
            {
                if (string.IsNullOrEmpty(m_GUID))
                    m_GUID = System.Guid.NewGuid().ToString("N");
                return m_GUID;
            }
        }

        public virtual string Name
        {
            get => string.IsNullOrEmpty(m_GroupName) ? name : m_GroupName;
            set
            {
                m_GroupName = value;
                name = value;
                SetDirty(AddressableAssetSettings.ModificationEvent.GroupRenamed, this, true, true);
            }
        }

        public virtual bool ReadOnly
        {
            get => m_ReadOnly;
            internal set => m_ReadOnly = value;
        }

        public AddressableAssetSettings Settings
        {
            get => m_Settings;
            internal set => m_Settings = value;
        }

        public List<AddressableAssetGroupSchema> Schemas
        {
            get
            {
                EnsureSchemaSet();
                return m_SchemaSet.Schemas;
            }
        }

        public List<Type> SchemaTypes
        {
            get
            {
                EnsureSchemaSet();
                return m_SchemaSet.Types;
            }
        }

        public virtual ICollection<AddressableAssetEntry> entries
        {
            get
            {
                EnsureEntryMap();
                return m_EntryMap.Values;
            }
        }

        public AddressableAssetGroup()
        {
            m_SerializeEntries = new List<AddressableAssetEntry>();
            m_SchemaSet = new AddressableAssetGroupSchemaSet();
        }

        private void EnsureSchemaSet()
        {
            if (m_SchemaSet == null)
                m_SchemaSet = new AddressableAssetGroupSchemaSet();
        }

        private void EnsureEntryMap()
        {
            if (m_EntryMap != null)
                return;
            m_EntryMap = new Dictionary<string, AddressableAssetEntry>(StringComparer.Ordinal);
            if (m_SerializeEntries != null)
            {
                for (int i = 0; i < m_SerializeEntries.Count; i++)
                {
                    var e = m_SerializeEntries[i];
                    if (e != null && !string.IsNullOrEmpty(e.guid))
                    {
                        e.parentGroup = this;
                        e.EnsureLabelsSynced();
                        m_EntryMap[e.guid] = e;
                    }
                }
            }
        }

        internal void Initialize(AddressableAssetSettings settings, string groupName, string guid, bool readOnly)
        {
            m_Settings = settings;
            m_GroupName = groupName;
            name = groupName;
            m_GUID = string.IsNullOrEmpty(guid) ? System.Guid.NewGuid().ToString("N") : guid;
            m_ReadOnly = readOnly;
            EnsureEntryMap();
            EnsureSchemaSet();
        }

        internal void AddAssetEntry(AddressableAssetEntry entry, bool postEvent = true)
        {
            if (entry == null || string.IsNullOrEmpty(entry.guid))
                return;
            EnsureEntryMap();
            entry.parentGroup = this;
            m_EntryMap[entry.guid] = entry;
            OnBeforeSerialize();
            SetDirty(AddressableAssetSettings.ModificationEvent.EntryAdded, entry, postEvent, true);
        }

        public void OnBeforeSerialize()
        {
            if (m_EntryMap != null)
            {
                if (m_SerializeEntries == null)
                    m_SerializeEntries = new List<AddressableAssetEntry>(m_EntryMap.Count);
                else
                    m_SerializeEntries.Clear();
                foreach (var kv in m_EntryMap)
                    m_SerializeEntries.Add(kv.Value);
            }
        }

        public void OnAfterDeserialize()
        {
            m_EntryMap = null;
            EnsureEntryMap();
            EnsureSchemaSet();
            for (int i = 0; i < m_SchemaSet.Schemas.Count; i++)
            {
                if (m_SchemaSet.Schemas[i] != null)
                    m_SchemaSet.Schemas[i].Group = this;
            }
        }

        public virtual AddressableAssetEntry GetAssetEntry(string guid)
        {
            return GetAssetEntry(guid, false);
        }

        public virtual AddressableAssetEntry GetAssetEntry(string guid, bool includeImplicit)
        {
            if (string.IsNullOrEmpty(guid))
                return null;
            EnsureEntryMap();
            return m_EntryMap.TryGetValue(guid, out var entry) ? entry : null;
        }

        public void RemoveAssetEntry(AddressableAssetEntry entry, bool postEvent = true)
        {
            if (entry == null || string.IsNullOrEmpty(entry.guid))
                return;
            EnsureEntryMap();
            if (m_EntryMap.Remove(entry.guid))
            {
                entry.parentGroup = null;
                OnBeforeSerialize();
                SetDirty(AddressableAssetSettings.ModificationEvent.EntryRemoved, entry, postEvent, true);
            }
        }

        public AddressableAssetGroupSchema AddSchema(Type type, bool postEvent = true)
        {
            EnsureSchemaSet();
            var schema = m_SchemaSet.AddSchema(type, null);
            if (schema != null)
            {
                schema.Group = this;
                SetDirty(AddressableAssetSettings.ModificationEvent.GroupSchemaAdded, schema, postEvent, true);
            }
            return schema;
        }

        public AddressableAssetGroupSchema AddSchema(AddressableAssetGroupSchema schema, bool postEvent = true)
        {
            EnsureSchemaSet();
            var added = m_SchemaSet.AddSchema(schema, null);
            if (added != null)
            {
                added.Group = this;
                SetDirty(AddressableAssetSettings.ModificationEvent.GroupSchemaAdded, added, postEvent, true);
            }
            return added;
        }

        public TSchema AddSchema<TSchema>(bool postEvent = true) where TSchema : AddressableAssetGroupSchema
        {
            return AddSchema(typeof(TSchema), postEvent) as TSchema;
        }

        public AddressableAssetGroupSchema GetSchema(Type type)
        {
            EnsureSchemaSet();
            return m_SchemaSet.GetSchema(type);
        }

        public TSchema GetSchema<TSchema>() where TSchema : AddressableAssetGroupSchema
        {
            return GetSchema(typeof(TSchema)) as TSchema;
        }

        public bool HasSchema(Type type) => GetSchema(type) != null;
        public bool HasSchema<TSchema>() => GetSchema(typeof(TSchema)) != null;

        public int FindSchema(Type type)
        {
            EnsureSchemaSet();
            for (int i = 0; i < m_SchemaSet.Schemas.Count; i++)
            {
                if (m_SchemaSet.Schemas[i] != null && m_SchemaSet.Schemas[i].GetType() == type)
                    return i;
            }
            return -1;
        }

        public bool RemoveSchema(Type type, bool postEvent = true)
        {
            EnsureSchemaSet();
            bool removed = m_SchemaSet.RemoveSchema(type);
            if (removed)
                SetDirty(AddressableAssetSettings.ModificationEvent.GroupSchemaRemoved, type, postEvent, true);
            return removed;
        }

        public bool RemoveSchema<TSchema>(bool postEvent = true) => RemoveSchema(typeof(TSchema), postEvent);

        public void ClearSchemas(bool deleteAssets, bool postEvent = true)
        {
            EnsureSchemaSet();
            m_SchemaSet.ClearSchemas(deleteAssets);
            SetDirty(AddressableAssetSettings.ModificationEvent.GroupSchemaRemoved, null, postEvent, true);
        }

        public bool CanBeSetAsDefault() => !m_ReadOnly;
        public bool IsDefaultGroup() => Default;

        public virtual int Compare(AddressableAssetEntry x, AddressableAssetEntry y)
        {
            if (x == null && y == null) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            return string.Compare(x.address, y.address, StringComparison.Ordinal);
        }

        public virtual void GatherAllAssets(List<AddressableAssetEntry> results, bool includeSelf, bool recurseAll, bool includeSubObjects, Func<AddressableAssetEntry, bool> entryFilter = null)
        {
            if (results == null)
                return;
            EnsureEntryMap();
            Dictionary<string, AddressableAssetGroup> explicitEntryOwners = null;
            if (recurseAll && m_Settings != null)
            {
                foreach (var e in m_EntryMap.Values)
                {
                    string p = e.AssetPath;
                    if (!string.IsNullOrEmpty(p) && AssetDatabase.IsValidFolder(p))
                    {
                        explicitEntryOwners = AddressableAssetEntry.BuildExplicitEntryOwnerMap(m_Settings);
                        break;
                    }
                }
            }
            foreach (var e in m_EntryMap.Values)
            {
                e.GatherAllAssets(results, includeSelf, recurseAll, includeSubObjects, entryFilter, explicitEntryOwners);
            }
        }

        public void SetDirty(AddressableAssetSettings.ModificationEvent modificationEvent, object eventData, bool postEvent, bool groupModified = false)
        {
            if (m_Settings != null)
                m_Settings.SetDirty(modificationEvent, eventData, postEvent, groupModified);
        }
    }
}
