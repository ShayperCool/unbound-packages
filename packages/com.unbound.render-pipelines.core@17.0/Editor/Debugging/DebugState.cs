// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    public partial class DebugState<T> : global::UnityEditor.Rendering.DebugState
    {
        [global::UnityEngine.SerializeField]
        protected T m_Value;
        public DebugState() {  }
        public virtual T value { get => default; set { } }
        public override int GetHashCode() { return default; }
        public override object GetValue() { return default; }
        public override void SetValue(object value, global::UnityEngine.Rendering.DebugUI.IValueField field) {  }
    }
}
