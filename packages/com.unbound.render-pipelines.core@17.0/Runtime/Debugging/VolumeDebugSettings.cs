// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public abstract partial class VolumeDebugSettings<T> : global::UnityEngine.Rendering.IVolumeDebugSettings where T : global::UnityEngine.MonoBehaviour, global::UnityEngine.Rendering.IAdditionalData
    {
        protected int m_SelectedCameraIndex;
        protected static global::System.Collections.Generic.List<T> additionalCameraDatas { get => default; }
        public global::System.Collections.Generic.IEnumerable<global::UnityEngine.Camera> cameras { get => default; }
        public static global::System.Collections.Generic.List<global::System.Type> componentTypes { get => default; }
        public global::UnityEngine.Camera selectedCamera { get => default; }
        public int selectedCameraIndex { get; set; }
        public abstract global::UnityEngine.LayerMask selectedCameraLayerMask { get; }
        public abstract global::UnityEngine.Vector3 selectedCameraPosition { get; }
        public abstract global::UnityEngine.Rendering.VolumeStack selectedCameraVolumeStack { get; }
        public int selectedComponent { get; set; }
        public global::System.Type selectedComponentType { get; set; }
        public virtual global::System.Type targetRenderPipeline { get => default; }
        public global::System.Collections.Generic.List<global::System.ValueTuple<string, global::System.Type>> volumeComponentsPathAndType { get => default; }
        public static string ComponentDisplayName(global::System.Type component) { return default; }
        public float GetVolumeWeight(global::UnityEngine.Rendering.Volume volume) { return default; }
        public global::UnityEngine.Rendering.Volume[] GetVolumes() { return default; }
        public bool RefreshVolumes(global::UnityEngine.Rendering.Volume[] newVolumes) { return default; }
        public static void RegisterCamera(T additionalCamera) {  }
        public static void UnRegisterCamera(T additionalCamera) {  }
        public bool VolumeHasInfluence(global::UnityEngine.Rendering.Volume volume) { return default; }
    }
}
