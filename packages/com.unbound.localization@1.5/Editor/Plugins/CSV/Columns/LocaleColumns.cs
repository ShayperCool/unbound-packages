// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.CSV.Columns
{
    [global::System.Serializable]
    public partial class LocaleColumns : global::UnityEditor.Localization.Plugins.CSV.Columns.CsvColumns, global::UnityEngine.ISerializationCallbackReceiver
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocaleIdentifier m_LocaleIdentifier;
        [global::UnityEngine.SerializeField]
        private string m_FieldName;
        [global::UnityEngine.SerializeField]
        private string m_CommentFieldName;
        [global::UnityEngine.SerializeField]
        private bool m_IncludeComments;
        public string CommentFieldName { get; set; }
        public string FieldName { get; set; }
        public bool IncludeComments { get; set; }
        public global::UnityEngine.Localization.LocaleIdentifier LocaleIdentifier { get; set; }
        public LocaleColumns() {}
        public void OnAfterDeserialize() {  }
        public void OnBeforeSerialize() {  }
        public override void ReadBegin(global::UnityEditor.Localization.StringTableCollection collection, global::CsvHelper.CsvReader csvReader) {  }
        public override void ReadEnd(global::UnityEditor.Localization.StringTableCollection collection) {  }
        public override void ReadRow(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::CsvHelper.CsvReader reader) {  }
        public void SetDefaultFieldNames() {  }
        public override void WriteBegin(global::UnityEditor.Localization.StringTableCollection collection, global::CsvHelper.CsvWriter csvWriter) {  }
        public override void WriteRow(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::System.Collections.Generic.IList<global::UnityEngine.Localization.Tables.StringTableEntry> tableEntries, global::CsvHelper.CsvWriter writer) {  }
    }

}
