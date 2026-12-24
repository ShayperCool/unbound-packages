// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.CSV.Columns
{
    [global::System.Serializable]
    public abstract partial class CsvColumns
    {
        public abstract void ReadBegin(global::UnityEditor.Localization.StringTableCollection collection, global::CsvHelper.CsvReader csvReader);
        public virtual void ReadEnd(global::UnityEditor.Localization.StringTableCollection collection) {  }
        public abstract void ReadRow(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::CsvHelper.CsvReader reader);
        public abstract void WriteBegin(global::UnityEditor.Localization.StringTableCollection collection, global::CsvHelper.CsvWriter csvWriter);
        public virtual void WriteEnd(global::UnityEditor.Localization.StringTableCollection collection) {  }
        public abstract void WriteRow(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::System.Collections.Generic.IList<global::UnityEngine.Localization.Tables.StringTableEntry> tableEntries, global::CsvHelper.CsvWriter writer);
    }

}
