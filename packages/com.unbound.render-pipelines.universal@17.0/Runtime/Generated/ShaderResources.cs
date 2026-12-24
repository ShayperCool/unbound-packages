// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    public sealed partial class ShaderResources
    {
        public global::UnityEngine.Shader blitPS;
        public global::UnityEngine.Shader cameraMotionVector;
        public global::UnityEngine.Shader copyDepthPS;
        public global::UnityEngine.Shader dataDrivenLensFlare;
        public global::UnityEngine.Shader fallbackErrorPS;
        public global::UnityEngine.Shader fallbackLoadingPS;
        public global::UnityEngine.Shader materialErrorPS;
        public global::UnityEngine.Shader samplingPS;
        public global::UnityEngine.Shader screenSpaceLensFlare;
        public global::UnityEngine.Shader screenSpaceShadowPS;
        public global::UnityEngine.Shader stencilDeferredPS;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Shader coreBlitPS;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Shader coreBlitColorAndDepthPS;
        [global::UnityEngine.SerializeField]
        internal global::UnityEngine.Shader blitHDROverlay;
        public ShaderResources() {  }
    }

}
