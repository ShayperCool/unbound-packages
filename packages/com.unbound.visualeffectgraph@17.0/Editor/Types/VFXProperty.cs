namespace UnityEditor.VFX
{
    internal struct VFXPropertyAttributes
    {
    }

    [global::System.Serializable]
    internal partial class VFXProperty
    {
        public string name;
        [global::UnityEngine.SerializeField] private global::UnityEditor.VFX.SerializableType m_serializedType;
        [global::System.NonSerialized] public global::UnityEditor.VFX.VFXPropertyAttributes attributes;
    }
}
