// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class ScreenSpaceAmbientOcclusionDynamicResources : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Texture2D[] m_BlueNoise256Textures;
        [global::UnityEngine.SerializeField]
        private int m_Version;
        public int version => 0;
    }

}
