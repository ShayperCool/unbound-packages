// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.UI
{
    [global::System.Serializable]
    public partial class DebugUIHandlerColor : global::UnityEngine.Rendering.UI.DebugUIHandlerWidget
    {
        public global::UnityEngine.UI.Image colorImage;
        public global::UnityEngine.Rendering.UI.DebugUIHandlerIndirectFloatField fieldA;
        public global::UnityEngine.Rendering.UI.DebugUIHandlerIndirectFloatField fieldB;
        public global::UnityEngine.Rendering.UI.DebugUIHandlerIndirectFloatField fieldG;
        public global::UnityEngine.Rendering.UI.DebugUIHandlerIndirectFloatField fieldR;
        public global::UnityEngine.UI.Text nameLabel;
        public global::UnityEngine.Rendering.UI.UIFoldout valueToggle;
        public DebugUIHandlerColor() {  }
        public override global::UnityEngine.Rendering.UI.DebugUIHandlerWidget Next() { return default; }
        public override void OnAction() {  }
        public override void OnDecrement(bool fast) {  }
        public override void OnDeselection() {  }
        public override void OnIncrement(bool fast) {  }
        public override bool OnSelection(bool fromNext, global::UnityEngine.Rendering.UI.DebugUIHandlerWidget previous) { return default; }
    }
}
