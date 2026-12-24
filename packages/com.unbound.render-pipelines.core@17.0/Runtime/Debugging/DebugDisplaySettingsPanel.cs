// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public abstract partial class DebugDisplaySettingsPanel : global::UnityEngine.Rendering.IDebugDisplaySettingsPanelDisposable
    {
        protected DebugDisplaySettingsPanel() {  }
        public virtual global::UnityEngine.Rendering.DebugUI.Flags Flags { get => default; }
        public virtual int Order { get => default; }
        public virtual string PanelName { get => default; }
        public global::UnityEngine.Rendering.DebugUI.Widget[] Widgets { get => default; }
        protected void AddWidget(global::UnityEngine.Rendering.DebugUI.Widget widget) {  }
        protected void Clear() {  }
        public virtual void Dispose() {  }
    }
}
