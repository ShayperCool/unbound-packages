#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Settings
{
    [UnityEngine.CreateAssetMenuAttribute(fileName = "AddressableAssetGroupTemplate.asset", menuName = "Addressables/Group Templates/Blank Group Template")]
    [System.Serializable]
    public partial class AddressableAssetGroupTemplate : UnityEngine.ScriptableObject, UnityEditor.AddressableAssets.Settings.IGroupTemplate, UnityEngine.ISerializationCallbackReceiver
    {
        [UnityEngine.SerializeField]
        internal System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetGroupSchema> m_SchemaObjects;
        [UnityEngine.SerializeField]
        internal System.String m_Description;
        [UnityEngine.SerializeField]
        internal UnityEditor.AddressableAssets.Settings.AddressableAssetSettings m_Settings;
        public System.String Description { get; set; }
        public System.String Name { get; }
        public System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.AddressableAssetGroupSchema> SchemaObjects { get; }
        public AddressableAssetGroupTemplate() {  }
        public System.Boolean AddSchema(System.Type type, System.Boolean postEvent = true) { return default; }
        public void ApplyToAddressableAssetGroup(UnityEditor.AddressableAssets.Settings.AddressableAssetGroup group) {  }
        public System.Int32 FindSchema(System.Type type) { return default; }
        public UnityEditor.AddressableAssets.Settings.AddressableAssetGroupSchema GetSchemaByType(System.Type type) { return default; }
        public System.Type[] GetTypes() { return default; }
        public System.Boolean HasSchema(System.Type type) { return default; }
        public void OnAfterDeserialize() {  }
        public void OnBeforeSerialize() {  }
        public System.Boolean RemoveSchema(System.Type type, System.Boolean postEvent = true) { return default; }
        public void SetDirty(UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.ModificationEvent modificationEvent, System.Object eventData, System.Boolean postEvent) {  }
    }
}
