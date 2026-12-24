// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.UI
{
    [global::System.Serializable]
    public partial class DebugUIHandlerIndirectToggle : global::UnityEngine.Rendering.UI.DebugUIHandlerWidget
    {
        public global::UnityEngine.UI.Image checkmarkImage;
        [global::System.NonSerialized]
        public global::System.Func<int, bool> getter;
        public global::UnityEngine.UI.Text nameLabel;
        [global::System.NonSerialized]
        public global::System.Action<int, bool> setter;
        public global::UnityEngine.UI.Toggle valueToggle;
        public DebugUIHandlerIndirectToggle() {  }
        public void Init() {  }
        public override void OnAction() {  }
        public override void OnDeselection() {  }
        public override bool OnSelection(bool fromNext, global::UnityEngine.Rendering.UI.DebugUIHandlerWidget previous) { return default; }
    }
}
