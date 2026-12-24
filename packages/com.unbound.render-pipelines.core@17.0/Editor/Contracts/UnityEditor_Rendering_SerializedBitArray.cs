// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Obsolete("Since SerializedBitArray unification, only use SerializedBitArrayAny. #from(23.2)", false)]
    public abstract partial class SerializedBitArray : global::UnityEditor.Rendering.ISerializedBitArray
    {
        [global::System.Obsolete("Was only working under specific 32 bit mask size. Removed for disambiguisation. Use HasBitMultipleDifferentValueBitwise_For64BitsOrLess instead. #from(23.2)", false)]
        protected static global::System.Func<global::UnityEditor.SerializedProperty, int> HasMultipleDifferentValuesBitwise;
        [global::System.Obsolete("Was only working under specific 32 bit mask size. Removed for disambiguisation. Use SetBitAt instead. #from(23.2)", false)]
        protected static global::System.Action<global::UnityEditor.SerializedProperty, int, bool> SetBitAtIndexForAllTargetsImmediate;
        [global::System.Obsolete("As it is required to discompose per target to isolate works per bit, this cannot be used when there is multiple selection. #from(23.2)", false)]
        protected global::UnityEditor.SerializedProperty m_SerializedProperty;
        public uint capacity { get => default; }
        protected virtual bool GetBitAt_Internal(uint bitIndex) { return default; }
        public bool GetBitAt(uint bitIndex) { return default; }
        protected global::UnityEditor.SerializedProperty[] GetOrInitializeSerializedProperties() { return default; }
        protected bool HasBitMultipleDifferentValue_For64Bits(string propertyPath, global::UnityEditor.SerializedProperty serializedProperty, uint bitIndex) { return default; }
        protected virtual bool HasBitMultipleDifferentValue_Internal(uint bitIndex) { return default; }
        public bool HasBitMultipleDifferentValue(uint bitIndex) { return default; }
        protected void ResyncSerialization() {  }
        protected void SetBitAt_For64Bits(global::UnityEditor.SerializedProperty serializedProperty, uint bitIndex, bool value) {  }
        protected virtual void SetBitAt_Internal(uint bitIndex, bool value) {  }
        public void SetBitAt(uint bitIndex, bool value) {  }
        public void Update() {  }
    }
}
