// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.UI
{
    [global::System.Serializable]
    public partial class DebugUIHandlerWidget : global::UnityEngine.MonoBehaviour
    {
        public global::UnityEngine.Color colorDefault;
        public global::UnityEngine.Color colorSelected;
        protected global::UnityEngine.Rendering.DebugUI.Widget m_Widget;
        public DebugUIHandlerWidget() {  }
        public global::UnityEngine.Rendering.UI.DebugUIHandlerWidget nextUIHandler { get; set; }
        public global::UnityEngine.Rendering.UI.DebugUIHandlerWidget parentUIHandler { get; set; }
        public global::UnityEngine.Rendering.UI.DebugUIHandlerWidget previousUIHandler { get; set; }
        protected T CastWidget<T>() where T : global::UnityEngine.Rendering.DebugUI.Widget { return default; }
        public virtual global::UnityEngine.Rendering.UI.DebugUIHandlerWidget Next() { return default; }
        public virtual void OnAction() {  }
        public virtual void OnDecrement(bool fast) {  }
        public virtual void OnDeselection() {  }
        protected virtual void OnEnable() {  }
        public virtual void OnIncrement(bool fast) {  }
        public virtual bool OnSelection(bool fromNext, global::UnityEngine.Rendering.UI.DebugUIHandlerWidget previous) { return default; }
        public virtual global::UnityEngine.Rendering.UI.DebugUIHandlerWidget Previous() { return default; }
    }
}
