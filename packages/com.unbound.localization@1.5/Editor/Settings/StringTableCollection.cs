// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace UnityEditor.Localization
{
    [Serializable]
    public partial class StringTableCollection : LocalizationTableCollection
    {
        protected internal override string DefaultGroupName => "Localization-String-Tables";
        protected internal override Type RequiredExtensionAttribute => typeof(StringTableCollectionExtensionAttribute);
        protected internal override Type TableType => typeof(StringTable);

        public virtual ReadOnlyCollection<StringTable> StringTables
        {
            get
            {
                var list = new List<StringTable>();
                var tables = Tables;
                for (int i = 0; i < tables.Count; i++)
                {
                    if (tables[i].asset is StringTable st)
                        list.Add(st);
                }
                return list.AsReadOnly();
            }
        }

        public StringTableCollection() { }

        public override LocalizationTable AddNewTable(LocaleIdentifier localeIdentifier, string path)
        {
            var table = CreateInstance<StringTable>();
            table.LocaleIdentifier = localeIdentifier;
            table.SharedData = SharedData;
            table.name = $"{TableCollectionName}_{localeIdentifier.Code}";
            AddTable(table);
            return table;
        }

        public override void ClearAllEntries()
        {
            var tables = StringTables;
            for (int i = 0; i < tables.Count; i++)
                tables[i]?.Clear();
            base.ClearAllEntries();
        }

        public override void RemoveEntry(TableEntryReference entryReference)
        {
            var tables = StringTables;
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

        public string GenerateCharacterSet(params LocaleIdentifier[] localeIdentifiers)
        {
            var chars = new HashSet<char>();
            var tables = StringTables;
            for (int i = 0; i < tables.Count; i++)
            {
                var t = tables[i];
                if (t == null)
                    continue;
                if (localeIdentifiers != null && localeIdentifiers.Length > 0)
                {
                    bool matched = false;
                    for (int j = 0; j < localeIdentifiers.Length; j++)
                    {
                        if (t.LocaleIdentifier == localeIdentifiers[j])
                        {
                            matched = true;
                            break;
                        }
                    }
                    if (!matched)
                        continue;
                }
                string cs = t.GenerateCharacterSet();
                for (int c = 0; c < cs.Length; c++)
                    chars.Add(cs[c]);
            }
            var arr = new char[chars.Count];
            chars.CopyTo(arr);
            Array.Sort(arr);
            return new string(arr);
        }

        public IEnumerable<Row<StringTableEntry>> GetRowEnumeratorUnsorted() =>
            GetRowEnumeratorUnsorted<StringTable, StringTableEntry>(StringTables);

        public IEnumerable<Row<StringTableEntry>> GetRowEnumerator() =>
            GetRowEnumerator<StringTable, StringTableEntry>(StringTables);

        public static IEnumerable<Row<StringTableEntry>> GetRowEnumerator(params StringTable[] tables) =>
            GetRowEnumerator<StringTable, StringTableEntry>(tables);
    }
}
