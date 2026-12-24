// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google.Columns
{
    [global::System.Serializable]
    public abstract partial class SheetColumn
    {
        [global::UnityEngine.SerializeField]
        private string m_Column;
        public string Column { get; set; }
        public int ColumnIndex { get; set; }
        public abstract global::UnityEditor.Localization.Plugins.Google.Columns.PushFields PushFields { get; }
        public static int ColumnNameToIndex(string name) { return default; }
        public static string IndexToColumnName(int index) { return default; }
        public abstract void PullBegin(global::UnityEditor.Localization.StringTableCollection collection);
        public abstract void PullCellData(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, string cellValue, string cellNote);
        public virtual void PullEnd() {  }
        public abstract void PushBegin(global::UnityEditor.Localization.StringTableCollection collection);
        public abstract void PushCellData(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::System.Collections.Generic.IList<global::UnityEngine.Localization.Tables.StringTableEntry> tableEntries, out string value, out string note);
        public virtual void PushEnd() {  }
        public abstract void PushHeader(global::UnityEditor.Localization.StringTableCollection collection, out string header, out string headerNote);
    }

}
