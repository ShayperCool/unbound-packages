// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering.LookDev
{
    [global::System.Serializable]
    public partial class EnvironmentLibrary : global::UnityEngine.ScriptableObject
    {
        [field: global::UnityEngine.SerializeField]
        internal global::System.Collections.Generic.List<global::UnityEditor.Rendering.LookDev.Environment> environments { get; set; }
        public EnvironmentLibrary() {  }
        public int Count { get => default; }
        public global::UnityEditor.Rendering.LookDev.Environment this[int index] { get => default; }
        public global::UnityEditor.Rendering.LookDev.Environment Add() { return default; }
        public global::UnityEditor.Rendering.LookDev.Environment Duplicate(int fromIndex) { return default; }
        public int IndexOf(global::UnityEditor.Rendering.LookDev.Environment environment) { return default; }
        public void Remove(int index) {  }
    }
}
