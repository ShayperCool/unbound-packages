// Copyright (c) Unbound Contributors. Licensed under the MIT License.

#pragma warning disable CS0067, CS0108, CS0114, CS0169, CS0618, CS0649
namespace UnityEngine.Localization.Metadata
{
    [global::System.Serializable]
    internal partial class AssetTypeMetadata : global::UnityEngine.ISerializationCallbackReceiver, global::UnityEngine.Localization.Metadata.IMetadata
    {
        [global::UnityEngine.SerializeField]
        public string m_TypeString;
        public void OnBeforeSerialize() { }
        public void OnAfterDeserialize() { }
    }
}
