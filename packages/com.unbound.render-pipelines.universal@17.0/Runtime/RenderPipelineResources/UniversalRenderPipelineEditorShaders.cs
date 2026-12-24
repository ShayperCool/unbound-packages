// Clean-room Unbound Universal RP (17.0) contract scaffold.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649

namespace UnityEngine.Rendering.Universal
{
    [global::System.Serializable]
    internal partial class UniversalRenderPipelineEditorShaders : global::UnityEngine.Rendering.IRenderPipelineResources
    {
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_AutodeskInteractive;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_AutodeskInteractiveTransparent;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_AutodeskInteractiveMasked;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_TerrainDetailLit;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_TerrainDetailGrassBillboard;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_TerrainDetailGrass;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_DefaultSpeedTree7Shader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_DefaultSpeedTree8Shader;
        [global::UnityEngine.SerializeField]
        private global::UnityEngine.Shader m_DefaultSpeedTree9Shader;
        public int version => 0;

        internal global::UnityEngine.Shader autodeskInteractive => m_AutodeskInteractive;
        internal global::UnityEngine.Shader autodeskInteractiveTransparent => m_AutodeskInteractiveTransparent;
        internal global::UnityEngine.Shader autodeskInteractiveMasked => m_AutodeskInteractiveMasked;
        internal global::UnityEngine.Shader terrainDetailLit => m_TerrainDetailLit;
        internal global::UnityEngine.Shader terrainDetailGrassBillboard => m_TerrainDetailGrassBillboard;
        internal global::UnityEngine.Shader terrainDetailGrass => m_TerrainDetailGrass;
        internal global::UnityEngine.Shader defaultSpeedTree7Shader => m_DefaultSpeedTree7Shader;
        internal global::UnityEngine.Shader defaultSpeedTree8Shader => m_DefaultSpeedTree8Shader;
        internal global::UnityEngine.Shader defaultSpeedTree9Shader => m_DefaultSpeedTree9Shader;
    }

}
