// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalRenderPipelineVolumeDebugSettings : global::UnityEngine.Rendering.VolumeDebugSettings<global::UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>
    {
        public override global::UnityEngine.LayerMask selectedCameraLayerMask { get => default; }
        public override global::UnityEngine.Vector3 selectedCameraPosition { get => default; }
        public override global::UnityEngine.Rendering.VolumeStack selectedCameraVolumeStack { get => default; }
        public override global::System.Type targetRenderPipeline { get => default; }
        public UniversalRenderPipelineVolumeDebugSettings() {  }
    }

}
