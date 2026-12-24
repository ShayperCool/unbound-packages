// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    public partial class RenderObjectsPass : global::UnityEngine.Rendering.Universal.ScriptableRenderPass
    {
        public global::UnityEngine.Material overrideMaterial { get; set; }
        public int overrideMaterialPassIndex { get; set; }
        public global::UnityEngine.Shader overrideShader { get; set; }
        public int overrideShaderPassIndex { get; set; }
        public RenderObjectsPass(string profilerTag, global::UnityEngine.Rendering.Universal.RenderPassEvent renderPassEvent, string[] shaderTags, global::UnityEngine.Rendering.Universal.RenderQueueType renderQueueType, int layerMask, global::UnityEngine.Rendering.Universal.RenderObjects.CustomCameraSettings cameraSettings) {  }
        public override void Execute(global::UnityEngine.Rendering.ScriptableRenderContext context, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) {  }
        public override void RecordRenderGraph(global::UnityEngine.Rendering.RenderGraphModule.RenderGraph renderGraph, global::UnityEngine.Rendering.ContextContainer frameData) {  }
        public void SetDepthState(bool writeEnabled, global::UnityEngine.Rendering.CompareFunction function = (global::UnityEngine.Rendering.CompareFunction)2) {  }
        public void SetDetphState(bool writeEnabled, global::UnityEngine.Rendering.CompareFunction function = (global::UnityEngine.Rendering.CompareFunction)2) {  }
        public void SetStencilState(int reference, global::UnityEngine.Rendering.CompareFunction compareFunction, global::UnityEngine.Rendering.StencilOp passOp, global::UnityEngine.Rendering.StencilOp failOp, global::UnityEngine.Rendering.StencilOp zFailOp) {  }
    }

}
