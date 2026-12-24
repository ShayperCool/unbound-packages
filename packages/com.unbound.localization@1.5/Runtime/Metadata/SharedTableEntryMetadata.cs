// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Metadata
{
    [global::System.Serializable]
    public abstract partial class SharedTableEntryMetadata : global::UnityEngine.ISerializationCallbackReceiver, global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<long> m_Entries;
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEngine.Localization.Metadata.SharedTableEntryMetadata.Entry> m_SharedEntries;
        public void OnAfterDeserialize() {  }
        public void OnBeforeSerialize() {  }
        [global::System.Serializable]
        internal partial class Entry
        {
            [global::UnityEngine.SerializeField]
            public long id;
        }
    }

}
