// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google.Columns
{
    [global::System.Serializable]
    public abstract partial class LocaleMetadataColumn<TMetadata> : global::UnityEditor.Localization.Plugins.Google.Columns.SheetColumn where TMetadata : global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocaleIdentifier m_LocaleIdentifier;
        public global::UnityEngine.Localization.LocaleIdentifier LocaleIdentifier { get; set; }
        public override void PullBegin(global::UnityEditor.Localization.StringTableCollection collection) {  }
        public override void PullCellData(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, string cellValue, string cellNote) {  }
        public override void PullEnd() {  }
        public abstract void PullMetadata(global::UnityEngine.Localization.Tables.StringTableEntry entry, TMetadata metadata, string cellValue, string cellNote);
        public override void PushBegin(global::UnityEditor.Localization.StringTableCollection collection) {  }
        public override void PushCellData(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::System.Collections.Generic.IList<global::UnityEngine.Localization.Tables.StringTableEntry> tableEntries, out string value, out string note) { value = default; note = default; }
        public override void PushEnd() {  }
        public abstract void PushMetadata(TMetadata metadata, out string value, out string note);
    }

}
