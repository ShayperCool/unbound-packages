// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.UI
{
    [global::System.Serializable]
    public partial class DebugUIHandlerValueTuple : global::UnityEngine.Rendering.UI.DebugUIHandlerWidget
    {
        protected internal global::UnityEngine.Rendering.DebugUI.ValueTuple m_Field;
        public global::UnityEngine.UI.Text nameLabel;
        protected internal global::UnityEngine.UI.Text[] valueElements;
        public global::UnityEngine.UI.Text valueLabel;
        public DebugUIHandlerValueTuple() {  }
        public override void OnDeselection() {  }
        protected override void OnEnable() {  }
        public override bool OnSelection(bool fromNext, global::UnityEngine.Rendering.UI.DebugUIHandlerWidget previous) { return default; }
    }
}
