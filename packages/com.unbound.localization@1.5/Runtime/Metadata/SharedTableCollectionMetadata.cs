// Copyright (c) Unbound Contributors. Licensed under the MIT License.
#pragma warning disable CS0067, CS0108, CS0109, CS0114, CS0169, CS0414, CS0618, CS0649, CS0659, CS0660, CS0661, CS1591
namespace UnityEngine.Localization.Metadata
{
    [global::System.Serializable]
    public abstract partial class SharedTableCollectionMetadata : global::UnityEngine.ISerializationCallbackReceiver, global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        private global::System.Collections.Generic.List<global::UnityEngine.Localization.Metadata.SharedTableCollectionMetadata.Item> m_Entries;
        public global::System.Collections.Generic.Dictionary<long, global::System.Collections.Generic.HashSet<string>> EntriesLookup { get; set; }
        public bool IsEmpty { get => default; }
        public void AddEntry(long keyId, string code) {  }
        public bool Contains(long keyId) { return default; }
        public bool Contains(long keyId, string code) { return default; }
        public virtual void OnAfterDeserialize() {  }
        public virtual void OnBeforeSerialize() {  }
        public void RemoveEntry(long keyId, string code) {  }
        [global::System.Serializable]
        internal partial class Item
        {
            [global::UnityEngine.SerializeField]
            public long m_KeyId;
            [global::UnityEngine.SerializeField]
            public global::System.Collections.Generic.List<string> m_TableCodes;
        }
    }

}
