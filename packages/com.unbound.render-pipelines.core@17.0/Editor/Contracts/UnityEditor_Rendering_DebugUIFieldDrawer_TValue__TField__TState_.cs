// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    public abstract partial class DebugUIFieldDrawer<TValue, TField, TState> : global::UnityEditor.Rendering.DebugUIDrawer where TField : global::UnityEngine.Rendering.DebugUI.Field<TValue> where TState : global::UnityEditor.Rendering.DebugState
    {
        public override void Begin(global::UnityEngine.Rendering.DebugUI.Widget widget, global::UnityEditor.Rendering.DebugState state) {  }
        protected abstract TValue DoGUI(global::UnityEngine.Rect rect, global::UnityEngine.GUIContent label, TField field, TState state);
        public override void End(global::UnityEngine.Rendering.DebugUI.Widget widget, global::UnityEditor.Rendering.DebugState state) {  }
        public override bool OnGUI(global::UnityEngine.Rendering.DebugUI.Widget widget, global::UnityEditor.Rendering.DebugState state) { return default; }
    }
}
