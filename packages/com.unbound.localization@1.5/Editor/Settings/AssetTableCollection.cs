// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace UnityEditor.Localization
{
    [Serializable]
    public partial class AssetTableCollection : LocalizationTableCollection
    {
        protected internal override string DefaultGroupName => "Localization-Assets";
        protected internal override Type RequiredExtensionAttribute => typeof(AssetTableCollectionExtensionAttribute);
        protected internal override Type TableType => typeof(AssetTable);

        public virtual ReadOnlyCollection<AssetTable> AssetTables
        {
            get
            {
                var list = new List<AssetTable>();
                var tables = Tables;
                for (int i = 0; i < tables.Count; i++)
                {
                    if (tables[i].asset is AssetTable at)
                        list.Add(at);
                }
                return list.AsReadOnly();
            }
        }

        public AssetTableCollection() { }

        public void AddAssetToTable(LocaleIdentifier localeIdentifier, TableEntryReference entryReference, UnityEngine.Object asset, bool createUndo = false)
        {
            if (GetTable(localeIdentifier) is AssetTable table)
                AddAssetToTable(table, entryReference, asset, createUndo);
        }

        public virtual void AddAssetToTable(AssetTable table, TableEntryReference entryReference, UnityEngine.Object asset, bool createUndo = false)
        {
            if (table == null)
                return;
            string guid = asset != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset)) : string.Empty;
            var entry = table.AddEntryFromReference(entryReference, guid);
            if (entry != null && asset != null)
                entry.SetAssetOverride(asset);
        }

        public void RemoveAssetFromTable(AssetTable table, TableEntryReference entryReference, bool createUndo = false)
        {
            if (table == null)
                return;
            var entry = table.GetEntryFromReference(entryReference);
            if (entry != null)
                table.RemoveEntry(entry.KeyId);
        }

        public override void ClearAllEntries()
        {
            var tables = AssetTables;
            for (int i = 0; i < tables.Count; i++)
                tables[i]?.Clear();
            base.ClearAllEntries();
        }

        public override void RemoveEntry(TableEntryReference entryReference)
        {
            var tables = AssetTables;
            for (int i = 0; i < tables.Count; i++)
            {
                var entry = tables[i]?.GetEntryFromReference(entryReference);
                if (entry != null)
                    tables[i].RemoveEntry(entry.KeyId);
            }
            if (entryReference.ReferenceType == TableEntryReference.Type.Id)
                SharedData?.RemoveKey(entryReference.KeyId);
            else if (entryReference.ReferenceType == TableEntryReference.Type.Name)
                SharedData?.RemoveKey(entryReference.Key);
        }

        public Type GetEntryAssetType(TableEntryReference tableEntry) => typeof(UnityEngine.Object);
        public void SetEntryAssetType(TableEntryReference tableEntry, Type assetType) { }

        public IEnumerable<Row<AssetTableEntry>> GetRowEnumerator() =>
            GetRowEnumerator<AssetTable, AssetTableEntry>(AssetTables);

        protected override void RemoveTableFromAddressables(LocalizationTable table, bool createUndo) { }
        protected virtual void UpdateAssetGroup(AddressableAssetSettings settings, AddressableAssetEntry assetEntry, bool createUndo) { }
    }
}
