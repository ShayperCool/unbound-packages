// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google
{
    [global::System.Serializable]
    public partial class GoogleSheetsExtension : global::UnityEditor.Localization.CollectionExtension
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Localization.Plugins.Google.SheetsServiceProvider m_SheetsServiceProvider;
        [global::UnityEngine.SerializeField]
        private string m_SpreadsheetId;
        [global::UnityEngine.SerializeField]
        private int m_SheetId;
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.SerializeReference]
        private global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.Google.Columns.SheetColumn> m_Columns;
        [global::UnityEngine.SerializeField]
        private bool m_RemoveMissingPulledKeys;
        public global::System.Collections.Generic.List<global::UnityEditor.Localization.Plugins.Google.Columns.SheetColumn> Columns { get => default; }
        public bool RemoveMissingPulledKeys { get; set; }
        public int SheetId { get; set; }
        public global::UnityEditor.Localization.Plugins.Google.SheetsServiceProvider SheetsServiceProvider { get; set; }
        public string SpreadsheetId { get; set; }
        public GoogleSheetsExtension() {}
    }

}
