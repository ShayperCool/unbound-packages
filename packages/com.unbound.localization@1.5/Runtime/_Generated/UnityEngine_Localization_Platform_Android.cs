// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Platform.Android
{
    [global::System.Serializable]
    public partial class AdaptiveIconsInfo : global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.Platform.Android.AdaptiveIcon m_Adaptive_idpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.Platform.Android.AdaptiveIcon m_Adaptive_mdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.Platform.Android.AdaptiveIcon m_Adaptive_hdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.Platform.Android.AdaptiveIcon m_Adaptive_xhdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.Platform.Android.AdaptiveIcon m_Adaptive_xxhdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.Platform.Android.AdaptiveIcon m_Adaptive_xxxhdpi;
        public global::UnityEngine.Localization.Platform.Android.AdaptiveIcon AdaptiveHdpi { get; set; }
        public global::UnityEngine.Localization.Platform.Android.AdaptiveIcon AdaptiveIdpi { get; set; }
        public global::UnityEngine.Localization.Platform.Android.AdaptiveIcon AdaptiveMdpi { get; set; }
        public global::UnityEngine.Localization.Platform.Android.AdaptiveIcon AdaptiveXXHdpi { get; set; }
        public global::UnityEngine.Localization.Platform.Android.AdaptiveIcon AdaptiveXXXHdpi { get; set; }
        public global::UnityEngine.Localization.Platform.Android.AdaptiveIcon AdaptiveXhdpi { get; set; }
        public AdaptiveIconsInfo() {}
    }

    [global::System.Serializable]
    public partial class LegacyIconsInfo : global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Legacy_idpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Legacy_mdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Legacy_hdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Legacy_xhdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Legacy_xxhdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Legacy_xxxhdpi;
        public global::UnityEngine.Localization.LocalizedTexture LegacyHdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture LegacyIdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture LegacyMdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture LegacyXXHdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture LegacyXXXHdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture LegacyXhdpi { get; set; }
        public LegacyIconsInfo() {}
    }

    [global::System.Serializable]
    public partial class RoundIconsInfo : global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Round_idpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Round_mdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Round_hdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Round_xhdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Round_xxhdpi;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Localization.LocalizedTexture m_Round_xxxhdpi;
        public global::UnityEngine.Localization.LocalizedTexture RoundHdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture RoundIdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture RoundMdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture RoundXXHdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture RoundXXXHdpi { get; set; }
        public global::UnityEngine.Localization.LocalizedTexture RoundXhdpi { get; set; }
        public RoundIconsInfo() {}
    }

}
