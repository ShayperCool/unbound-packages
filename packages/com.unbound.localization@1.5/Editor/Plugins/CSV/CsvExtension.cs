// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.CSV
{
    [global::System.Serializable]
    public partial class CsvExtension : global::UnityEditor.Localization.CollectionExtension
    {
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.SerializeReference]
        private global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.CSV.Columns.CsvColumns> m_ColumnsList;
        [global::UnityEngine.SerializeField]
        private string m_ConnectedFile;
        public global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.CSV.Columns.CsvColumns> Columns { get => default; }
        public string File { get; set; }
        public CsvExtension() {}
        public override void Initialize() {  }
    }

}
