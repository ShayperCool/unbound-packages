// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEditor.Localization.Addressables
{
    [global::System.Serializable]
    public partial class AddressableGroupRules : global::UnityEngine.ScriptableObject
    {
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.SerializeReference]
        private global::UnityEditor.Localization.Addressables.GroupResolver m_LocaleResolver;
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.SerializeReference]
        private global::UnityEditor.Localization.Addressables.GroupResolver m_StringTablesResolver;
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.SerializeReference]
        private global::UnityEditor.Localization.Addressables.GroupResolver m_AssetTablesResolver;
        [global::UnityEngine.SerializeField]
        [global::UnityEngine.SerializeReference]
        private global::UnityEditor.Localization.Addressables.GroupResolver m_AssetResolver;
        public global::UnityEditor.Localization.Addressables.GroupResolver AssetResolver { get; set; }
        public global::UnityEditor.Localization.Addressables.GroupResolver AssetTablesResolver { get; set; }
        public static global::UnityEditor.Localization.Addressables.AddressableGroupRules Instance { get; set; }
        public global::UnityEditor.Localization.Addressables.GroupResolver LocaleResolver { get; set; }
        public global::UnityEditor.Localization.Addressables.GroupResolver StringTablesResolver { get; set; }
        public AddressableGroupRules() {}
    }

}
