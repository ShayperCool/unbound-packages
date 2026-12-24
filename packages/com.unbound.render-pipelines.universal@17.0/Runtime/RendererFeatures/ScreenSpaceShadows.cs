// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class ScreenSpaceShadows : global::UnityEngine.Rendering.Universal.ScriptableRendererFeature
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_Shader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Rendering.Universal.ScreenSpaceShadowsSettings m_Settings;
        public override void Create() { }
        public override void AddRenderPasses(global::UnityEngine.Rendering.Universal.ScriptableRenderer renderer, ref global::UnityEngine.Rendering.Universal.RenderingData renderingData) { }
    }

}
