// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Platform.iOS
{
    [global::System.Serializable]
    public partial class AppInfo : global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedString m_ShortName;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedString m_DisplayName;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedString m_CameraUsageDescription;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedString m_MicrophoneUsageDescription;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedString m_LocationUsageDescription;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedString m_UserTrackingUsageDescription;
        public global::UnityEngine.Localization.LocalizedString CameraUsageDescription { get; set; }
        public global::UnityEngine.Localization.LocalizedString DisplayName { get; set; }
        public global::UnityEngine.Localization.LocalizedString LocationUsageDescription { get; set; }
        public global::UnityEngine.Localization.LocalizedString MicrophoneUsageDescription { get; set; }
        public global::UnityEngine.Localization.LocalizedString ShortName { get; set; }
        public global::UnityEngine.Localization.LocalizedString UserTrackingUsageDescription { get; set; }
        public AppInfo() {}
    }

}
