// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering.UI
{
    [global::System.Serializable]
    public partial class DebugUIHandlerIndirectFloatField : global::UnityEngine.Rendering.UI.DebugUIHandlerWidget
    {
        [global::System.NonSerialized]
        public global::System.Func<float> decimalsGetter;
        [global::System.NonSerialized]
        public global::System.Func<float> getter;
        [global::System.NonSerialized]
        public global::System.Func<float> incStepGetter;
        [global::System.NonSerialized]
        public global::System.Func<float> incStepMultGetter;
        public global::UnityEngine.UI.Text nameLabel;
        [global::System.NonSerialized]
        public global::System.Action<float> setter;
        public global::UnityEngine.UI.Text valueLabel;
        public DebugUIHandlerIndirectFloatField() {  }
        public void Init() {  }
        public override void OnDecrement(bool fast) {  }
        public override void OnDeselection() {  }
        public override void OnIncrement(bool fast) {  }
        public override bool OnSelection(bool fromNext, global::UnityEngine.Rendering.UI.DebugUIHandlerWidget previous) { return default; }
    }
}
