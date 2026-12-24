// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.UI
{
    [global::System.Serializable]
    public abstract partial class DebugUIHandlerField<T> : global::UnityEngine.Rendering.UI.DebugUIHandlerWidget where T : global::UnityEngine.Rendering.DebugUI.Widget
    {
        protected internal T m_Field;
        public global::UnityEngine.UI.Text nameLabel;
        public global::UnityEngine.UI.Text nextButtonText;
        public global::UnityEngine.UI.Text previousButtonText;
        public global::UnityEngine.UI.Text valueLabel;
        public override void OnAction() {  }
        public override void OnDeselection() {  }
        public override bool OnSelection(bool fromNext, global::UnityEngine.Rendering.UI.DebugUIHandlerWidget previous) { return default; }
        protected void SetLabelText(string text) {  }
        public abstract void UpdateValueLabel();
    }
}
