// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering.LookDev
{
    [global::System.Serializable]
    public partial class Context : global::UnityEngine.ScriptableObject, global::System.IDisposable
    {
        [global::UnityEngine.SerializeField]
        private string m_EnvironmentLibraryGUID;
        [global::UnityEngine.SerializeField]
        private bool m_CameraSynced;
        [global::UnityEngine.SerializeField]
        private global::UnityEditor.Rendering.LookDev.ViewContext[] m_Views;
        public Context() {  }
        public bool cameraSynced { get; set; }
        public global::UnityEditor.Rendering.LookDev.EnvironmentLibrary environmentLibrary { get => default; }
        [field: global::UnityEngine.SerializeField]
        public global::UnityEditor.Rendering.LookDev.LayoutContext layout { get; private set; }
        public global::UnityEditor.Rendering.LookDev.Context.ViewIterator viewContexts { get => default; }
        public global::UnityEditor.Rendering.LookDev.ViewContext GetViewContent(global::UnityEditor.Rendering.LookDev.ViewIndex index) { return default; }
        public void SetFocusedCamera(global::UnityEditor.Rendering.LookDev.ViewIndex index) {  }
        public void SynchronizeCameraStates(global::UnityEditor.Rendering.LookDev.ViewIndex baseCameraState) {  }
        public void UpdateEnvironmentLibrary(global::UnityEditor.Rendering.LookDev.EnvironmentLibrary library) {  }
        void System.IDisposable.Dispose() {  }
        public partial struct ViewIterator : global::System.Collections.Generic.IEnumerable<global::UnityEditor.Rendering.LookDev.ViewContext>
        {
            global::System.Collections.Generic.IEnumerator<global::UnityEditor.Rendering.LookDev.ViewContext> System.Collections.Generic.IEnumerable<UnityEditor.Rendering.LookDev.ViewContext>.GetEnumerator() { return default; }
            global::System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() { return default; }
        }
    }
}
