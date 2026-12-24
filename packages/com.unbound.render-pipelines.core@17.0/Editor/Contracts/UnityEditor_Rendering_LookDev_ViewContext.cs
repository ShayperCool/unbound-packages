// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering.LookDev
{
    [global::System.Serializable]
    public partial class ViewContext
    {
        [global::UnityEngine.SerializeField]
        private string m_EnvironmentGUID;
        [global::UnityEngine.SerializeField]
        private string viewedObjectAssetGUID;
        [global::UnityEngine.SerializeField]
        private int viewedObjecHierarchytInstanceID;
        public ViewContext() {  }
        [field: global::UnityEngine.SerializeField]
        public global::UnityEditor.Rendering.LookDev.CameraState camera { get; private set; }
        public global::UnityEditor.Rendering.LookDev.DebugContext debug { get => default; }
        public global::UnityEditor.Rendering.LookDev.Environment environment { get => default; }
        public bool hasEnvironment { get => default; }
        public bool hasViewedObject { get => default; }
        public global::UnityEngine.GameObject viewedInstanceInPreview { get => default; }
        public global::UnityEngine.GameObject viewedObjectReference { get => default; }
        public void ResetCameraState() {  }
        public void UpdateEnvironment(global::UnityEngine.Object environmentOrCubemapAsset) {  }
        public void UpdateViewedObject(global::UnityEngine.GameObject viewedObject) {  }
    }
}
