// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.UI
{
    [global::System.Serializable]
    public partial class DebugUIHandlerVector4 : global::UnityEngine.Rendering.UI.DebugUIHandlerWidget
    {
        public global::UnityEngine.Rendering.UI.DebugUIHandlerIndirectFloatField fieldW;
        public global::UnityEngine.Rendering.UI.DebugUIHandlerIndirectFloatField fieldX;
        public global::UnityEngine.Rendering.UI.DebugUIHandlerIndirectFloatField fieldY;
        public global::UnityEngine.Rendering.UI.DebugUIHandlerIndirectFloatField fieldZ;
        public global::UnityEngine.UI.Text nameLabel;
        public global::UnityEngine.Rendering.UI.UIFoldout valueToggle;
        public DebugUIHandlerVector4() {  }
        public override global::UnityEngine.Rendering.UI.DebugUIHandlerWidget Next() { return default; }
        public override void OnAction() {  }
        public override void OnDecrement(bool fast) {  }
        public override void OnDeselection() {  }
        public override void OnIncrement(bool fast) {  }
        public override bool OnSelection(bool fromNext, global::UnityEngine.Rendering.UI.DebugUIHandlerWidget previous) { return default; }
    }
}
