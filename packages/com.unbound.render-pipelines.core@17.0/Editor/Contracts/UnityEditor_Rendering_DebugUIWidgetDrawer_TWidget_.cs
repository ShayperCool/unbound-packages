// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public abstract partial class DebugUIWidgetDrawer<TWidget> : global::UnityEditor.Rendering.DebugUIDrawer where TWidget : global::UnityEngine.Rendering.DebugUI.Widget
    {
        public override void Begin(global::UnityEngine.Rendering.DebugUI.Widget widget, global::UnityEditor.Rendering.DebugState state) {  }
        protected abstract void DoGUI(global::UnityEngine.Rect rect, global::UnityEngine.GUIContent label, TWidget w);
        public override void End(global::UnityEngine.Rendering.DebugUI.Widget widget, global::UnityEditor.Rendering.DebugState state) {  }
        public override bool OnGUI(global::UnityEngine.Rendering.DebugUI.Widget widget, global::UnityEditor.Rendering.DebugState state) { return default; }
    }
}
