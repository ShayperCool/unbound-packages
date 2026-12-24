// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class DecalRendererFeature : global::UnityEngine.Rendering.Universal.ScriptableRendererFeature
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.DecalSettings m_Settings;
        public DecalRendererFeature() {  }
        public override void AddRenderPasses(global::UnityEngine.Rendering.Universal.ScriptableRenderer renderer, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public override void Create() {  }
        protected override void Dispose(bool disposing) {  }
        public override void OnCameraPreCull(global::UnityEngine.Rendering.Universal.ScriptableRenderer renderer, in global::UnityEngine.Rendering.Universal.CameraData cameraData) {  }
        public override void SetupRenderPasses(global::UnityEngine.Rendering.Universal.ScriptableRenderer renderer, in global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
    }

}
