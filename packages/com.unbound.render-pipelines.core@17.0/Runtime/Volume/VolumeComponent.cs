// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    [global::System.Serializable]
#if UNITY_EDITOR
    public partial class VolumeComponent : global::UnityEngine.ScriptableObject, global::UnityEditor.IApplyRevertPropertyContextMenuItemProvider
#else
    public partial class VolumeComponent : global::UnityEngine.ScriptableObject
#endif
    {
        public bool active;
        public string GetSourceName(global::UnityEngine.Component comp) { return default; }
        public string GetSourceTerm() { return default; }
#if UNITY_EDITOR
        public bool TryGetApplyMethodForFieldName(global::UnityEditor.SerializedProperty property, out global::System.Action<global::UnityEditor.SerializedProperty> applyMethod) { applyMethod = default; return default; }
#endif
#if UNITY_EDITOR
        public bool TryGetRevertMethodForFieldName(global::UnityEditor.SerializedProperty property, out global::System.Action<global::UnityEditor.SerializedProperty> revertMethod) { revertMethod = default; return default; }
#endif
        public sealed partial class Indent : global::UnityEngine.PropertyAttribute
        {
            public readonly int relativeAmount;
            public Indent(int relativeAmount = 1) {  }
        }
    }
}
