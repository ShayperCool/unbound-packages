// Copyright (c) Unbound Contributors. Licensed under the MIT License.
using System;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace UnityEngine.Localization
{
    [Serializable]
    public partial class LocalizedStringTable : LocalizedTable<StringTable, StringTableEntry>
    {
        protected override LocalizedDatabase<StringTable, StringTableEntry> Database =>
            LocalizationSettings.StringDatabase;

        public LocalizedStringTable() { }

        public LocalizedStringTable(TableReference tableReference)
        {
            TableReference = tableReference;
        }
    }
}
