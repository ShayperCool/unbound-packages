// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEditor.Rendering.LookDev
{
    [global::System.Serializable]
    public partial class CameraState : global::UnityEditor.Rendering.LookDev.ICameraUpdater
    {
        public CameraState() {  }
        public float distanceFromPivot { get => default; }
        public float farClip { get => default; }
        public float fieldOfView { get => default; }
        public global::UnityEngine.Vector3 forward { get => default; }
        public float nearClip { get => default; }
        [field: global::UnityEngine.SerializeField]
        public global::UnityEngine.Vector3 pivot { get; set; }
        public global::UnityEngine.Vector3 position { get => default; }
        public global::UnityEngine.Vector3 right { get => default; }
        [field: global::UnityEngine.SerializeField]
        public global::UnityEngine.Quaternion rotation { get; set; }
        public global::UnityEngine.Vector3 up { get => default; }
        [field: global::UnityEngine.SerializeField]
        public float viewSize { get; set; }
        public void Reset() {  }
        public void UpdateCamera(global::UnityEngine.Camera camera) {  }
    }
}
