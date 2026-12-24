// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization
{
    [global::System.Serializable]
    public partial class LocalizationProjectSettings : global::UnityEditor.ScriptableSingleton<global::UnityEditor.Localization.LocalizationProjectSettings>
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedStringTable m_StringTable;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedAssetTable m_AssetTable;
        public static global::UnityEngine.Localization.LocalizedAssetTable NewAssetTable { get; set; }
        public static global::UnityEngine.Localization.LocalizedStringTable NewStringTable { get; set; }
        public static bool TrackChanges { get; set; }
        public LocalizationProjectSettings() {}
    }

}
