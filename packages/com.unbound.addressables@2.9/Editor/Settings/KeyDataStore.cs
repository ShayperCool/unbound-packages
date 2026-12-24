#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace UnityEditor.AddressableAssets.Settings
{
    [System.SerializableAttribute]
    public partial class KeyDataStore : UnityEngine.ISerializationCallbackReceiver
    {
        [System.SerializableAttribute]
        internal partial class Entry
        {
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_assemblyName")]
            internal System.String m_AssemblyName;
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_className")]
            internal System.String m_ClassName;
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_data")]
            internal System.String m_Data;
            [UnityEngine.SerializeField]
            [UnityEngine.Serialization.FormerlySerializedAs("m_key")]
            internal System.String m_Key;
        }

        [UnityEngine.SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("m_serializedData")]
        internal System.Collections.Generic.List<UnityEditor.AddressableAssets.Settings.KeyDataStore.Entry> m_SerializedData;
        public System.Collections.Generic.IEnumerable<System.String> Keys { get; }
        public System.Action<System.String, System.Object, System.Boolean> OnSetData { get; set; }
        public KeyDataStore() {  }
        public T GetData<T>(System.String key, T defaultValue, System.Boolean addDefault = false) { return default; }
        public void OnAfterDeserialize() {  }
        public void OnBeforeSerialize() {  }
        public void SetDataFromString(System.String key, System.String data) {  }
        public void SetData(System.String key, System.Object data) {  }
    }
}
