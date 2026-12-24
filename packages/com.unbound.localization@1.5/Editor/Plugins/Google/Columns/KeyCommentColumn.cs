// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google.Columns
{
    [global::System.Serializable]
    public partial class KeyCommentColumn : global::UnityEditor.Localization.Plugins.Google.Columns.KeyMetadataColumn<global::UnityEngine.Localization.Metadata.Comment>
    {
        public const string ColumnHeader = "Key Comments";
        public override global::UnityEditor.Localization.Plugins.Google.Columns.PushFields PushFields { get => default; }
        public KeyCommentColumn() {}
        public override void PullMetadata(global::UnityEngine.Localization.Tables.SharedTableData.SharedTableEntry keyEntry, global::UnityEngine.Localization.Metadata.Comment metadata, string cellValue, string cellNote) {  }
        public override void PushHeader(global::UnityEditor.Localization.StringTableCollection collection, out string header, out string headerNote) { header = default; headerNote = default; }
        public override void PushMetadata(global::UnityEngine.Localization.Metadata.Comment metadata, out string value, out string note) { value = default; note = default; }
    }

}
