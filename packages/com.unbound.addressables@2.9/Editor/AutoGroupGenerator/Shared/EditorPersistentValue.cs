#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0649, 0618
namespace AutoGroupGenerator
{
    public partial struct EditorPersistentValue<T>
    {
        [System.NonSerialized] private T __prop_0_Value;
        public T Value { get => __prop_0_Value; set => __prop_0_Value = value; }
        public EditorPersistentValue(T defaultValue, System.String persistenceKey, System.Action onValueChanged = null) : this() {  }
        public void ClearPersistentData() {  }
    }
}
