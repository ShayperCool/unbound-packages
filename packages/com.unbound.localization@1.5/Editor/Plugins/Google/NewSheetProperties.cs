// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Plugins.Google
{
    [global::System.Serializable]
    public partial class NewSheetProperties
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Color m_HeaderForegroundColor;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Color m_HeaderBackgroundColor;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Color m_DuplicateKeyColor;
        [global::UnityEngine.SerializeField]
        private bool m_HighlightDuplicateKeys;
        [global::UnityEngine.SerializeField]
        private bool m_FreezeTitleRowAndKeyColumn;
        public global::UnityEngine.Color DuplicateKeyColor { get; set; }
        public bool FreezeTitleRowAndKeyColumn { get; set; }
        public global::UnityEngine.Color HeaderBackgroundColor { get; set; }
        public global::UnityEngine.Color HeaderForegroundColor { get; set; }
        public bool HighlightDuplicateKeys { get; set; }
        public NewSheetProperties() {}
    }

}
