// Auto-generated clean-room contract scaffold for com.unbound.render-pipelines.core.
// Authored exclusively from frozen Room A public API and serialization contracts.
#pragma warning disable 0108, 0109, 0114, 0169, 0414, 0618, 0649, 0659, 0660, 0661, 8600, 8601, 8602, 8603, 8604, 8618, 8625

namespace UnityEngine.Rendering
{
    public partial interface IVolumeDebugSettings
    {
        global::System.Collections.Generic.IEnumerable<global::UnityEngine.Camera> cameras { get; }
        global::UnityEngine.Camera selectedCamera { get; }
        int selectedCameraIndex { get; set; }
        global::UnityEngine.LayerMask selectedCameraLayerMask { get; }
        global::UnityEngine.Vector3 selectedCameraPosition { get; }
        global::UnityEngine.Rendering.VolumeStack selectedCameraVolumeStack { get; }
        int selectedComponent { get; set; }
        global::System.Type selectedComponentType { get; set; }
        float GetVolumeWeight(global::UnityEngine.Rendering.Volume volume);
        global::UnityEngine.Rendering.Volume[] GetVolumes();
        bool RefreshVolumes(global::UnityEngine.Rendering.Volume[] newVolumes);
        bool VolumeHasInfluence(global::UnityEngine.Rendering.Volume volume);
    }
}
