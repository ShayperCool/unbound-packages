#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Settings
{
    [System.SerializableAttribute]
    public partial class AddressableAssetGroupSchemaTemplate
    {
        [UnityEngine.SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("m_displayName")]
        internal System.String m_DisplayName;
        [UnityEngine.SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("m_description")]
        internal System.String m_Description;
        [UnityEngine.SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("m_schemaTypes")]
        internal System.Collections.Generic.List<UnityEngine.ResourceManagement.Util.SerializedType> m_SchemaTypes;
        public System.String Description { get; }
        public System.String DisplayName { get; }
        public AddressableAssetGroupSchemaTemplate() {  }
        public static UnityEditor.AddressableAssets.Settings.AddressableAssetGroupSchemaTemplate Create(System.String name, System.String descr, params System.Type[] types) { return default; }
        public System.Type[] GetTypes() { return default; }
    }
}
