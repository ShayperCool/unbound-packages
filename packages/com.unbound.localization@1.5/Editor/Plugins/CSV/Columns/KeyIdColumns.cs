// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.CSV.Columns
{
    [global::System.Serializable]
    public partial class KeyIdColumns : global::UnityEditor.Localization.Plugins.CSV.Columns.CsvColumns, global::UnityEditor.Localization.Plugins.CSV.Columns.IKeyColumn
    {
        [global::UnityEngine.SerializeField]
        private bool m_IncludeId;
        [global::UnityEngine.SerializeField]
        private bool m_IncludeSharedComments;
        [global::UnityEngine.SerializeField]
        private string m_KeyFieldName;
        [global::UnityEngine.SerializeField]
        private string m_IdFieldName;
        [global::UnityEngine.SerializeField]
        private string m_CommentFieldName;
        public string IdFieldName { get; set; }
        public bool IncludeId { get; set; }
        public bool IncludeSharedComments { get; set; }
        public string KeyFieldName { get; set; }
        public string SharedCommentFieldName { get; set; }
        public KeyIdColumns() {}
        public override void ReadBegin(global::UnityEditor.Localization.StringTableCollection collection, global::CsvHelper.CsvReader csvReader) {  }
        public override void ReadEnd(global::UnityEditor.Localization.StringTableCollection collection) {  }
        public global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry ReadKey(global::CsvHelper.CsvReader reader) { return default; }
        public override void ReadRow(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::CsvHelper.CsvReader reader) {  }
        public override void WriteBegin(global::UnityEditor.Localization.StringTableCollection collection, global::CsvHelper.CsvWriter csvWriter) {  }
        public override void WriteRow(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::System.Collections.Generic.IList<global::UnityEngine.Localization.Tables.StringTableEntry> tableEntries, global::CsvHelper.CsvWriter writer) {  }
    }

}
