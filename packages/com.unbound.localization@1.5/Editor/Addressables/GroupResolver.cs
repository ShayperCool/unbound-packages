// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Addressables
{
    [global::System.Serializable]
    public partial class GroupResolver
    {
        [global::UnityEngine.SerializeField]
        private string m_SharedGroupName;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.AddressableAssets.Settings.AddressableAssetGroup m_SharedGroup;
        [global::UnityEngine.SerializeField]
        private string m_LocaleGroupNamePattern;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEditor.Localization.Addressables.GroupResolver.LocaleGroupPair> m_LocaleGroups;
        [global::UnityEngine.SerializeField]
        private bool m_MarkEntriesReadOnly;
        public string LocaleGroupNamePattern { get; set; }
        public bool MarkEntriesReadOnly { get; set; }
        public global::UnityEditor.AddressableAssets.Settings.AddressableAssetGroup SharedGroup { get; set; }
        public string SharedGroupName { get; set; }
        public GroupResolver() {}
        public GroupResolver(string groupName) {}
        public GroupResolver(string localeGroupNamePattern, string sharedGroupName) {}
        public GroupResolver(global::UnityEditor.AddressableAssets.Settings.AddressableAssetGroup group) {}
        public void AddLocaleGroup(global::UnityEngine.Localization.LocaleIdentifier identifier, global::UnityEditor.AddressableAssets.Settings.AddressableAssetGroup group) {  }
        public virtual global::UnityEditor.AddressableAssets.Settings.AddressableAssetEntry AddToGroup(global::UnityEngine.Object asset, global::System.Collections.Generic.IList<global::UnityEngine.Localization.LocaleIdentifier> locales, global::UnityEditor.AddressableAssets.Settings.AddressableAssetSettings aaSettings, bool createUndo) { return default; }
        public virtual string GetExpectedGroupName(global::System.Collections.Generic.IList<global::UnityEngine.Localization.LocaleIdentifier> locales, global::UnityEngine.Object asset, global::UnityEditor.AddressableAssets.Settings.AddressableAssetSettings aaSettings) { return default; }
        protected virtual string GetExpectedSharedGroupName(global::System.Collections.Generic.IList<global::UnityEngine.Localization.LocaleIdentifier> locales, global::UnityEngine.Object asset, global::UnityEditor.AddressableAssets.Settings.AddressableAssetSettings aaSettings) { return default; }
        protected virtual global::UnityEditor.AddressableAssets.Settings.AddressableAssetGroup GetGroup(global::System.Collections.Generic.IList<global::UnityEngine.Localization.LocaleIdentifier> locales, global::UnityEngine.Object asset, global::UnityEditor.AddressableAssets.Settings.AddressableAssetSettings aaSettings, bool createUndo) { return default; }
        public global::UnityEditor.AddressableAssets.Settings.AddressableAssetGroup GetLocaleGroup(global::UnityEngine.Localization.LocaleIdentifier identifier) { return default; }
        public bool RemoveLocaleGroup(global::UnityEngine.Localization.LocaleIdentifier identifier) { return default; }
        [global::System.Serializable]
        internal partial class LocaleGroupPair
        {
            [global::UnityEngine.SerializeField]
            public global::UnityEngine.Localization.LocaleIdentifier localeIdentifier;
            [global::UnityEngine.SerializeField]
            public global::UnityEditor.AddressableAssets.Settings.AddressableAssetGroup group;
        }
    }

}
