// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    public abstract partial class DebugState : global::UnityEngine.ScriptableObject
    {
        [global::UnityEngine.SerializeField]
        protected string m_QueryPath;
        public string queryPath { get => default; }
        public abstract object GetValue();
        public virtual void OnEnable() {  }
        public abstract void SetValue(object value, global::UnityEngine.Rendering.DebugUI.IValueField field);
    }
}
