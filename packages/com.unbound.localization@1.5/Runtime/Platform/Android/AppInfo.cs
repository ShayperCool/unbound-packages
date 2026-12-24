// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Platform.Android
{
    [global::System.Serializable]
    public partial class AppInfo : global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedString m_DisplayName;
        public global::UnityEngine.Localization.LocalizedString DisplayName { get; set; }
        public AppInfo() {}
    }

}
