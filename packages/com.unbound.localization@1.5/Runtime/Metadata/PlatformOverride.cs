// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Metadata
{
    [global::System.Serializable]
    public partial class PlatformOverride : global::UnityEngine.ISerializationCallbackReceiver, global::UnityEngine.Localization.Metadata.IEntryOverride
    {
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEngine.Localization.Metadata.PlatformOverride.PlatformOverrideData> m_PlatformOverrides;
        public PlatformOverride() {}
        public void AddPlatformEntryOverride(global::UnityEngine.RuntimePlatform platform, global::UnityEngine.Localization.Tables.TableEntryReference entry) {  }
        public void AddPlatformOverride(global::UnityEngine.RuntimePlatform platform, global::UnityEngine.Localization.Tables.TableReference table, global::UnityEngine.Localization.Tables.TableEntryReference entry, global::UnityEngine.Localization.Metadata.EntryOverrideType entryOverrideType = (global::UnityEngine.Localization.Metadata.EntryOverrideType)3) {  }
        public void AddPlatformTableOverride(global::UnityEngine.RuntimePlatform platform, global::UnityEngine.Localization.Tables.TableReference table) {  }
        public global::UnityEngine.Localization.Metadata.EntryOverrideType GetOverride(out global::UnityEngine.Localization.Tables.TableReference tableReference, out global::UnityEngine.Localization.Tables.TableEntryReference tableEntryReference) { tableReference = default; tableEntryReference = default; return default; }
        public global::UnityEngine.Localization.Metadata.EntryOverrideType GetOverride(out global::UnityEngine.Localization.Tables.TableReference tableReference, out global::UnityEngine.Localization.Tables.TableEntryReference tableEntryReference, global::UnityEngine.RuntimePlatform platform) { tableReference = default; tableEntryReference = default; return default; }
        public void OnAfterDeserialize() {  }
        public void OnBeforeSerialize() {  }
        public bool RemovePlatformOverride(global::UnityEngine.RuntimePlatform platform) { return default; }
        [global::System.Serializable]
        internal partial class PlatformOverrideData
        {
            [global::UnityEngine.SerializeField]
            public global::UnityEngine.RuntimePlatform platform;
            [global::UnityEngine.SerializeField]
            public global::UnityEngine.Localization.Metadata.EntryOverrideType entryOverrideType;
            [global::UnityEngine.SerializeField]
            public global::UnityEngine.Localization.Tables.TableReference tableReference;
            [global::UnityEngine.SerializeField]
            public global::UnityEngine.Localization.Tables.TableEntryReference tableEntryReference;
        }
    }

}
