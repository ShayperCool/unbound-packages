// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    public sealed unsafe partial class InputControlPicker : global::System.IDisposable
    {
        public global::UnityEngine.InputSystem.Editor.InputControlPickerState state { get => default; }
        public InputControlPicker(global::UnityEngine.InputSystem.Editor.InputControlPicker.Mode mode, global::System.Action<string> onPick, global::UnityEngine.InputSystem.Editor.InputControlPickerState state) { }
        public void Dispose() {  }
        public void Show(global::UnityEngine.Rect rect) {  }
        public enum Mode
        {
            PickControl = 0,
            PickDevice = 1,
        }
    }
#endif
}
