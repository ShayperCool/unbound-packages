// Clean-room SerializedDictionary<K, V> delegating serialization callbacks to base class.
namespace UnityEngine.Rendering
{
    [global::System.Serializable]
    public partial class SerializedDictionary<K, V> : global::UnityEngine.Rendering.SerializedDictionary<K, V, K, V>, global::UnityEngine.ISerializationCallbackReceiver
    {
        public SerializedDictionary() { }
        void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() => base.OnBeforeSerialize();
        void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() => base.OnAfterDeserialize();
    }
}
