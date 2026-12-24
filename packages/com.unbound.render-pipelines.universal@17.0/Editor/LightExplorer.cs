// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEditor
{
    [global::UnityEngine.Rendering.SupportedOnRenderPipeline(typeof(global::UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset))]
    public partial class LightExplorer : global::UnityEditor.DefaultLightingExplorerExtension
    {
        public LightExplorer() {  }
        protected override global::UnityEditor.LightingExplorerTableColumn[] GetReflectionProbeColumns() { return default; }
    }

}
