// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591

namespace UnityEngine.InputSystem.Editor
{
#if UNITY_EDITOR
    public sealed unsafe partial class InputControlPathEditor : global::System.IDisposable
    {
        public global::System.Action onModified { get => default; }
        public global::UnityEditor.SerializedProperty pathProperty { get => default; }
        public InputControlPathEditor(global::UnityEditor.SerializedProperty pathProperty, global::UnityEngine.InputSystem.Editor.InputControlPickerState pickerState, global::System.Action onModified, global::UnityEngine.GUIContent label = null) { }
        public void Dispose() {  }
        public void OnGUI() {  }
        public void OnGUI(global::UnityEngine.Rect rect, global::UnityEngine.GUIContent label = null, global::UnityEditor.SerializedProperty property = null, global::System.Action modifiedCallback = null) {  }
        public void SetControlPathsToMatch(global::System.Collections.Generic.IEnumerable<string> controlPaths) {  }
        public void SetExpectedControlLayoutFromAttribute() {  }
        public void SetExpectedControlLayout(string expectedControlLayout) {  }
    }
#endif
}
