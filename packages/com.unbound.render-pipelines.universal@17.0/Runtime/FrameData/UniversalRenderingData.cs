// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class UniversalRenderingData : global::UnityEngine.Rendering.ContextItem
    {
        public global::UnityEngine.Rendering.CullingResults cullResults;
        public global::UnityEngine.Rendering.PerObjectData perObjectData;
        public bool supportsDynamicBatching;
        public global::UnityEngine.LayerMask opaqueLayerMask { get => default; }
        public global::UnityEngine.Rendering.Universal.RenderingMode renderingMode { get => default; }
        public global::UnityEngine.LayerMask transparentLayerMask { get => default; }
        public UniversalRenderingData() {  }
        public override void Reset() {  }
    }

}
