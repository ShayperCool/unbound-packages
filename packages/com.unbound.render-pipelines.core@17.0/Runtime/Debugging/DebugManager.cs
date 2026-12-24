// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public sealed partial class DebugManager
    {
        public bool refreshEditorRequested;
        public event global::System.Action<bool> onDisplayRuntimeUIChanged;
        public event global::System.Action onSetDirty;
        public static event global::System.Action<global::UnityEngine.Rendering.DebugManager.UIMode, bool> windowStateChanged;
        public bool displayEditorUI { get; set; }
        public bool displayPersistentRuntimeUI { get; set; }
        public bool displayRuntimeUI { get; set; }
        public bool enableRuntimeUI { get; set; }
        public bool isAnyDebugUIActive { get => default; }
        public global::UnityEngine.Rendering.DebugUI.Widget GetItem(string queryPath) { return default; }
        public global::UnityEngine.Rendering.DebugUI.Widget[] GetItems(global::UnityEngine.Rendering.DebugUI.Flags flags) { return default; }
        public int GetState() { return default; }
        public void ReDrawOnScreenDebug() {  }
        public void RefreshEditor() {  }
        public void RegisterData(global::UnityEngine.Rendering.IDebugData data) {  }
        public void RequestEditorWindowPanelIndex(int index) {  }
        public void ToggleEditorUI(bool open) {  }
        public void UnregisterData(global::UnityEngine.Rendering.IDebugData data) {  }
        public enum UIMode
        {
            EditorMode = 0,
            RuntimeMode = 1,
        }
    }
}
