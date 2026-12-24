// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering
{
    [global::System.Serializable]
    public partial class VolumeComponentEditor : global::UnityEditor.Editor
    {
        protected global::UnityEditor.Editor m_Inspector;
        public VolumeComponentEditor() {  }
        public global::UnityEditor.SerializedProperty activeProperty { get => default; }
        public global::UnityEditor.SerializedProperty baseProperty { get => default; }
        public bool enableOverrides { get; set; }
        public bool expanded { get; set; }
        public virtual bool hasAdditionalProperties { get => default; }
        public bool showAdditionalProperties { get; set; }
        protected global::UnityEngine.Rendering.Volume volume { get => default; }
        public global::UnityEngine.Rendering.VolumeComponent volumeComponent { get => default; }
        protected bool BeginAdditionalPropertiesScope() { return default; }
        protected void ColorFieldLinear(global::UnityEditor.Rendering.SerializedDataParameter property) {  }
        protected void DrawHeader(string header) {  }
        protected void DrawOverrideCheckbox(global::UnityEditor.Rendering.SerializedDataParameter property) {  }
        protected void EndAdditionalPropertiesScope() {  }
        public virtual global::UnityEngine.GUIContent GetDisplayTitle() { return default; }
        protected virtual void OnBeforeInspectorGUI() {  }
        public virtual void OnDisable() {  }
        public virtual void OnEnable() {  }
        public override void OnInspectorGUI() {  }
        protected bool PropertyField(global::UnityEditor.Rendering.SerializedDataParameter property) { return default; }
        protected bool PropertyField(global::UnityEditor.Rendering.SerializedDataParameter property, global::UnityEngine.GUIContent title) { return default; }
        public void Repaint() {  }
        protected global::UnityEditor.Rendering.SerializedDataParameter Unpack(global::UnityEditor.SerializedProperty property) { return default; }
        protected partial class IndentLevelScope : global::UnityEngine.GUI.Scope
        {
            public IndentLevelScope(int offset = 15) {  }
            protected override void CloseScope() {  }
        }
        protected partial struct OverridablePropertyScope : global::System.IDisposable
        {
            public OverridablePropertyScope(global::UnityEditor.Rendering.SerializedDataParameter property, string label, global::UnityEditor.Rendering.VolumeComponentEditor editor) : this() {  }
            public OverridablePropertyScope(global::UnityEditor.Rendering.SerializedDataParameter property, global::UnityEngine.GUIContent label, global::UnityEditor.Rendering.VolumeComponentEditor editor) : this() {  }
            public bool displayed { get => default; }
            public global::UnityEngine.GUIContent label { get => default; }
            void System.IDisposable.Dispose() {  }
        }
    }
}
